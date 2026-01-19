using FCA_MauiApp.Extensions;
using FCA_MauiApp.Logging;
using Serilog;

namespace FCA_MauiApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        // Configurar Serilog antes de tudo
        LoggingConfiguration.ConfigureSerilog();
        Log.Information("Iniciando aplicacao FCA_MauiApp");

        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // Configurar todos os servicos da aplicacao
        builder.Services.AddAppServices();
        builder.Services.AddApiClients();

        return builder.Build();
    }
}
