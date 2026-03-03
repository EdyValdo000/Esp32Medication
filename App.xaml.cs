using Microsoft.Extensions.DependencyInjection;

namespace Esp32Medication;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        // show splash page first
        return new Window(new Pages.SplashPage());
    }
}