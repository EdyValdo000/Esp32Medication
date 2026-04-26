using Esp32Medication.Services;

namespace Esp32Medication.Pages;

public partial class SettingsPage : ContentPage
{
    const string ThemePrefKey = "AppTheme";
    private Dictionary<int, string> _compartmentNames = new();

    // Variáveis para armazenar os ângulos atuais
    private int _comp1Angle = 0;
    private int _comp2Angle = 83;  // Ângulo padrão para parado
    private int _comp3Angle = 0;

    public SettingsPage()
    {
        InitializeComponent();
        LoadThemePreference();
        CarregarNomesCompartimentos();

        // Esconder labels de status inicialmente
        DateTimeStatusLabel.IsVisible = false;
        CompartmentStatusLabel.IsVisible = false;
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

    private void CarregarNomesCompartimentos()
    {
        // Carregar nomes salvos dos compartimentos
        for (int i = 1; i <= 3; i++)
        {
            string savedName = Preferences.Get($"CompartmentName_{i}", $"Comp. {i}");
            _compartmentNames[i] = savedName;
        }

        // Atualizar textos dos botões com os nomes personalizados
        AtualizarTextosBotoes();
    }

    private void AtualizarTextosBotoes()
    {
        // Atualizar textos dos botões com os nomes personalizados, mantendo o estado atual
        AtualizarBotaoCompartimento1();
        AtualizarBotaoCompartimento2();
        AtualizarBotaoCompartimento3();
    }

    private void AtualizarBotaoCompartimento1()
    {
        bool isOpen = _comp1Angle == 100;
        Comp1Btn.Text = isOpen ? $"{_compartmentNames[1]} (Aberto)" : $"{_compartmentNames[1]} (Fechado)";
        Comp1AngleLabel.Text = $"Ângulo: {_comp1Angle}°";
    }

    private void AtualizarBotaoCompartimento2()
    {
        bool isRunning = _comp2Angle == 105;
        if (isRunning)
            Comp2Btn.Text = $"{_compartmentNames[2]} (Girando)";
        else
            Comp2Btn.Text = $"{_compartmentNames[2]} (Parado)";
        Comp2AngleLabel.Text = $"Ângulo: {_comp2Angle}°";
    }

    private void AtualizarBotaoCompartimento3()
    {
        bool isOpen = _comp3Angle == 100;
        Comp3Btn.Text = isOpen ? $"{_compartmentNames[3]} (Aberto)" : $"{_compartmentNames[3]} (Fechado)";
        Comp3AngleLabel.Text = $"Ângulo: {_comp3Angle}°";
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

    // ==================== COMANDOS DOS COMPARTIMENTOS (antigos servos) ====================
    private async void OnCompartment1Clicked(object sender, EventArgs e)
    {
        if (!AlarmService.IsConnected)
        {
            await ShowStatusMessage(CompartmentStatusLabel, "ERRO: Dispositivo não conectado!", true);
            return;
        }

        // Alternar entre 0° e 100°
        int novoAngulo = _comp1Angle == 100 ? 0 : 100;

        bool result = await AlarmService.ControlServoAsync(1, novoAngulo);
        if (result)
        {
            _comp1Angle = novoAngulo;
            AtualizarBotaoCompartimento1();

            string acao = novoAngulo == 100 ? "aberto" : "fechado";
            await ShowStatusMessage(CompartmentStatusLabel, $"✓ {_compartmentNames[1]} {acao} (ângulo: {novoAngulo}°)");
        }
        else
        {
            await ShowStatusMessage(CompartmentStatusLabel, $"ERRO: Falha ao controlar {_compartmentNames[1]}", true);
        }
    }

    private async void OnCompartment2Clicked(object sender, EventArgs e)
    {
        if (!AlarmService.IsConnected)
        {
            await ShowStatusMessage(CompartmentStatusLabel, "ERRO: Dispositivo não conectado!", true);
            return;
        }

        // Compartimento 2 (servo contínuo) - alternar entre 83° (parado) e 105° (girando)
        int novoAngulo = _comp2Angle == 105 ? 83 : 105;

        bool result = await AlarmService.ControlServoAsync(2, novoAngulo);
        if (result)
        {
            _comp2Angle = novoAngulo;
            AtualizarBotaoCompartimento2();

            string acao = novoAngulo == 105 ? "girando" : "parado";
            await ShowStatusMessage(CompartmentStatusLabel, $"✓ {_compartmentNames[2]} {acao} (ângulo: {novoAngulo}°)");
        }
        else
        {
            await ShowStatusMessage(CompartmentStatusLabel, $"ERRO: Falha ao controlar {_compartmentNames[2]}", true);
        }
    }

    private async void OnCompartment3Clicked(object sender, EventArgs e)
    {
        if (!AlarmService.IsConnected)
        {
            await ShowStatusMessage(CompartmentStatusLabel, "ERRO: Dispositivo não conectado!", true);
            return;
        }

        // Alternar entre 0° e 100°
        int novoAngulo = _comp3Angle == 100 ? 0 : 100;

        bool result = await AlarmService.ControlServoAsync(3, novoAngulo);
        if (result)
        {
            _comp3Angle = novoAngulo;
            AtualizarBotaoCompartimento3();

            string acao = novoAngulo == 100 ? "aberto" : "fechado";
            await ShowStatusMessage(CompartmentStatusLabel, $"✓ {_compartmentNames[3]} {acao} (ângulo: {novoAngulo}°)");
        }
        else
        {
            await ShowStatusMessage(CompartmentStatusLabel, $"ERRO: Falha ao controlar {_compartmentNames[3]}", true);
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