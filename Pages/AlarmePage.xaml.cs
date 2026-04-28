using Esp32Medication.Models;
using Esp32Medication.Services;
using System.Collections.ObjectModel;

namespace Esp32Medication.Pages;

public partial class AlarmePage : ContentPage
{
    private Dictionary<int, string> _compartmentNames = new();
    private bool _isRefreshing = false;

    public AlarmePage()
    {
        InitializeComponent();
        LoadCompartmentNames();
        UpdateAlarmsDisplay();

        // Inscrever-se em eventos
        AlarmService.ConnectionChanged += OnConnectionChanged;
        AlarmService.AlarmTriggered += OnAlarmTriggered;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        LoadCompartmentNames();
        UpdateAlarmsDisplay();
        UpdateConnectionStatus();

        // Atualizar lista ao voltar para a página
        if (AlarmService.Alarms.Any())
        {
            UpdateAlarmsDisplay();
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        AlarmService.ConnectionChanged -= OnConnectionChanged;
        AlarmService.AlarmTriggered -= OnAlarmTriggered;
    }

    private void LoadCompartmentNames()
    {
        try
        {
            for (int i = 1; i <= 3; i++)
            {
                string savedName = Preferences.Get($"CompartmentName_{i}", $"Compartimento {i}");
                _compartmentNames[i] = savedName;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao carregar nomes: {ex.Message}");
        }
    }

    private void UpdateAlarmsDisplay()
    {
        try
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                var alarmsWithNames = AlarmService.Alarms.Select(alarm => new AlarmDisplayModel
                {
                    Id = alarm.Id,
                    Time = alarm.Time,
                    Compartment = ConvertCompartmentNumbersToNames(alarm.Compartment),
                    OriginalCompartment = alarm.Compartment,
                    IsActive = IsAlarmActive(alarm)
                }).OrderBy(a => a.Time).ToList();

                AlarmsCollection.ItemsSource = alarmsWithNames;
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao atualizar display: {ex.Message}");
        }
    }

    private bool IsAlarmActive(Alarm alarm)
    {
        // Verificar se o alarme é para hoje e ainda não passou
        var now = DateTime.Now;
        var alarmTime = now.Date.Add(alarm.Time);
        return alarmTime > now;
    }

    private string ConvertCompartmentNumbersToNames(string compartmentNumbers)
    {
        if (string.IsNullOrWhiteSpace(compartmentNumbers))
            return "Nenhum compartimento";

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
                names.Add($"Compartimento {part.Trim()}");
            }
        }

