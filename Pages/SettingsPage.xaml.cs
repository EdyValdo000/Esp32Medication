using Esp32Medication.Services;

namespace Esp32Medication.Pages;

public partial class SettingsPage : ContentPage
{
    const string ThemePrefKey = "AppTheme";

    public SettingsPage()
    {
        InitializeComponent();
        LoadThemePreference();

        // Esconder labels de status inicialmente
        DateTimeStatusLabel.IsVisible = false;
        ServoStatusLabel.IsVisible = false;
        SimulationStatusLabel.IsVisible = false;
        DateEntry.Text = DateTime.Now.ToString("dd/MM/yyyy/HH:mm");
    }

    void LoadThemePreference()
    {
        var pref = Preferences.Get(ThemePrefKey, "System");
        if (pref == "Dark")
        {
            ThemeSwitch.IsToggled = true;
            Application.Current!.UserAppTheme = AppTheme.Dark;
        }
        else if (pref == "Light")
        {
            ThemeSwitch.IsToggled = false;
            Application.Current!.UserAppTheme = AppTheme.Light;
        }
        else
        {
            ThemeSwitch.IsToggled = Application.Current!.RequestedTheme == AppTheme.Dark;
            Application.Current.UserAppTheme = AppTheme.Unspecified;
        }
    }

    private void OnThemeToggled(object sender, ToggledEventArgs e)
    {
        if (e.Value)
        {
            Application.Current!.UserAppTheme = AppTheme.Dark;
            Preferences.Set(ThemePrefKey, "Dark");
        }
        else
        {
            Application.Current!.UserAppTheme = AppTheme.Light;
            Preferences.Set(ThemePrefKey, "Light");
        }
    }

    private async Task ShowStatusMessage(Label label, string message, bool isError = false)
    {
        label.Text = message;
        label.TextColor = isError ? Colors.Red : Colors.Green;
        label.IsVisible = true;

        await Task.Delay(3000);
        label.IsVisible = false;
    }

    // ==================== COMANDOS DE DATA/HORA ====================
    private async void SendDateTimeCommand(object sender, EventArgs e)
    {
        if (!AlarmService.IsConnected)
        {
            await ShowStatusMessage(DateTimeStatusLabel, "ERRO: Dispositivo não conectado!", true);
            return;
        }

        string dataHora = DateEntry.Text?.Trim()!;
        if (string.IsNullOrEmpty(dataHora))
        {
            await ShowStatusMessage(DateTimeStatusLabel, "ERRO: Formato inválido! Use DD/MM/AAAA/HH:MM", true);
            return;
        }

        // Validar formato: DD/MM/AAAA/HH:MM
        var parts = dataHora.Split('/');
        if (parts.Length != 4)
        {
            await ShowStatusMessage(DateTimeStatusLabel, "ERRO: Use formato DD/MM/AAAA/HH:MM", true);
            return;
        }

        var timeParts = parts[3].Split(':');
        if (timeParts.Length != 2)
        {
            await ShowStatusMessage(DateTimeStatusLabel, "ERRO: Use formato HH:MM", true);
            return;
        }

        try
        {
            string cmd = $"H/{dataHora}*";
            string? response = await AlarmService.SendRawCommandAsync(cmd);

            if (response?.Contains("OK") == true)
            {
                await ShowStatusMessage(DateTimeStatusLabel, $"✓ Data/Hora atualizada: {dataHora}");
            }
            else
            {
                await ShowStatusMessage(DateTimeStatusLabel, $"ERRO: {response ?? "Sem resposta"}", true);
            }
        }
        catch (Exception ex)
        {
            await ShowStatusMessage(DateTimeStatusLabel, $"ERRO: {ex.Message}", true);
        }
    }

    // ==================== COMANDOS DOS SERVOS ====================
    private async void OnServo1Clicked(object sender, EventArgs e)
    {
        if (!AlarmService.IsConnected)
        {
            await ShowStatusMessage(ServoStatusLabel, "ERRO: Dispositivo não conectado!", true);
            return;
        }

        // Alternar entre 0° e 90°
        bool isOpen = Servo1Btn.Text?.Contains("100") ?? false;
        int angulo = isOpen ? 0 : 100;

        bool result = await AlarmService.ControlServoAsync(1, angulo);
        if (result)
        {
            Servo1Btn.Text = angulo == 100 ? "Servo 1 (100°)" : "Servo 1 (0°)";
            await ShowStatusMessage(ServoStatusLabel, $"✓ Servo 1 movido para {angulo}°");
        }
        else
        {
            await ShowStatusMessage(ServoStatusLabel, "ERRO: Falha ao controlar servo 1", true);
        }
    }

    private async void OnServo2Clicked(object sender, EventArgs e)
    {
        if (!AlarmService.IsConnected)
        {
            await ShowStatusMessage(ServoStatusLabel, "ERRO: Dispositivo não conectado!", true);
            return;
        }

        // Servo 2 (contínuo) - alternar entre 83° e 105°
        // 83°: Gira num sentido
        // 105°: Gira no sentido oposto
        int anguloMax = 105, anguloMin = 83;
        bool isOpen = Servo2Btn.Text?.Contains($"{anguloMax}°") ?? false;
        int angulo = isOpen ? anguloMin : anguloMax;

        bool result = await AlarmService.ControlServoAsync(2, angulo);
        if (result)
        {
            Servo2Btn.Text = angulo == anguloMax ? $"Servo 2 ({anguloMax}°)" : $"Servo 2 ({anguloMin}°)";
            string msg = angulo == anguloMax ? "Servo 2 girando sentido A" : "Servo 2 girando sentido B";
            await ShowStatusMessage(ServoStatusLabel, $"✓ {msg} (gira por 150ms)");
        }
        else
        {
            await ShowStatusMessage(ServoStatusLabel, "ERRO: Falha ao controlar servo 2", true);
        }
    }

