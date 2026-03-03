using Microsoft.Maui.Storage;

namespace Esp32Medication.Pages;

public partial class IpEntryPopup : ContentPage
{
    public IpEntryPopup()
    {
        InitializeComponent();

        // load existing value if any
        var ip = Preferences.Get("Esp32Ip", string.Empty);
        if (!string.IsNullOrWhiteSpace(ip))
            IpEntry.Text = ip;
    }

    private async void OnCancelClicked(object sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        var ip = IpEntry.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(ip))
        {
            await DisplayAlert("Erro", "Informe um endereço IP válido.", "OK");
            return;
        }

        Preferences.Set("Esp32Ip", ip);
        await DisplayAlert("Sucesso", $"IP salvo: {ip}", "OK");
        await Navigation.PopModalAsync();
    }
}
