using FCA_MauiApp.Data;
using FCA_MauiApp.Logging;
using FCA_MauiApp.Services;
using FCA_MauiApp.Services.Auth;
using FCA_MauiApp.Services.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace FCA_MauiApp;

public partial class App : Application
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IAuthService _authService;

    public App(IServiceProvider serviceProvider, IAuthService authService)
    {
        InitializeComponent();

        _serviceProvider = serviceProvider;
        _authService = authService;

        try
        {
            // Aplicar migrations pendentes (cria banco se nao existir)
            using var scope = serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            dbContext.Database.Migrate();
            Log.Information("Database path: {Path}", DatabaseService.GetDatabasePath());
            Log.Information("Banco de dados migrado com sucesso");

            // Initialize ClientIdService to avoid database locks during transactions
            var clientIdService = serviceProvider.GetRequiredService<IClientIdService>();
            clientIdService.InitializeAsync().GetAwaiter().GetResult();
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

        window.Created += async (s, e) =>
        {
            await InitializeAuthenticationAsync();
        };

        window.Destroying += (s, e) =>
        {
            Log.Information("Aplicacao sendo encerrada");
            LoggingConfiguration.CloseAndFlush();
        };

        return window;
    }

    private async Task InitializeAuthenticationAsync()
    {
        try
        {
            Log.Information("Verificando sessao existente...");
            var hasValidSession = await _authService.TryRestoreSessionAsync();

            if (hasValidSession)
            {
                Log.Information("Sessao restaurada, navegando para pagina principal");
                await Shell.Current.GoToAsync("//todos");
            }
            else
            {
                Log.Information("Nenhuma sessao valida, permanecendo na pagina de login");
                await Shell.Current.GoToAsync("//login");
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Erro ao verificar sessao");
            await Shell.Current.GoToAsync("//login");
        }
    }
}