    private async void OnServo3Clicked(object sender, EventArgs e)
    {
        if (!AlarmService.IsConnected)
        {
            await ShowStatusMessage(ServoStatusLabel, "ERRO: Dispositivo não conectado!", true);
            return;
        }

        // Alternar entre 0° e 100°
        bool isOpen = Servo3Btn.Text?.Contains("100") ?? false;
        int angulo = isOpen ? 0 : 100;

        bool result = await AlarmService.ControlServoAsync(3, angulo);
        if (result)
        {
            Servo3Btn.Text = angulo == 100 ? "Servo 3 (100°)" : "Servo 3 (0°)";
            await ShowStatusMessage(ServoStatusLabel, $"✓ Servo 3 movido para {angulo}°");
        }
        else
        {
            await ShowStatusMessage(ServoStatusLabel, "ERRO: Falha ao controlar servo 3", true);
        }
    }

    // ==================== SIMULAÇÃO DE TEMPO ====================
    private async void OnSetSpeedClicked(object sender, EventArgs e)
    {
        if (!AlarmService.IsConnected)
        {
            await ShowStatusMessage(SimulationStatusLabel, "ERRO: Dispositivo não conectado!", true);
            return;
        }

        if (!float.TryParse(SpeedEntry.Text, out float velocidade))
        {
            await ShowStatusMessage(SimulationStatusLabel, "ERRO: Velocidade inválida! Use 0.1 a 10.0", true);
            return;
        }

        if (velocidade < 0.1f || velocidade > 10.0f)
        {
            await ShowStatusMessage(SimulationStatusLabel, "ERRO: Velocidade deve estar entre 0.1 e 10.0", true);
            return;
        }

        try
        {
            string cmd = $"T/{velocidade}*";
            string? response = await AlarmService.SendRawCommandAsync(cmd);

            if (response?.Contains("OK") == true)
            {
                string msg = velocidade == 1.0 ? "Modo normal (1.0x)" :
                            velocidade > 1.0 ? $"Tempo acelerado: {velocidade}x mais rápido" :
                                               $"Tempo desacelerado: {velocidade}x mais lento";
                await ShowStatusMessage(SimulationStatusLabel, $"✓ {msg}");
            }
            else
            {
                await ShowStatusMessage(SimulationStatusLabel, $"ERRO: {response ?? "Sem resposta"}", true);
            }
        }
        catch (Exception ex)
        {
            await ShowStatusMessage(SimulationStatusLabel, $"ERRO: {ex.Message}", true);
        }
    }

    private async void OnResetTimeClicked(object sender, EventArgs e)
    {
        if (!AlarmService.IsConnected)
        {
            await ShowStatusMessage(SimulationStatusLabel, "ERRO: Dispositivo não conectado!", true);
            return;
        }

        try
        {
            string? response = await AlarmService.SendRawCommandAsync("TR*");

            if (response?.Contains("OK") == true)
            {
                await ShowStatusMessage(SimulationStatusLabel, "✓ Tempo resetado para o valor real do RTC");
                SpeedEntry.Text = "1.0";
            }
            else
            {
                await ShowStatusMessage(SimulationStatusLabel, $"ERRO: {response ?? "Sem resposta"}", true);
            }
        }
        catch (Exception ex)
        {
            await ShowStatusMessage(SimulationStatusLabel, $"ERRO: {ex.Message}", true);
        }
    }

    // ==================== COMANDOS EXISTENTES ====================
    private async void OnConnectionClicked(object sender, EventArgs e)
    {
        await Navigation.PushModalAsync(new IpEntryPopup());
    }

    private async void OnNotificationsClicked(object sender, EventArgs e)
    {
        await DisplayAlertAsync("Notificações", "Configurações de notificações não implementadas ainda.", "OK");
    }

    private async void OnAlarmSoundClicked(object sender, EventArgs e)
    {
        await Navigation.PushModalAsync(new ConnectionPopup());
    }

    private async void OnDeleteAllAlarmsClicked(object sender, EventArgs e)
    {
        bool confirm = await DisplayAlertAsync(
            "Eliminar todos os alarmes",
            "Tem certeza que deseja eliminar TODOS os alarmes? Esta ação não pode ser desfeita.",
            "Sim, eliminar",
            "Cancelar");

        if (!confirm) return;

        try
        {
            await AlarmService.DeleteAllAlarmsAsync();
            await DisplayAlertAsync("Sucesso", "Todos os alarmes foram eliminados com sucesso!", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Erro", $"Falha ao eliminar alarmes: {ex.Message}", "OK");
        }
    }

    private async void OnClearHistoryClicked(object sender, EventArgs e)
    {
        bool confirm = await DisplayAlertAsync(
            "Limpar histórico",
            "Tem certeza que deseja limpar TODO o histórico? Esta ação não pode ser desfeita.",
            "Sim, limpar",
            "Cancelar");

        if (!confirm) return;

        try
        {
            bool result = await AlarmService.ClearHistoryAsync();
            if (result)
            {
                await DisplayAlertAsync("Sucesso", "Histórico limpo com sucesso!", "OK");
            }
            else
            {
                await DisplayAlertAsync("Aviso", "Histórico local limpo, mas não foi possível sincronizar com o dispositivo.", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Erro", $"Falha ao limpar histórico: {ex.Message}", "OK");
        }
    }
}