        return string.Join(", ", names);
    }

    private void OnConnectionChanged(object? sender, bool isConnected)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            UpdateConnectionStatus();
            if (isConnected)
            {
                // Recarregar alarmes quando conectar
                _ = LoadAlarmsSafelyAsync();
            }
        });
    }

    private void OnAlarmsChanged(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(UpdateAlarmsDisplay);
    }

    private void UpdateConnectionStatus()
    {
        try
        {
            bool isConnected = AlarmService.IsConnected;

            if (isConnected)
            {
                StatusLabel.Text = "Conectado ao dispositivo";
                StatusLabel.TextColor = (Color)Application.Current.Resources["Secondary"];
                ConnectionStatus.Text = "Online";
                ConnectionStatus.TextColor = (Color)Application.Current.Resources["Secondary"];
                ConnectionStatusDot.BackgroundColor = (Color)Application.Current.Resources["Secondary"];
                Title = "Alarmes";
            }
            else
            {
                StatusLabel.Text = "Desconectado - Toque para sincronizar";
                StatusLabel.TextColor = (Color)Application.Current.Resources["Danger"];
                ConnectionStatus.Text = "Offline";
                ConnectionStatus.TextColor = (Color)Application.Current.Resources["Danger"];
                ConnectionStatusDot.BackgroundColor = (Color)Application.Current.Resources["Danger"];
                Title = "Alarmes (Offline)";
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao atualizar status: {ex.Message}");
        }
    }

    private async void OnAlarmTriggered(object? sender, int alarmId)
    {
        await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            try
            {
                var alarm = AlarmService.Alarms.FirstOrDefault(a => a.Id == alarmId);
                if (alarm != null)
                {
                    string displayCompartment = ConvertCompartmentNumbersToNames(alarm.Compartment);

                    // Usar DisplayAlert com sombra
                    await DisplayAlert("🔔 ALARME DISPARADO!",
                        $"Hora: {alarm.Time:hh\\:mm}\nCompartimento: {displayCompartment}",
                        "OK");

                    // Atualizar a lista após o alarme
                    UpdateAlarmsDisplay();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao processar alarme: {ex.Message}");
            }
        });
    }

    private async void OnRefresh(object sender, EventArgs e)
    {
        if (_isRefreshing) return;
        _isRefreshing = true;

        try
        {
            // Verificar conexão
            if (!AlarmService.IsConnected)
            {
                var connect = await DisplayAlert("Desconectado",
                    "Conectar ao ESP32 para sincronizar os alarmes?",
                    "Sim, conectar", "Agora não");

                if (connect)
                {
                    bool connected = await AlarmService.ConnectAsync();
                    if (!connected)
                    {
                        await DisplayAlert("Erro", "Não foi possível conectar ao ESP32. Verifique o IP e tente novamente.", "OK");
                        return;
                    }
                }
                else
                {
                    return;
                }
            }

            // Mostrar loading
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                // Atualizar status visual
                StatusLabel.Text = "Sincronizando...";
            });

            // Sincronizar alarmes do ESP32
            await AlarmService.LoadFromESP32Async();

            // Recarregar nomes e atualizar display
            LoadCompartmentNames();
            UpdateAlarmsDisplay();

            await DisplayAlert("Sucesso",
                $"Alarmes sincronizados com sucesso!\nTotal: {AlarmService.Alarms.Count} alarme(s)",
                "OK");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro no refresh: {ex.Message}");
            await DisplayAlert("Erro", $"Falha ao sincronizar: {ex.Message}", "OK");
        }
        finally
        {
            _isRefreshing = false;
            if (sender is RefreshView refreshView)
            {
                refreshView.IsRefreshing = false;
            }
            UpdateConnectionStatus();
        }
    }

    private async Task LoadAlarmsSafelyAsync()
    {
        try
        {
            await AlarmService.LoadFromESP32Async();
            UpdateAlarmsDisplay();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao carregar alarmes: {ex.Message}");
        }
    }

    private async void OnAddClicked(object sender, EventArgs e)
    {
        try
        {
            await Navigation.PushAsync(new NewAlarmPage());
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro", $"Não foi possível abrir a página: {ex.Message}", "OK");
        }
    }

    private async void OnEditClicked(object sender, EventArgs e)
    {
        try
        {
            if (sender is ImageButton btn && btn.CommandParameter is AlarmDisplayModel alarmDisplay)
            {
                var originalAlarm = new Alarm
                {
                    Id = alarmDisplay.Id,
                    Time = alarmDisplay.Time,
                    Compartment = alarmDisplay.OriginalCompartment
                };
                await Navigation.PushAsync(new NewAlarmPage(originalAlarm));
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro", $"Não foi possível editar: {ex.Message}", "OK");
        }
    }

    private async void OnAlarmTapped(object sender, TappedEventArgs e)
    {
        try
        {
            if (e.Parameter is AlarmDisplayModel alarmDisplay)
            {
                bool confirm = await DisplayAlert("Detalhes do Alarme",
                    $"Horário: {alarmDisplay.Time:hh\\:mm}\n" +
                    $"Compartimento(s): {alarmDisplay.Compartment}\n\n" +
                    $"Deseja editar este alarme?",
                    "Editar", "Cancelar");

                if (confirm)
                {
                    var originalAlarm = new Alarm
                    {
                        Id = alarmDisplay.Id,
                        Time = alarmDisplay.Time,
                        Compartment = alarmDisplay.OriginalCompartment
                    };
                    await Navigation.PushAsync(new NewAlarmPage(originalAlarm));
                }
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro", $"Erro ao processar: {ex.Message}", "OK");
        }
    }

    // Método para testar conexão manualmente
    private async void OnTestConnectionTapped(object sender, TappedEventArgs e)
    {
        try
        {
            if (AlarmService.IsConnected)
            {
                await DisplayAlert("Conectado", "Dispositivo conectado ao ESP32 com sucesso!", "OK");
            }
            else
            {
                bool connect = await DisplayAlert("Desconectado",
                    "Deseja conectar ao ESP32 agora?",
                    "Sim", "Não");

                if (connect)
                {
                    bool connected = await AlarmService.ConnectAsync();
                    if (connected)
                    {
                        await DisplayAlert("Sucesso", "Conectado ao ESP32 com sucesso!", "OK");
                        await LoadAlarmsSafelyAsync();
                    }
                    else
                    {
                        await DisplayAlert("Erro", "Falha na conexão. Verifique o IP do dispositivo.", "OK");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro", $"Erro na conexão: {ex.Message}", "OK");
        }
    }
}

// Modelo auxiliar para exibição na CollectionView
public class AlarmDisplayModel
{
    public int Id { get; set; }
    public TimeSpan Time { get; set; }
    public string Compartment { get; set; } = string.Empty;
    public string OriginalCompartment { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}