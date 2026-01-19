# FCA Desktop App

Aplicativo desktop multiplataforma desenvolvido com .NET MAUI.

## Tecnologias

- **.NET 10.0** - Framework base
- **.NET MAUI** - UI multiplataforma (Android, iOS, macOS, Windows)
- **Entity Framework Core 9.0** - ORM com SQLite
- **Apache Kafka / Redpanda** - Streaming de eventos para sincronizacao em tempo real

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

### Mensageria / Streaming

| Pacote | Versao | Descricao |
|--------|--------|-----------|
| `Confluent.Kafka` | 2.6.1 | Cliente Kafka para consumo de eventos em tempo real |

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
│   ├── ApiSettings.cs                  # Configuracoes da API (URL, timeout)
│   └── KafkaSettings.cs                # Configuracoes do Kafka (bootstrap servers, topics)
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
│   ├── Entities/                       # Entidades do banco de dados
│   │   ├── ClientSettings.cs           # ClientId unico + LastSequence (Outbox)
│   │   ├── OutboxEvent.cs              # Evento pendente de publicacao (Outbox)
│   │   ├── ProcessedEvent.cs           # Eventos Kafka processados (deduplicacao)
│   │   ├── TenantData.cs               # Dados do tenant/organizacao
│   │   ├── TodoItem.cs                 # Item de todo sincronizado via Kafka
│   │   ├── TodoList.cs                 # Lista de todos sincronizada via Kafka
│   │   ├── UserPermission.cs           # Permissoes do usuario
│   │   ├── UserRole.cs                 # Roles do usuario
│   │   └── UserSession.cs              # Sessao do usuario (token, dados)
│   │
│   ├── Enums/
│   │   └── TodoPriority.cs             # Enum de prioridade (None, Low, Medium, High, Critical)
│   │
│   └── Events/                         # DTOs de eventos Kafka
│       ├── ClientEventEnvelope.cs      # Envelope para eventos cliente->backend
│       ├── ClientEventPayloads.cs      # Payloads: TodoListPayload, TodoItemPayload
│       ├── IntegrationEventBase.cs     # Classe base para eventos do servidor
│       ├── TodoItemEvents.cs           # Eventos de TodoItem (Created, Updated, Completed, Deleted)
│       └── TodoListEvents.cs           # Eventos de TodoList (Created, Updated, Deleted)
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
│   │
│   ├── Client/                         # Identificacao do cliente
│   │   ├── IClientIdService.cs         # Interface do servico de ClientId
│   │   └── ClientIdService.cs          # Gerencia ClientId unico e sequencia
│   │
│   ├── Connectivity/                   # Monitoramento de conectividade
│   │   ├── IConnectivityService.cs     # Interface do servico
│   │   └── ConnectivityService.cs      # MAUI Connectivity API wrapper
│   │
│   ├── Kafka/                          # Consumer e Producer Kafka
│   │   ├── IKafkaConsumerService.cs    # Interface do consumer
│   │   ├── KafkaConsumerService.cs     # Background service com reconexao automatica
│   │   ├── IKafkaProducerService.cs    # Interface do producer
│   │   └── KafkaProducerService.cs     # Producer para eventos do cliente
│   │
│   ├── Outbox/                         # Outbox Pattern
│   │   ├── IOutboxService.cs           # Interface do servico de outbox
│   │   ├── OutboxService.cs            # CRUD de eventos outbox
│   │   ├── IOutboxRelayService.cs      # Interface do relay
│   │   └── OutboxRelayService.cs       # Background service que publica eventos
│   │
│   ├── Session/                        # Gerenciamento de sessao
│   │   ├── ISessionService.cs
│   │   └── SessionService.cs           # Persistencia de sessao no SQLite
│   │
│   ├── Sync/                           # Sincronizacao de dados via Kafka (servidor->cliente)
│   │   ├── ITodoSyncService.cs         # Interface do servico de sync
│   │   └── TodoSyncService.cs          # Processa eventos e persiste no SQLite
│   │
│   ├── Todo/                           # CRUD de Todos com Outbox Pattern
│   │   ├── ITodoService.cs             # Interface do servico de todos
│   │   └── TodoService.cs              # CRUD atomico (entidade + outbox)
│   │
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

## Kafka Consumer - Sincronizacao em Tempo Real

O app consome eventos Kafka/Redpanda para sincronizar Todos do backend em tempo real.

### Arquitetura

