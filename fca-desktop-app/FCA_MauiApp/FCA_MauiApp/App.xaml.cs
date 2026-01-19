using FCA_MauiApp.Data;
using FCA_MauiApp.Logging;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace FCA_MauiApp;

public partial class App : Application
{
    public App(IServiceProvider serviceProvider)
    {
        InitializeComponent();

        try
        {
            // Criar banco de dados se nao existir
            using var scope = serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            dbContext.Database.EnsureCreated();
            Log.Information("Banco de dados inicializado com sucesso");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Erro ao inicializar banco de dados");
            throw;
        }
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(new AppShell());

        window.Destroying += (s, e) =>
        {
            Log.Information("Aplicacao sendo encerrada");
            LoggingConfiguration.CloseAndFlush();
        };

        return window;
    }
}
