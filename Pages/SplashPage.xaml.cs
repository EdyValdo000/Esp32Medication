using System.Threading.Tasks;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Controls;

namespace Esp32Medication.Pages;

public partial class SplashPage : ContentPage
{
    public SplashPage()
    {
        InitializeComponent();
        // replace logo emoji with fontello glyph (in case XAML couldn't be updated)
        try
        {
            var glyph = char.ConvertFromUtf32(59405);
            var primary = (Color)Application.Current.Resources["Primary"];
            LogoBox.Content = new Label
            {
                FontFamily = "fontello",
                Text = glyph,
                FontSize = 56,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                TextColor = primary
            };
        }
        catch { }

        // start the splash sequence
        _ = RunSplash();
    }

    async Task RunSplash()
    {
        // simple logo pulse
        await LogoBox.ScaleTo(0.95, 250, Easing.CubicInOut);
        await LogoBox.ScaleTo(1.0, 250, Easing.CubicInOut);

        // wait a bit
        await Task.Delay(1200);

        // navigate to main shell
        Application.Current.MainPage = new AppShell();
    }
}
