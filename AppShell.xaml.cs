using Esp32Medication.Services;

namespace Esp32Medication;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute("connectionpopup", typeof(Pages.ConnectionPopup));
        UpdateConnectionIcon(AlarmService.IsConnected);
        AlarmService.ConnectionChanged += OnConnectionChanged;
    }

    private void OnConnectionChanged(object? sender, bool isConnected)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            UpdateConnectionIcon(isConnected);
        });
    }

    private void UpdateConnectionIcon(bool isConnected)
    {
        if (ConectionIcon != null)
        {
            if (isConnected)
            {
                ConectionIcon.TextColor = (App.Current != null) ? 
                    (Color)App.Current.Resources["Primary"] : Colors.Green;
            }
            else ConectionIcon.TextColor = Colors.Red;
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        AlarmService.ConnectionChanged -= OnConnectionChanged;
    }
}