using FCA_MauiApp.Extensions;
using FCA_MauiApp.Logging;
using FCA_MauiApp.Services.Kafka;
using FCA_MauiApp.Services.Outbox;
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
        builder.Services.AddKafkaServices();
        builder.Services.AddOutboxServices();

        var app = builder.Build();

        // Start Kafka consumer service
        var kafkaService = app.Services.GetRequiredService<KafkaConsumerService>();
        kafkaService.Start();
        Log.Information("Kafka consumer service iniciado");

        // Start Outbox relay service
        var outboxRelayService = app.Services.GetRequiredService<OutboxRelayService>();
        outboxRelayService.Start();
        Log.Information("Outbox relay service iniciado");

        return app;
    }
}
