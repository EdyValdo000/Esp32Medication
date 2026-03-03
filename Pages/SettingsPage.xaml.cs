using Esp32Medication.Services;

namespace Esp32Medication.Pages;

public partial class SettingsPage : ContentPage
{
    const string ThemePrefKey = "AppTheme";

    public SettingsPage()
    {
        InitializeComponent();
        LoadThemePreference();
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

    private async void OnConnectionClicked(object sender, EventArgs e)
    {
        await Navigation.PushModalAsync(new IpEntryPopup());
    }

    private async void OnNotificationsClicked(object sender, EventArgs e)
    {
        await DisplayAlert("Notificações", "Configurações de notificações não implementadas ainda.", "OK");
    }

    private async void OnAlarmSoundClicked(object sender, EventArgs e)
    {
        await Navigation.PushModalAsync(new ConnectionPopup());
    }

    private async void OnDeleteAllAlarmsClicked(object sender, EventArgs e)
    {
        // Confirmar com o usuário
        bool confirm = await Shell.Current.DisplayAlertAsync(
            "Eliminar todos os alarmes",
            "Tem certeza que deseja eliminar TODOS os alarmes? Esta ação não pode ser desfeita.",
            "Sim, eliminar",
            "Cancelar");

        if (!confirm) return;        

        try
        {            
            // Chamar o serviço para eliminar todos os alarmes
            await AlarmService.DeleteAllAlarmsAsync();

            // Feedback de sucesso
            await Shell.Current.DisplayAlertAsync("Sucesso", "Todos os alarmes foram eliminados com sucesso!", "OK");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Erro", $"Falha ao eliminar alarmes: {ex.Message}", "OK");
        }
    }

    private async void OnClearHistoryClicked(object sender, EventArgs e)
    {
        // Confirmar com o usuário
        bool confirm = await DisplayAlertAsync(
            "Limpar histórico",
            "Tem certeza que deseja limpar TODO o histórico? Esta ação não pode ser desfeita.",
            "Sim, limpar",
            "Cancelar");

        if (!confirm) return;
        
        try
        {
            // Mostrar indicador de carregamento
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