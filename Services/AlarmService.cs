using System.Collections.ObjectModel;
using Esp32Medication.Connections;
using Esp32Medication.Models;

namespace Esp32Medication.Services;

public static class AlarmService
{
    private static WifiConnection? _connection;
    private static readonly ObservableCollection<Alarm> _alarms = new();
    private static readonly ObservableCollection<HistoryEntry> _history = new();
    private static Timer? _reconnectTimer;

    public static ObservableCollection<Alarm> Alarms => _alarms;
    public static ObservableCollection<HistoryEntry> History => _history;
    public static bool IsConnected => _connection?.IsConnected ?? false;

    public static event EventHandler<bool>? ConnectionChanged;
    public static event EventHandler<int>? AlarmTriggered;

    static AlarmService()
    {
        LoadData();
        _ = ConnectAsync();

        // Tentar reconectar a cada 30 segundos se estiver desconectado
        _reconnectTimer = new Timer(async _ =>
        {
            if (!IsConnected)
            {
                await ConnectAsync();
            }
        }, null, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30));
    }

    public static async Task<bool> ConnectAsync()
    {
        if (_connection == null)
        {
            _connection = new WifiConnection();
            _connection.DataReceived += OnDataReceived;
            _connection.Disconnected += (s, e) =>
            {
                MainThread.BeginInvokeOnMainThread(() =>
                    ConnectionChanged?.Invoke(null, false));
            };
        }

        bool result = await _connection.ConnectAsync("192.168.4.1");
        MainThread.BeginInvokeOnMainThread(() =>
            ConnectionChanged?.Invoke(null, result));

        if (result)
        {
            await SyncTimeAsync();
            await LoadFromESP32Async();
            await LoadHistoryAsync();
        }

        return result;
    }

    public static async Task<string?> SendRawCommandAsync(string command)
    {
        if (_connection?.IsConnected != true)
        {
            return null;
        }

        try
        {
            return await _connection.SendAndReceiveAsync(command);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao enviar comando: {ex.Message}");
            return null;
        }
    }
    public static void Disconnect()
    {
        _connection?.Disconnect();
    }

    private static void OnDataReceived(object? sender, string data)
    {
        if (data.StartsWith("ALARME:"))
        {
            string idStr = data.Substring(7);
            if (int.TryParse(idStr, out int id))
            {
                MainThread.BeginInvokeOnMainThread(() =>
                    AlarmTriggered?.Invoke(null, id));
            }
        }
    }

    public static async Task AddAlarmAsync(Alarm alarm)
    {
        if (_connection?.IsConnected != true)
        {
            // Salvar localmente mesmo sem conexão
            alarm.Id = GenerateLocalId();
            _alarms.Add(alarm);
            SaveData();
            return;
        }

        string servos = alarm.Compartment;
        string cmd = $"A/{alarm.Time:hh\\:mm}/{servos}*";
        string? response = await _connection.SendAndReceiveAsync(cmd);

        if (!string.IsNullOrEmpty(response) && response != "ERRO")
        {
            if (int.TryParse(response, out int id))
            {
                alarm.Id = id;
                MainThread.BeginInvokeOnMainThread(() => _alarms.Add(alarm));
                SaveData();
            }
        }
    }

    public static async Task UpdateAlarmAsync(Alarm alarm)
    {
        if (alarm.Id == 0)
        {
            await AddAlarmAsync(alarm);
            return;
        }

        await DeleteAlarmAsync(alarm.Id);
        await AddAlarmAsync(alarm);
    }

    public static async Task DeleteAlarmAsync(int id)
    {
        var alarm = _alarms.FirstOrDefault(a => a.Id == id);
        if (alarm == null) return;

        if (_connection?.IsConnected == true)
        {
            string? response = await _connection.SendAndReceiveAsync($"D{id}*");
            if (response == "OK")
            {
                MainThread.BeginInvokeOnMainThread(() => _alarms.Remove(alarm));
                SaveData();
            }
        }
        else
        {
            MainThread.BeginInvokeOnMainThread(() => _alarms.Remove(alarm));
            SaveData();
        }
    }

    public static async Task DeleteAllAlarmsAsync()
    {
        if (_connection?.IsConnected == true)
        {
            string? response = await _connection.SendAndReceiveAsync("E*");
            if (response == "OK")
            {
                MainThread.BeginInvokeOnMainThread(() => _alarms.Clear());
                SaveData();
            }
        }
        else
        {
            MainThread.BeginInvokeOnMainThread(() => _alarms.Clear());
            SaveData();
        }
    }

    public static async Task LoadFromESP32Async()
    {
        if (_connection?.IsConnected != true) return;

        string? response = await _connection.SendAndReceiveAsync("B*");
        if (string.IsNullOrEmpty(response) || response == "0")
        {
            MainThread.BeginInvokeOnMainThread(() => _alarms.Clear());
            SaveData();
            return;
        }

        var newAlarms = new List<Alarm>();
        var items = response.Split('#', StringSplitOptions.RemoveEmptyEntries);

        foreach (var item in items)
        {
            var parts = item.Split(',');

            // Formato: id,hora,minuto,compartimentos...
            // Exemplos:
            // 5,14,30,1,2,3     -> 3 compartimentos (id5, 14:30, todos)
            // 6,15,45,1,2        -> 2 compartimentos (id6, 15:45, comp1 e comp2)
            // 7,16,20,2,3        -> 2 compartimentos (id7, 16:20, comp2 e comp3)
            // 8,17,10,1          -> 1 compartimento (id8, 17:10, só comp1)

            if (parts.Length >= 4) // Mínimo: id,hora,minuto + pelo menos 1 compartimento
            {
                if (int.TryParse(parts[0], out int id) &&
                    int.TryParse(parts[1], out int hora) &&
                    int.TryParse(parts[2], out int minuto))
                {
                    // Reconstruir a string de compartimentos (juntar do índice 3 em diante)
                    string compartimentos = "";
                    for (int i = 3; i < parts.Length; i++)
                    {
                        if (i > 3) compartimentos += ",";
                        compartimentos += parts[i];
                    }

                    newAlarms.Add(new Alarm
                    {
                        Id = id,
                        Time = new TimeSpan(hora, minuto, 0),
                        Compartment = compartimentos // Ex: "1,2,3" ou "1,2" ou "2,3" ou "1"
                    });
                }
            }
        }

        MainThread.BeginInvokeOnMainThread(() =>
        {
            _alarms.Clear();
            foreach (var alarm in newAlarms.OrderBy(a => a.Time))
            {
                _alarms.Add(alarm);
            }
        });

        SaveData();
    }

    public static async Task LoadHistoryAsync()
    {
        try
        {
            if (_connection?.IsConnected != true) return;

            string? response = await _connection.SendAndReceiveAsync("F*");

            if (string.IsNullOrEmpty(response) || response == "0")
            {
                MainThread.BeginInvokeOnMainThread(() => _history.Clear());
                SaveData();
                return;
            }

            var newHistory = new List<HistoryEntry>();
            var items = response.Split('#', StringSplitOptions.RemoveEmptyEntries);

            foreach (var item in items)
            {
                var parts = item.Split(',');
                if (parts.Length >= 7)
                {
                    if (int.TryParse(parts[0], out int alarmId) &&
                        int.TryParse(parts[1], out int dia) &&
                        int.TryParse(parts[2], out int mes) &&
                        int.TryParse(parts[3], out int ano) &&
                        int.TryParse(parts[4], out int hora) &&
                        int.TryParse(parts[5], out int minuto) &&
                        int.TryParse(parts[6], out int ok))
                    {
                        var alarm = _alarms.FirstOrDefault(a => a.Id == alarmId);

                        // VALIDAÇÃO DA DATA
                        DateTime dataValida;
                        try
                        {
                            // Verificar se os valores são válidos
                            if (ano < 2024 || ano > 2030) ano = 2026;
                            if (mes < 1 || mes > 12) mes = 1;
                            if (dia < 1 || dia > 31) dia = 1;
                            if (hora < 0 || hora > 23) hora = 0;
                            if (minuto < 0 || minuto > 59) minuto = 0;

                            // Tentar criar a data
                            dataValida = new DateTime(ano, mes, dia, hora, minuto, 0);
                        }
                        catch
                        {
                            // Se falhar, usar a data atual
                            dataValida = DateTime.Now;
                            System.Diagnostics.Debug.WriteLine($"Data inválida recebida: {ano}/{mes}/{dia} {hora}:{minuto}");
                        }

                        newHistory.Add(new HistoryEntry
                        {
                            AlarmId = alarmId,
                            Compartment = alarm?.Compartment ?? "Desconhecido",
                            DateTime = dataValida,
                            IsOk = ok == 1
                        });
                    }
                }
            }

            MainThread.BeginInvokeOnMainThread(() =>
            {
                _history.Clear();
                foreach (var entry in newHistory.OrderByDescending(h => h.DateTime))
                {
                    _history.Add(entry);
                }
            });

            SaveData();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro em LoadHistoryAsync: {ex.Message}");
            throw;
        }
    }

    private static async Task SyncTimeAsync()
    {
        if (_connection?.IsConnected != true) return;

        var now = DateTime.Now;
        string cmd = $"H/{now:dd/MM/yyyy/HH/mm}*";
        await _connection.SendAsync(cmd);
        // Não precisa esperar resposta
    }

    public static async Task<int?> ReadLDRAsync(int number)
    {
        if (_connection?.IsConnected != true) return null;

        string? response = await _connection.SendAndReceiveAsync($"LDR{number}*");
        if (!string.IsNullOrEmpty(response) && int.TryParse(response, out int result))
        {
            return result;
        }
        return null;
    }

    public static async Task<(int, int, int)?> ReadAllLDRAsync()
    {
        if (_connection?.IsConnected != true) return null;

        string? response = await _connection.SendAndReceiveAsync("LDR*");
        if (!string.IsNullOrEmpty(response))
        {
            var parts = response.Split(',');
            if (parts.Length == 3 &&
                int.TryParse(parts[0], out int ldr1) &&
                int.TryParse(parts[1], out int ldr2) &&
                int.TryParse(parts[2], out int ldr3))
            {
                return (ldr1, ldr2, ldr3);
            }
        }
        return null;
    }

    public static async Task<bool?> ReadButtonAsync()
    {
        if (_connection?.IsConnected != true) return null;

        string? response = await _connection.SendAndReceiveAsync("BT1*");
        if (!string.IsNullOrEmpty(response) && int.TryParse(response, out int result))
        {
            return result == 1;
        }
        return null;
    }

    public static async Task<bool?> ReadPresenceAsync()
    {
        if (_connection?.IsConnected != true) return null;

        string? response = await _connection.SendAndReceiveAsync("PRES*");
        if (!string.IsNullOrEmpty(response) && int.TryParse(response, out int result))
        {
            return result == 1;
        }
        return null;
    }

    public static async Task<bool> ControlServoAsync(int number, int angle)
    {
        if (_connection?.IsConnected != true) return false;

        angle = Math.Clamp(angle, 0, 180);
        string? response = await _connection.SendAndReceiveAsync($"S{number}:{angle}*");
        return response == "OK";
    }

    public static async Task<bool> TriggerBuzzerAsync()
    {
        if (_connection?.IsConnected != true) return false;

        string? response = await _connection.SendAndReceiveAsync("C*");
        return response == "OK";
    }

    private static int GenerateLocalId()
    {
        if (_alarms.Count == 0) return -1;
        return _alarms.Min(a => a.Id) - 1; // IDs negativos para alarmes locais
    }

    private static void SaveData()
    {
        try
        {
            var alarms = _alarms.Select(a => new
            {
                a.Id,
                a.Time.Ticks,
                a.Compartment
            }).ToList();

            var history = _history.Select(h => new
            {
                h.AlarmId,
                h.Compartment,
                h.DateTime,
                h.IsOk
            }).ToList();

            Preferences.Set("Alarms", System.Text.Json.JsonSerializer.Serialize(alarms));
            Preferences.Set("History", System.Text.Json.JsonSerializer.Serialize(history));
        }
        catch { }
    }

    private static void LoadData()
    {
        try
        {
            var alarmsJson = Preferences.Get("Alarms", "");
            if (!string.IsNullOrEmpty(alarmsJson))
            {
                var alarms = System.Text.Json.JsonSerializer.Deserialize<List<AlarmData>>(alarmsJson);
                if (alarms != null)
                {
                    foreach (var a in alarms)
                    {
                        _alarms.Add(new Alarm
                        {
                            Id = a.Id,
                            Time = new TimeSpan(a.Ticks),
                            Compartment = a.Compartment ?? ""
                        });
                    }
                }
            }

            var historyJson = Preferences.Get("History", "");
            if (!string.IsNullOrEmpty(historyJson))
            {
                var history = System.Text.Json.JsonSerializer.Deserialize<List<HistoryData>>(historyJson);
                if (history != null)
                {
                    foreach (var h in history)
                    {
                        _history.Add(new HistoryEntry
                        {
                            AlarmId = h.AlarmId,
                            Compartment = h.Compartment ?? "",
                            DateTime = h.DateTime,
                            IsOk = h.IsOk
                        });
                    }
                }
            }
        }
        catch { }
    }

    public static async Task<bool> ClearHistoryAsync()
    {
        try
        {
            if (_connection?.IsConnected == true)
            {
                // Comando para apagar histórico (vamos usar "G*" para isso)
                string? response = await _connection.SendAndReceiveAsync("G*");
                if (response != "OK") return false;
            }

            // Limpar histórico local
            MainThread.BeginInvokeOnMainThread(() => _history.Clear());
            SaveData();

            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao limpar histórico: {ex.Message}");
            return false;
        }
    }

    // Classes auxiliares para serialização
    private class AlarmData
    {
        public int Id { get; set; }
        public long Ticks { get; set; }
        public string? Compartment { get; set; }
    }

    private class HistoryData
    {
        public int AlarmId { get; set; }
        public string? Compartment { get; set; }
        public DateTime DateTime { get; set; }
        public bool IsOk { get; set; }
    }
}