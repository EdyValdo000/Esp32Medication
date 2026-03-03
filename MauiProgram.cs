using Microsoft.Extensions.Logging;

namespace Esp32Medication
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("fontello.ttf", "fontello");

                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");

                    fonts.AddFont("MiSans-Regular.ttf", "MiSans-Regular");
                    fonts.AddFont("MiSans-Medium.ttf", "MiSans-Medium");
                    fonts.AddFont("MiSans-Bold.ttf", "MiSans-Bold");                    
                });

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
