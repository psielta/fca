# FCA Desktop App

Aplicativo desktop multiplataforma desenvolvido com .NET MAUI.

## Tecnologias

- **.NET 10.0** - Framework base
- **.NET MAUI** - UI multiplataforma (Android, iOS, macOS, Windows)
- **Entity Framework Core 9.0** - ORM com SQLite

## Bibliotecas Instaladas

### Banco de Dados

| Pacote | Versao | Descricao |
|--------|--------|-----------|
| `Microsoft.EntityFrameworkCore.Sqlite` | 9.0.0 | Provider SQLite para EF Core |
| `Microsoft.EntityFrameworkCore.Design` | 9.0.0 | Ferramentas de design-time para migrations |

### Cliente HTTP e API

| Pacote | Versao | Descricao |
|--------|--------|-----------|
| `Microsoft.Extensions.Http` | 10.0.0 | HttpClientFactory para gerenciamento de HttpClient |
| `NSwag.MSBuild` | 14.2.0 | Geracao de cliente C# a partir de OpenAPI/Swagger |

### Serializacao

| Pacote | Versao | Descricao |
|--------|--------|-----------|
| `Newtonsoft.Json` | 13.0.3 | Biblioteca JSON de alto desempenho |

### Validacao

| Pacote | Versao | Descricao |
|--------|--------|-----------|
| `FluentValidation` | 11.11.0 | Validacao fluente de modelos |
| `FluentValidation.DependencyInjectionExtensions` | 11.11.0 | Extensoes para DI |

### Mapeamento de Objetos

| Pacote | Versao | Descricao |
|--------|--------|-----------|
| `AutoMapper` | 13.0.1 | Mapeamento automatico entre objetos |

### Logging

| Pacote | Versao | Descricao |
|--------|--------|-----------|
| `Serilog` | 4.2.0 | Logging estruturado |
| `Serilog.Extensions.Logging` | 9.0.0 | Integracao com Microsoft.Extensions.Logging |
| `Serilog.Sinks.File` | 6.0.0 | Sink para gravacao em arquivos |
| `Serilog.Sinks.Debug` | 3.0.0 | Sink para output de debug |

### MVVM e UI

| Pacote | Versao | Descricao |
|--------|--------|-----------|
| `CommunityToolkit.Mvvm` | 8.4.0 | Toolkit MVVM com source generators |
| `Microsoft.Maui.Controls` | (MauiVersion) | Controles MAUI |

### Desenvolvimento

| Pacote | Versao | Descricao |
|--------|--------|-----------|
| `Microsoft.Extensions.Logging.Debug` | 10.0.0 | Logging para debug |

## Estrutura do Projeto