```
┌─────────────────────────────────────────────────────────────────────┐
│                          MAUI APP                                    │
├─────────────────────────────────────────────────────────────────────┤
│                                                                      │
│  ┌────────────────────┐     ┌────────────────────────────────────┐  │
│  │ KafkaConsumerService│────►│ TodoSyncService                    │  │
│  │ (Background Service)│     │ - Processa eventos                 │  │
│  │ - Conecta ao Kafka  │     │ - Persiste no SQLite               │  │
│  │ - Reconexao auto    │     │ - Deduplica por EventId            │  │
│  │ - Filtra por tenant │     └────────────────────────────────────┘  │
│  └────────────────────┘                    │                         │
│           │                                ▼                         │
│           │                    ┌────────────────────────────────────┐│
│           │                    │ AppDbContext                       ││
│           │                    │ - TodoList                         ││
│           │                    │ - TodoItem                         ││
│           │                    │ - ProcessedEvent (deduplicacao)    ││
│           │                    └────────────────────────────────────┘│
│           │                                                          │
│           ▼                                                          │
│  ┌────────────────────┐                                             │
│  │ Kafka / Redpanda   │  Topic: todo-server-events.{tenantId}       │
│  │ (Externo)          │                                             │
│  └────────────────────┘                                             │
└─────────────────────────────────────────────────────────────────────┘
```

### Ciclo de Vida do Consumer

```
┌─────────────┐
│  App Inicia │
└──────┬──────┘
       │
       ▼
┌──────────────────────┐
│ KafkaConsumerService │
│      .Start()        │
└──────┬───────────────┘
       │
       ▼
┌──────────────────────┐     Nao
│ Tem sessao valida    │◄────────────┐
│ com TenantId?        │             │
└──────┬───────────────┘             │
       │ Sim                         │
       ▼                             │
┌──────────────────────┐             │
│ Conecta ao Kafka     │             │
│ Topic: todo-server-  │             │
│ events.{tenantId}    │             │
└──────┬───────────────┘             │
       │                             │
       ▼                             │
┌──────────────────────┐             │
│ Loop de Consumo      │             │
│ - Consume mensagem   │             │
│ - Processa evento    │             │
│ - Persiste no SQLite │             │
└──────┬───────────────┘             │
       │                             │
       ▼                             │
┌──────────────────────┐    Sim      │
│ Tenant mudou ou      │─────────────┘
│ conexao perdida?     │
└──────┬───────────────┘
       │ Nao
       ▼
   (continua loop)
```

### Fluxo de Eventos

| Evento no Backend | Evento Kafka | Acao no App |
|-------------------|--------------|-------------|
| Criar TodoList | `TodoListCreatedIntegrationEvent` | Insere nova lista no SQLite |
| Atualizar TodoList | `TodoListUpdatedIntegrationEvent` | Atualiza titulo/descricao |
| Deletar TodoList | `TodoListDeletedIntegrationEvent` | Marca como deletada (soft delete) |
| Criar TodoItem | `TodoItemCreatedIntegrationEvent` | Insere novo item no SQLite |
| Atualizar TodoItem | `TodoItemUpdatedIntegrationEvent` | Atualiza campos do item |
| Completar TodoItem | `TodoItemCompletedIntegrationEvent` | Marca como completado |
| Deletar TodoItem | `TodoItemDeletedIntegrationEvent` | Marca como deletado (soft delete) |

### Estrutura dos Eventos

Todos os eventos herdam de `IntegrationEventBase`:

```json
{
  "eventId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "occurredOn": "2025-01-19T10:30:00Z",
  "eventType": "TodoItemCreatedIntegrationEvent",
  "tenantId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "originClientId": null,
  "originEventId": null
}
```

Exemplo de `TodoItemCreatedIntegrationEvent`:

```json
{
  "eventId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "occurredOn": "2025-01-19T10:30:00Z",
  "eventType": "TodoItemCreatedIntegrationEvent",
  "tenantId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "todoItemId": "a1b2c3d4-5678-90ab-cdef-1234567890ab",
  "todoListId": "f0e9d8c7-6543-21ba-fedc-ba9876543210",
  "title": "Comprar leite",
  "description": "Leite integral 1L",
  "dueDate": "2025-01-20T18:00:00Z",
  "priority": 2,
  "createdAt": "2025-01-19T10:30:00Z"
}
```

### Comportamento de Offset

