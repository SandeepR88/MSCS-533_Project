using Microsoft.Extensions.Logging;

namespace LocationHeatMapApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .UseMauiMaps()
            .ConfigureFonts(fonts =>
            {
                // Add custom fonts here if the application needs them.
            });

        // Register the database service for dependency injection.
        builder.Services.AddSingleton<Services.LocationDatabase>();
        return builder.Build();
    }
}