```
FCA_MauiApp/
├── ApiClient/
│   └── Generated/
│       └── ApiClient.g.cs              # Cliente da API (gerado via NSwag)
│
├── Configuration/
│   └── ApiSettings.cs                  # Configuracoes da API (URL, timeout)
│
├── Controls/                           # Componentes reutilizaveis
│   ├── HeaderControl.xaml              # Header do admin (logo, titulo, user, logout)
│   ├── HeaderControl.xaml.cs
│   ├── SidebarControl.xaml             # Sidebar de navegacao
│   └── SidebarControl.xaml.cs
│
├── Converters/                         # Value Converters para XAML
│   ├── InvertedBoolConverter.cs        # Inverte valor booleano
│   └── LoadingTextConverter.cs         # Texto dinamico baseado em loading
│
├── Data/
│   └── AppDbContext.cs                 # DbContext do EF Core
│
├── Extensions/
│   └── ServiceCollectionExtensions.cs  # Registro de DI (services, pages, viewmodels)
│
├── Logging/
│   └── LoggingConfiguration.cs         # Configuracao do Serilog
│
├── Mapping/
│   └── MappingProfile.cs               # Perfis do AutoMapper
│
├── Models/
│   └── Entities/                       # Entidades do banco de dados
│       ├── TenantData.cs               # Dados do tenant/organizacao
│       ├── UserPermission.cs           # Permissoes do usuario
│       ├── UserRole.cs                 # Roles do usuario
│       └── UserSession.cs              # Sessao do usuario (token, dados)
│
├── Pages/
│   ├── Admin/                          # Paginas da area logada
│   │   ├── DashboardPage.xaml          # Dashboard principal
│   │   └── DashboardPage.xaml.cs
│   ├── LoginPage.xaml                  # Tela de login (responsiva)
│   ├── LoginPage.xaml.cs
│   ├── RegisterPage.xaml               # Tela de cadastro (responsiva)
│   └── RegisterPage.xaml.cs
│
├── Resources/
│   └── Styles/
│       ├── Colors.xaml                 # Paleta de cores
│       └── Styles.xaml                 # Estilos globais (botoes, inputs, sidebar)
│
├── Services/
│   ├── Auth/                           # Servicos de autenticacao
│   │   ├── AuthenticatedHttpClientHandler.cs  # Handler HTTP com token
│   │   ├── AuthService.cs              # Servico de login/registro
│   │   └── IAuthService.cs
│   ├── Session/                        # Gerenciamento de sessao
│   │   ├── ISessionService.cs
│   │   └── SessionService.cs           # Persistencia de sessao no SQLite
│   └── DatabaseService.cs              # Servico de banco de dados
│
├── Validators/                         # Validadores FluentValidation
│   ├── ExampleValidator.cs
│   ├── LoginValidator.cs               # Validacao de login
│   └── RegisterValidator.cs            # Validacao de registro
│
├── ViewModels/                         # ViewModels (MVVM)
│   ├── AdminLayoutViewModel.cs         # VM do layout admin (user info, navegacao)
│   ├── DashboardViewModel.cs           # VM do dashboard
│   ├── LoginViewModel.cs               # VM do login
│   └── RegisterViewModel.cs            # VM do registro
│
├── App.xaml                            # Recursos globais da aplicacao
├── App.xaml.cs                         # Inicializacao da aplicacao
├── AppShell.xaml                       # Shell de navegacao (rotas)
├── AppShell.xaml.cs                    # Registro de rotas
├── MauiProgram.cs                      # Configuracao e DI
├── nswag.json                          # Configuracao do NSwag
└── generate-api-client.ps1             # Script para gerar cliente API
```

## Arquitetura

### Padrao MVVM

O app segue o padrao **Model-View-ViewModel** usando CommunityToolkit.Mvvm:

```
View (XAML) <--Binding--> ViewModel <--Services--> Model/API
```

- **Views** (`Pages/`): Apenas UI, sem logica de negocio
- **ViewModels** (`ViewModels/`): Logica de apresentacao, comandos, estado
- **Models** (`Models/`): Entidades de dados
- **Services** (`Services/`): Logica de negocio, acesso a API e banco

### Fluxo de Navegacao

```
┌─────────────┐     Login OK     ┌──────────────────────────────┐
│  LoginPage  │ ───────────────► │     Admin Layout             │
│  (//login)  │                  │  ┌────────┬───────────────┐  │
└─────────────┘                  │  │ Header │               │  │
       ▲                         │  ├────────┼───────────────┤  │
       │ Logout                  │  │Sidebar │  Dashboard    │  │
       │                         │  │        │  (//admin/    │  │
       └─────────────────────────│  │        │   dashboard)  │  │
                                 │  └────────┴───────────────┘  │
                                 └──────────────────────────────┘
```

### Layout Responsivo

As paginas de autenticacao usam layout responsivo:
- Container centralizado com largura maxima de 400-450px
- Card com bordas arredondadas
- Suporte a tema claro/escuro via `AppThemeBinding`

### Admin Layout