O consumer usa `AutoOffsetReset.Earliest` com `EnableAutoCommit = true`:

| Cenario | Comportamento do Offset |
|---------|-------------------------|
| **Primeiro login** (sem offset commitado) | Le TODOS os eventos desde o inicio do topico |
| **Re-login** (mesmo tenant/maquina) | Resume do ultimo offset commitado |
| **Login com tenant diferente** | Le desde o inicio (topico diferente) |
| **Login em maquina diferente** | Le desde o inicio (GroupId diferente) |

**GroupId**: `maui-client-{MachineName}` (ex: `maui-client-DESKTOP-ABC123`)

### Deduplicacao

A tabela `ProcessedEvents` evita reprocessamento de eventos duplicados:

```
┌─────────────────────────────────────────────────────────────┐
│                    ProcessedEvents                          │
├──────────────────────────────┬───────────────┬──────────────┤
│ EventId (PK)                 │ EventType     │ ProcessedAt  │
├──────────────────────────────┼───────────────┼──────────────┤
│ 3fa85f64-5717-4562-b3fc-...  │ TodoItem...   │ 2025-01-19   │
│ 7c9e6679-7425-40de-944b-...  │ TodoList...   │ 2025-01-19   │
└──────────────────────────────┴───────────────┴──────────────┘
```

Fluxo de deduplicacao:

```
Evento recebido
      │
      ▼
┌─────────────────────┐     Sim
│ EventId existe em   │──────────► Ignora (ja processado)
│ ProcessedEvents?    │
└─────────┬───────────┘
          │ Nao
          ▼
    Processa evento
          │
          ▼
    Insere EventId em
    ProcessedEvents
          │
          ▼
    SaveChanges()
```

### Reconexao Automatica

O consumer reconecta automaticamente em caso de falha:

```csharp
// Configuracao de reconexao
ReconnectDelaySeconds = 5  // Aguarda 5s antes de reconectar
SessionTimeoutMs = 45000   // Timeout de sessao Kafka
```

Cenarios de reconexao:

| Situacao | Comportamento |
|----------|---------------|
| Kafka indisponivel | Tenta reconectar a cada 5s |
| Rede cai temporariamente | Reconecta quando rede volta |
| Tenant muda (logout/login) | Desconecta e reconecta ao novo topico |
| Erro de consumo | Log do erro e continua consumindo |

### Configuracao do Kafka

A configuracao e feita via `KafkaSettings`:

```csharp
public class KafkaSettings
{
    public string BootstrapServers { get; set; } = "localhost:19092";
    public string ConsumerGroupPrefix { get; set; } = "maui-client";
    public string TopicPrefix { get; set; } = "todo-server-events";
    public int ReconnectDelaySeconds { get; set; } = 5;
    public int SessionTimeoutMs { get; set; } = 45000;
    public bool EnableAutoCommit { get; set; } = true;
    public bool EnableKafkaConsumer { get; set; } = true;
}
```

Para customizar, passe as configuracoes em `MauiProgram.cs`:

```csharp
builder.Services.AddKafkaServices(new KafkaSettings
{
    BootstrapServers = "meu-kafka:9092",
    EnableKafkaConsumer = true
});
```

### Entidades de Sincronizacao

#### TodoList

```csharp
public class TodoList
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string UserId { get; set; }
    public string Title { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }        // Soft delete
    public DateTime? DeletedAt { get; set; }
    public ICollection<TodoItem> Items { get; set; }
}
```

#### TodoItem

```csharp
public class TodoItem
{
    public Guid Id { get; set; }
    public Guid TodoListId { get; set; }
    public Guid TenantId { get; set; }
    public string Title { get; set; }
    public string? Description { get; set; }
    public bool IsCompleted { get; set; }
    public DateTime? DueDate { get; set; }
    public TodoPriority Priority { get; set; }  // None, Low, Medium, High, Critical
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public bool IsDeleted { get; set; }         // Soft delete
    public DateTime? DeletedAt { get; set; }
}
```

### Monitoramento

O `KafkaConsumerService` expoe propriedades para monitoramento:

```csharp
public interface IKafkaConsumerService
{
    bool IsConnected { get; }           // Status da conexao
    string? CurrentTopic { get; }       // Topico atual
    event EventHandler<bool>? ConnectionStatusChanged;  // Evento de mudanca
}
```

Uso em um ViewModel:

```csharp
public class StatusViewModel : ObservableObject
{
    private readonly IKafkaConsumerService _kafkaService;

    public StatusViewModel(IKafkaConsumerService kafkaService)
    {
        _kafkaService = kafkaService;
        _kafkaService.ConnectionStatusChanged += OnConnectionChanged;
    }

    private void OnConnectionChanged(object? sender, bool isConnected)
    {
        // Atualizar UI com status de conexao
    }
}
```

### Requisitos para Teste

1. **Redpanda/Kafka rodando**: O backend deve ter o broker disponivel
2. **Usuario logado**: O consumer so conecta apos login com tenant valido
3. **Topico existente**: O topico `todo-server-events.{tenantId}` deve existir

```bash
# Iniciar Redpanda (no diretorio do backend)
docker-compose up -d

# Verificar topicos
rpk topic list

# Consumir manualmente para debug
rpk topic consume todo-server-events.{tenantId}
```

## Outbox Pattern - Publicacao de Eventos do Cliente

O app implementa o **Outbox Pattern** para publicar eventos do cliente para o backend de forma confiavel, com suporte a operacoes offline.

### Arquitetura

```
┌─────────────────────────────────────────────────────────────────────────┐
│                              MAUI APP                                    │
├─────────────────────────────────────────────────────────────────────────┤
│                                                                          │
│   User Action (Create/Update/Delete Todo)                               │
│         │                                                                │
│         ▼                                                                │
│   ┌─────────────────┐                                                   │
│   │  TodoService    │                                                   │
│   │  - Begin TX     │                                                   │
│   │  - Save Entity  │                                                   │
│   │  - Add Outbox   │                                                   │
│   │  - Commit TX    │◄── Mesma transacao = atomicidade                  │
│   └────────┬────────┘                                                   │
│            │                                                             │
│            ▼                                                             │
│   ┌─────────────────────────────────────────────────────────────────┐   │
│   │ SQLite                                                           │   │
│   │  - TodoLists, TodoItems (entidades)                              │   │
│   │  - OutboxEvents (eventos pendentes)                              │   │
│   │  - ClientSettings (clientId + lastSequence)                      │   │
│   └─────────────────────────────────────────────────────────────────┘   │
│            │                                                             │
│            ▼                                                             │
│   ┌─────────────────┐     ┌─────────────────┐                          │
│   │ OutboxRelay     │────►│ KafkaProducer   │                          │
│   │ Service         │     │ Service         │                          │
│   │ - Poll pending  │     │ - Publish       │                          │
│   │ - Check online  │     │ - Retry logic   │                          │
│   │ - Mark published│     └────────┬────────┘                          │
│   └─────────────────┘              │                                    │
│                                    ▼                                    │
│                    Topic: todo-client-events.{tenantId}                 │
│                                    │                                    │
└────────────────────────────────────┼────────────────────────────────────┘
                                     ▼
                              ┌──────────────┐
                              │   Backend    │
                              │  (Consumer)  │
                              └──────────────┘
```

### Fluxo de Criacao de Todo com Outbox

```csharp
public async Task<TodoList> CreateTodoListAsync(string title, string? description)
{
    await using var db = await _dbContextFactory.CreateDbContextAsync();
    await using var transaction = await db.Database.BeginTransactionAsync();

    try
    {
        // 1. Criar entidade
        var todoList = new TodoList { Id = Guid.NewGuid(), Title = title, ... };
        db.TodoLists.Add(todoList);

        // 2. Criar evento outbox NA MESMA TRANSACAO
        await _outboxService.AddEventAsync(db, todoList.Id, "TodoListCreated",
            new TodoListPayload { Title = title, Description = description });

        // 3. Salvar e commitar
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return todoList;
    }
    catch
    {
        await transaction.RollbackAsync();
        throw;
    }
}
```

### Formato de Evento (Backend espera)

```json
{
  "eventId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "entityId": "a1b2c3d4-5678-90ab-cdef-1234567890ab",
  "eventType": "TodoListCreated",
  "userId": "user@example.com",
  "tenantId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "clientId": "f0e9d8c7-6543-21ba-fedc-ba9876543210",
  "localSequence": 1,
  "clientTimestamp": "2026-01-19T12:30:00Z",
  "payload": "{\"title\":\"Minha Lista\", \"description\":\"Descricao\"}"
}
```

### Tipos de Eventos

