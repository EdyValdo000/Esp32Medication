using Esp32Medication.Models;
using Esp32Medication.Services;

namespace Esp32Medication.Pages;

public partial class AlarmePage : ContentPage
{
    private Dictionary<int, string> _compartmentNames = new();

    public AlarmePage()
    {
        InitializeComponent();

        // Carregar nomes dos compartimentos
        LoadCompartmentNames();

        // Converter alarmes antes de exibir
        UpdateAlarmsDisplay();

        // Inscrever-se em eventos
        AlarmService.ConnectionChanged += OnConnectionChanged;
        AlarmService.AlarmTriggered += OnAlarmTriggered;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        // Recarregar nomes e atualizar display quando a página aparece
        LoadCompartmentNames();
        UpdateAlarmsDisplay();
        UpdateConnectionStatus();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        AlarmService.ConnectionChanged -= OnConnectionChanged;
        AlarmService.AlarmTriggered -= OnAlarmTriggered;
    }

    private void LoadCompartmentNames()
    {
        // Carregar nomes salvos dos compartimentos
        for (int i = 1; i <= 3; i++)
        {
            string savedName = Preferences.Get($"CompartmentName_{i}", $"Comp. {i}");
            _compartmentNames[i] = savedName;
        }
    }

    private void UpdateAlarmsDisplay()
    {
        // Criar uma lista de alarmes com os nomes dos compartimentos convertidos
        var alarmsWithNames = AlarmService.Alarms.Select(alarm => new
        {
            Alarm = alarm,
            DisplayCompartment = ConvertCompartmentNumbersToNames(alarm.Compartment)
        }).ToList();

        // Atualizar a CollectionView com os dados convertidos
        AlarmsCollection.ItemsSource = alarmsWithNames.Select(a => new AlarmDisplayModel
        {
            Id = a.Alarm.Id,
            Time = a.Alarm.Time,
            Compartment = a.DisplayCompartment,
            OriginalCompartment = a.Alarm.Compartment
        }).ToList();
    }

    private string ConvertCompartmentNumbersToNames(string compartmentNumbers)
    {
        if (string.IsNullOrWhiteSpace(compartmentNumbers))
            return "Nenhum";

        var parts = compartmentNumbers.Split(',');
        var names = new List<string>();

        foreach (var part in parts)
        {
            if (int.TryParse(part.Trim(), out int compNumber) && _compartmentNames.ContainsKey(compNumber))
            {
                names.Add(_compartmentNames[compNumber]);
            }
            else
            {
                names.Add($"Comp. {part.Trim()}");
            }
        }

        return string.Join(", ", names);
    }

    private void OnConnectionChanged(object? sender, bool isConnected)
    {
        MainThread.BeginInvokeOnMainThread(UpdateConnectionStatus);
    }

    private void OnAlarmsChanged(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(UpdateAlarmsDisplay);
    }

    private void UpdateConnectionStatus()
    {
        // Opcional: atualizar título ou mostrar indicador de conexão
        if (AlarmService.IsConnected)
        {
            Title = "Alarmes (Conectado)";
        }
        else
        {
            Title = "Alarmes (Desconectado)";
        }
    }

    private async void OnAlarmTriggered(object? sender, int alarmId)
    {
        await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            var alarm = AlarmService.Alarms.FirstOrDefault(a => a.Id == alarmId);
            if (alarm != null)
            {
                string displayCompartment = ConvertCompartmentNumbersToNames(alarm.Compartment);
                await DisplayAlertAsync("🔔 Alarme Disparado!",
                    $"Compartimento {displayCompartment} às {alarm.Time:hh\\:mm}",
                    "OK");
            }
        });
    }

    private async void OnRefresh(object sender, EventArgs e)
    {
        try
        {
            // Verificar conexão
            if (!AlarmService.IsConnected)
            {
                var connect = await DisplayAlertAsync("Desconectado",
                    "Conectar ao ESP32 para sincronizar?",
                    "Sim", "Não");

                if (connect)
                {
                    bool connected = await AlarmService.ConnectAsync();
                    if (!connected)
                    {
                        await DisplayAlertAsync("Erro", "Não foi possível conectar ao ESP32", "OK");
                        ((RefreshView)sender).IsRefreshing = false;
                        return;
                    }
                }
                else
                {
                    ((RefreshView)sender).IsRefreshing = false;
                    return;
                }
            }

            // Sincronizar alarmes do ESP32
            await AlarmService.LoadFromESP32Async();

            // Atualizar display com nomes
            UpdateAlarmsDisplay();

            // Opcional: mostrar mensagem de sucesso
            await DisplayAlertAsync("Sucesso", "Alarmes sincronizados com o dispositivo", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Erro", $"Falha ao sincronizar: {ex.Message}", "OK");
        }
        finally
        {
            // Parar o refresh animation
            ((RefreshView)sender).IsRefreshing = false;
        }
    }

    private async void OnAddClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new NewAlarmPage());
    }

    private async void OnEditClicked(object sender, EventArgs e)
    {
        if (sender is ImageButton btn && btn.CommandParameter is AlarmDisplayModel alarmDisplay)
        {
            // Passar o alarme original com os números
            var originalAlarm = new Alarm
            {
                Id = alarmDisplay.Id,
                Time = alarmDisplay.Time,
                Compartment = alarmDisplay.OriginalCompartment
            };
            await Navigation.PushAsync(new NewAlarmPage(originalAlarm));
        }
    }

    // Método adicional para testar conexão (opcional)
    private async void OnTestConnectionClicked(object sender, EventArgs e)
    {
        if (AlarmService.IsConnected)
        {
            await DisplayAlertAsync("Conectado", "Dispositivo conectado ao ESP32", "OK");
        }
        else
        {
            var connect = await DisplayAlertAsync("Desconectado",
                "Deseja conectar agora?",
                "Sim", "Não");

            if (connect)
            {
                bool connected = await AlarmService.ConnectAsync();
                if (connected)
                {
                    await DisplayAlertAsync("Sucesso", "Conectado ao ESP32", "OK");
                }
                else
                {
                    await DisplayAlertAsync("Erro", "Falha na conexão", "OK");
                }
            }
        }
    }
}

// Modelo auxiliar para exibição na CollectionView
public class AlarmDisplayModel
{
    public int Id { get; set; }
    public TimeSpan Time { get; set; }
    public string Compartment { get; set; } = string.Empty;  // Nomes para exibição
    public string OriginalCompartment { get; set; } = string.Empty;  // Números originais
}