Area logada com layout fixo:
- **Header** (60px): Logo, titulo, info do usuario, botao logout
- **Sidebar** (250px): Menu de navegacao
- **Content Area**: Conteudo dinamico das paginas

### Gerenciamento de Sessao

```
Login API ──► AuthResponse ──► SessionService ──► SQLite (UserSession)
                                     │
                                     ▼
                              Cache em memoria
                                     │
                                     ▼
                         AuthenticatedHttpClientHandler
                              (adiciona token)
```

## Configuracao

### Banco de Dados

O banco SQLite e criado automaticamente em `FileSystem.AppDataDirectory` com o nome `fca_app.db`.

### API Client

O cliente da API e gerado a partir do Swagger do backend. Para regenerar:

```powershell
# Na pasta FCA_MauiApp/FCA_MauiApp
.\generate-api-client.ps1
```

Ou manualmente:

```bash
~/.nuget/packages/nswag.msbuild/14.2.0/tools/Net80/dotnet-nswag.exe run nswag.json
```

**Requisito**: O backend deve estar rodando em `http://localhost:5000`

### Logs

Os logs sao gravados em:
- **Debug**: Output de debug do Visual Studio
- **Arquivo**: `{AppDataDirectory}/logs/fca_app_{data}.log`

Retencao: 7 dias de logs.

## Uso das Bibliotecas

### AutoMapper

```csharp
// Definir mapeamento em Mapping/MappingProfile.cs
CreateMap<SourceDto, DestinationModel>();

// Usar via DI
public class MeuServico
{
    private readonly IMapper _mapper;

    public MeuServico(IMapper mapper) => _mapper = mapper;

    public DestinationModel Converter(SourceDto dto)
    {
        return _mapper.Map<DestinationModel>(dto);
    }
}
```

### FluentValidation

```csharp
// Definir validador em Validators/
public class MeuModeloValidator : AbstractValidator<MeuModelo>
{
    public MeuModeloValidator()
    {
        RuleFor(x => x.Nome).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).EmailAddress();
    }
}

// Usar via DI
public class MeuServico
{
    private readonly IValidator<MeuModelo> _validator;

    public async Task Validar(MeuModelo modelo)
    {
        var result = await _validator.ValidateAsync(modelo);
        if (!result.IsValid)
        {
            // Tratar erros em result.Errors
        }
    }
}
```

### Serilog

```csharp
using Serilog;

// Logging simples
Log.Information("Usuario {UserId} fez login", userId);
Log.Warning("Tentativa de acesso invalido");
Log.Error(exception, "Erro ao processar requisicao");

// Com contexto estruturado
Log.ForContext("Operacao", "Checkout")
   .Information("Pedido {PedidoId} finalizado", pedidoId);
```

### API Client

```csharp
public class AuthService
{
    private readonly IClient _apiClient;

    public AuthService(IClient apiClient) => _apiClient = apiClient;

    public async Task<AuthResponse> Login(string email, string senha)
    {
        return await _apiClient.LoginAsync(new LoginCommand
        {
            Email = email,
            Password = senha
        });
    }
}
```

### CommunityToolkit.Mvvm

```csharp
public partial class MeuViewModel : ObservableObject
{
    [ObservableProperty]
    private string _nome;

    [ObservableProperty]
    private bool _isLoading;

    [RelayCommand]
    private async Task CarregarDados()
    {
        IsLoading = true;
        // ... carregar dados
        IsLoading = false;
    }
}
```

## Build e Execucao

```bash
# Restaurar pacotes
dotnet restore

# Build para Windows
dotnet build -f net10.0-windows10.0.19041.0

# Executar
dotnet run -f net10.0-windows10.0.19041.0
```

## Plataformas Suportadas

| Plataforma | Target Framework |
|------------|------------------|
| Windows | net10.0-windows10.0.19041.0 |
| Android | net10.0-android |
| iOS | net10.0-ios |
| macOS | net10.0-maccatalyst |