| Evento | Descricao |
|--------|-----------|
| `TodoListCreated` | Lista criada |
| `TodoListUpdated` | Lista atualizada |
| `TodoListDeleted` | Lista deletada (soft delete) |
| `TodoItemCreated` | Item criado |
| `TodoItemUpdated` | Item atualizado |
| `TodoItemCompleted` | Item marcado como completo |
| `TodoItemDeleted` | Item deletado (soft delete) |

### Payloads

**TodoListPayload:**
```json
{
  "title": "string",
  "description": "string?"
}
```

**TodoItemPayload:**
```json
{
  "title": "string",
  "description": "string?",
  "dueDate": "datetime?",
  "priority": "None|Low|Medium|High|Critical",
  "todoListId": "guid",
  "isCompleted": "bool"
}
```

### Ciclo de Vida do OutboxRelayService

```
┌─────────────┐
│  App Inicia │
└──────┬──────┘
       │
       ▼
┌──────────────────────┐
│ OutboxRelayService   │
│      .Start()        │
└──────┬───────────────┘
       │
       ▼
┌──────────────────────┐
│ Loop infinito        │◄─────────────────────┐
│ (a cada 5 segundos)  │                      │
└──────┬───────────────┘                      │
       │                                      │
       ▼                                      │
┌──────────────────────┐     Nao              │
│ Tem conectividade?   │─────────────────────►│
└──────┬───────────────┘                      │
       │ Sim                                  │
       ▼                                      │
┌──────────────────────┐     Nao              │
│ Tem sessao valida    │─────────────────────►│
│ com TenantId?        │                      │
└──────┬───────────────┘                      │
       │ Sim                                  │
       ▼                                      │
┌──────────────────────┐     Nao              │
│ Kafka producer ready?│─────────────────────►│
└──────┬───────────────┘                      │
       │ Sim                                  │
       ▼                                      │
┌──────────────────────┐                      │
│ Buscar eventos       │                      │
│ pendentes (PublishedAt│                     │
│ == null)             │                      │
└──────┬───────────────┘                      │
       │                                      │
       ▼                                      │
┌──────────────────────┐                      │
│ Para cada evento:    │                      │
│ - Publicar no Kafka  │                      │
│ - Se OK: marcar      │                      │
│   PublishedAt        │                      │
│ - Se erro: increment │                      │
│   RetryCount         │                      │
└──────┬───────────────┘                      │
       │                                      │
       ▼                                      │
┌──────────────────────┐                      │
│ Cleanup eventos      │                      │
│ antigos (>7 dias)    │──────────────────────┘
└──────────────────────┘
```

### Entidades do Outbox

#### OutboxEvent

```csharp
public class OutboxEvent
{
    public Guid EventId { get; set; }           // PK, idempotencia
    public Guid EntityId { get; set; }          // ID da entidade
    public string EventType { get; set; }       // "TodoListCreated", etc.
    public string UserId { get; set; }          // Usuario que criou
    public Guid TenantId { get; set; }          // Tenant
    public Guid ClientId { get; set; }          // ID unico do dispositivo
    public long LocalSequence { get; set; }     // Sequencia local (ordenacao)
    public DateTime ClientTimestamp { get; set; } // Quando ocorreu
    public string Payload { get; set; }         // JSON do payload
    public DateTime CreatedAt { get; set; }     // Quando foi inserido
    public DateTime? PublishedAt { get; set; }  // null = pendente
    public int RetryCount { get; set; }         // Tentativas de publicacao
    public string? LastError { get; set; }      // Ultimo erro
}
```

#### ClientSettings

```csharp
public class ClientSettings
{
    public int Id { get; set; }                 // Sempre 1 (single row)
    public Guid ClientId { get; set; }          // UUID unico do dispositivo
    public long LastLocalSequence { get; set; } // Ultima sequencia usada
    public DateTime CreatedAt { get; set; }     // Criacao do cliente
}
```

### Servicos do Outbox

| Servico | Descricao |
|---------|-----------|
| `IClientIdService` | Gerencia ClientId unico e sequencia local |
| `IConnectivityService` | Monitora status online/offline (MAUI Connectivity API) |
| `IOutboxService` | CRUD de eventos outbox |
| `IOutboxRelayService` | Background service que publica eventos |
| `IKafkaProducerService` | Producer Kafka |
| `ITodoService` | CRUD de Todos com transacao atomica (entidade + outbox) |

### Configuracao do Producer

