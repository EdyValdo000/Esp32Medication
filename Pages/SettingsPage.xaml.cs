using Microsoft.Maui.Storage;

namespace Esp32Medication.Pages;

public partial class SettingsPage : ContentPage
{
    const string ThemePrefKey = "AppTheme"; // values: "Light", "Dark", "System"

    public SettingsPage()
    {
        InitializeComponent();

        // Initialize theme switch based on saved preference or current app theme
        LoadThemePreference();
    }

    void LoadThemePreference()
    {
        var pref = Preferences.Get(ThemePrefKey, "System");
        if (pref == "Dark")
        {
            ThemeSwitch.IsToggled = true;
            Application.Current.UserAppTheme = AppTheme.Dark;
        }
        else if (pref == "Light")
        {
            ThemeSwitch.IsToggled = false;
            Application.Current.UserAppTheme = AppTheme.Light;
        }
        else
        {
            // System/default
            ThemeSwitch.IsToggled = Application.Current.RequestedTheme == AppTheme.Dark;
            Application.Current.UserAppTheme = AppTheme.Unspecified;
        }
    }

    private void OnThemeToggled(object sender, ToggledEventArgs e)
    {
        if (e.Value)
        {
            // turn on dark
            Application.Current.UserAppTheme = AppTheme.Dark;
            Preferences.Set(ThemePrefKey, "Dark");
        }
        else
        {
            // set light
            Application.Current.UserAppTheme = AppTheme.Light;
            Preferences.Set(ThemePrefKey, "Light");
        }
    }

    private async void OnConnectionClicked(object sender, EventArgs e)
    {
        // Open IP entry popup
        await Navigation.PushModalAsync(new IpEntryPopup());
    }

    private async void OnNotificationsClicked(object sender, EventArgs e)
    {
        await DisplayAlert("Notificações", "Configurações de notificações não implementadas ainda.", "OK");
    }

    private async void OnAlarmSoundClicked(object sender, EventArgs e)
    {
        // Show the alarm popup (ConnectionPopup is used as the alarm alert)
        await Navigation.PushModalAsync(new ConnectionPopup());
    }
}
