using Esp32Medication.Models;
using Esp32Medication.Services;

namespace Esp32Medication.Pages;

public partial class AlarmePage : ContentPage
{
    public AlarmePage()
    {
        InitializeComponent();

        AlarmsCollection.ItemsSource = AlarmService.Alarms;

        // Inscrever-se em eventos
        AlarmService.ConnectionChanged += OnConnectionChanged;
        AlarmService.AlarmTriggered += OnAlarmTriggered;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        // Atualizar lista quando a página aparece
        UpdateConnectionStatus();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        AlarmService.ConnectionChanged -= OnConnectionChanged;
        AlarmService.AlarmTriggered -= OnAlarmTriggered;
    }

    private void OnConnectionChanged(object? sender, bool isConnected)
    {
        MainThread.BeginInvokeOnMainThread(UpdateConnectionStatus);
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
                // Mostrar notificação de alarme
                await DisplayAlert("🔔 Alarme Disparado!",
                    $"Compartimento {alarm.Compartment} às {alarm.Time:hh\\:mm}",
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
                var connect = await DisplayAlert("Desconectado",
                    "Conectar ao ESP32 para sincronizar?",
                    "Sim", "Não");

                if (connect)
                {
                    bool connected = await AlarmService.ConnectAsync();
                    if (!connected)
                    {
                        await DisplayAlert("Erro", "Não foi possível conectar ao ESP32", "OK");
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

            AlarmsCollection.ItemsSource = AlarmService.Alarms;

            // Opcional: mostrar mensagem de sucesso
            await DisplayAlert("Sucesso", "Alarmes sincronizados com o dispositivo", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Erro", $"Falha ao sincronizar: {ex.Message}", "OK");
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
        if (sender is ImageButton btn && btn.CommandParameter is Alarm alarm)
        {
            await Navigation.PushAsync(new NewAlarmPage(alarm));
        }
    }

    // Método adicional para testar conexão (opcional)
    private async void OnTestConnectionClicked(object sender, EventArgs e)
    {
        if (AlarmService.IsConnected)
        {
            await DisplayAlert("Conectado", "Dispositivo conectado ao ESP32", "OK");
        }
        else
        {
            var connect = await DisplayAlert("Desconectado",
                "Deseja conectar agora?",
                "Sim", "Não");

            if (connect)
            {
                bool connected = await AlarmService.ConnectAsync();
                if (connected)
                {
                    await DisplayAlert("Sucesso", "Conectado ao ESP32", "OK");
                }
                else
                {
                    await DisplayAlert("Erro", "Falha na conexão", "OK");
                }
            }
        }
    }
}