```csharp
public class KafkaSettings
{
    // ... configuracoes existentes do consumer ...

    // Producer settings
    public string ClientTopicPrefix { get; set; } = "todo-client-events";
    public bool EnableKafkaProducer { get; set; } = true;
    public int ProducerLingerMs { get; set; } = 5;
    public int ProducerBatchSize { get; set; } = 16384;
    public int OutboxRelayIntervalSeconds { get; set; } = 5;
}
```

### Garantias do Outbox Pattern

| Garantia | Como e alcancada |
|----------|------------------|
| **Atomicidade** | Entidade + Outbox salvos na mesma transacao SQLite |
| **Ordenacao** | LocalSequence garante ordem de publicacao por cliente |
| **Idempotencia** | Backend usa EventId para deduplicacao |
| **Resiliencia** | Eventos persistem ate serem publicados com sucesso |
| **Offline-first** | Eventos sao armazenados localmente e publicados quando online |

### Uso do TodoService

```csharp
public class MeuViewModel
{
    private readonly ITodoService _todoService;

    public MeuViewModel(ITodoService todoService)
    {
        _todoService = todoService;
    }

    public async Task CriarLista()
    {
        // Cria entidade + evento outbox atomicamente
        var lista = await _todoService.CreateTodoListAsync("Minha Lista", "Descricao");

        // Evento sera publicado automaticamente pelo OutboxRelayService
        // quando houver conectividade
    }

    public async Task AdicionarItem(Guid listaId)
    {
        var item = await _todoService.CreateTodoItemAsync(
            listaId,
            "Comprar leite",
            "Leite integral 1L",
            DateTime.Now.AddDays(1),
            TodoPriority.Medium);
    }

    public async Task CompletarItem(Guid itemId)
    {
        await _todoService.CompleteTodoItemAsync(itemId);
    }
}
```

### Monitoramento

```csharp
// Verificar eventos pendentes
var pendingCount = await _outboxService.GetPendingCountAsync();

// Verificar status do relay
var isRelayRunning = _outboxRelayService.IsRunning;

// Verificar conectividade
var isOnline = _connectivityService.IsConnected;

// Forcar relay imediato (para testes)
await _outboxRelayService.RelayNowAsync();
```

### Teste Offline

1. Desconectar internet
2. Criar Todo via app
3. Verificar que evento esta em `OutboxEvents` (`PublishedAt = null`)
4. Reconectar internet
5. Aguardar 5 segundos (intervalo do relay)
6. Verificar que evento foi publicado (`PublishedAt != null`)

### Teste de Atomicidade

1. Forcar erro apos criar entidade mas antes do commit
2. Verificar que nem entidade nem evento existem no banco
3. Isso garante que nunca teremos entidade sem evento ou vice-versa

## Configuracao

### Banco de Dados

O banco SQLite e criado automaticamente em `FileSystem.AppDataDirectory` com o nome `fca_app.db`.

#### EF Core Migrations

O projeto usa **EF Core Migrations** para gerenciar o schema do banco de dados. Isso permite:
- Atualizar o banco automaticamente ao iniciar o app
- Manter historico de mudancas no schema
- Evitar perda de dados em atualizacoes

**Aplicacao automatica**: O app aplica migrations pendentes automaticamente ao iniciar via `Database.Migrate()`.

#### Comandos de Migration

```bash
# Na pasta FCA_MauiApp/FCA_MauiApp

# Criar nova migration apos alterar entidades
dotnet ef migrations add NomeDaMigration --output-dir Data/Migrations --framework net10.0-windows10.0.19041.0

# Listar migrations
dotnet ef migrations list --framework net10.0-windows10.0.19041.0

# Remover ultima migration (se ainda nao aplicada)
dotnet ef migrations remove --framework net10.0-windows10.0.19041.0

# Gerar script SQL (para inspecao)
dotnet ef migrations script --framework net10.0-windows10.0.19041.0
```

**Nota**: Sempre especifique `--framework net10.0-windows10.0.19041.0` pois o projeto e multi-targeted (MAUI).

#### Estrutura de Migrations

```
Data/
├── Migrations/
│   ├── 20260119173621_InitialCreate.cs           # Migration inicial
│   ├── 20260119173621_InitialCreate.Designer.cs  # Metadata
│   └── AppDbContextModelSnapshot.cs              # Snapshot do modelo atual
├── AppDbContext.cs                               # DbContext principal
└── DesignTimeDbContextFactory.cs                 # Factory para EF Tools
```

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
