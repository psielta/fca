# AGENT.md - Guia para Agentes de IA

Documentação técnica para agentes de IA (como Claude) trabalharem efetivamente com o codebase do TodoApp.

## Sumário

- [Visão Geral do Projeto](#visão-geral-do-projeto)
- [Estrutura do Codebase](#estrutura-do-codebase)
- [Padrões de Código](#padrões-de-código)
- [Fluxo de Requisição](#fluxo-de-requisição)
- [API Reference](#api-reference)
- [Client Events (Offline Sync)](#client-events-offline-sync)
- [Segurança](#segurança)
- [Banco de Dados](#banco-de-dados)
- [Testes](#testes)
- [Comandos Úteis](#comandos-úteis)
- [Regras para Modificações](#regras-para-modificações)
- [Checklist de Qualidade](#checklist-de-qualidade)

---

## Visão Geral do Projeto

**TodoApp** é uma API RESTful para gerenciamento de tarefas construída com **.NET 10**.

### Stack Tecnológica

| Categoria | Tecnologia | Versão |
|-----------|------------|--------|
| Framework | .NET / ASP.NET Core | 10.0 |
| ORM | Entity Framework Core | 10.0 |
| Database | PostgreSQL | 16 |
| Mediator | MediatR | 12.x |
| Validation | FluentValidation | 11.x |
| Mapping | AutoMapper | 13.x |
| Auth | JWT Bearer + ASP.NET Core Identity | - |
| Versioning | Asp.Versioning | 8.1 |
| Tests | xUnit + FluentAssertions + Testcontainers | - |
| Observability | Serilog + OpenTelemetry + Seq | - |

### Arquitetura: Clean Architecture + CQRS + Multi-Tenancy

```
┌─────────────────────────────────────────────────────────────┐
│                        WebApi                                │
│              (Controllers, Filters, Middleware)              │
├─────────────────────────────────────────────────────────────┤
│                      Application                             │
│         (Commands, Queries, DTOs, Behaviors, Validators)     │
├─────────────────────────────────────────────────────────────┤
│                     Infrastructure                           │
│          (EF Core, Identity, JWT, Repositories)              │
├─────────────────────────────────────────────────────────────┤
│                        Domain                                │
│              (Entities, Enums, Exceptions, Events)           │
└─────────────────────────────────────────────────────────────┘
```

**Regra de Dependência**: Camadas internas não conhecem camadas externas. Domain não tem dependências. Application depende apenas de Domain.

### Multi-Tenancy

| Aspecto | Implementação |
|---------|---------------|
| **Estratégia** | Tenant-per-row (`tenant_id` em todas as entidades) |
| **Isolamento** | Global Query Filters no EF Core |
| **Identificação** | Claim `tenant_id` no JWT token |
| **Administração** | Primeiro usuário de cada tenant = Administrator |

**Arquivos Críticos para Multi-Tenancy:**

| Arquivo | Responsabilidade |
|---------|------------------|
| `Domain/Entities/Tenant.cs` | Entidade Tenant (Id, Name, Slug, IsActive) |
| `Domain/Common/BaseEntity.cs` | Contém `TenantId` herdado por todas entidades |
| `Infrastructure/Data/ApplicationDbContext.cs` | Global Query Filters por tenant |
| `Infrastructure/Data/Interceptors/AuditableEntityInterceptor.cs` | Auto-preenche TenantId |
| `Infrastructure/Identity/ApplicationUser.cs` | Contém `TenantId` |
| `Infrastructure/Services/CurrentUserService.cs` | Extrai TenantId do JWT |
| `Infrastructure/Identity/JwtService.cs` | Inclui `tenant_id` claim no token |

---

## Estrutura do Codebase

```
fca-app/
├── src/
│   ├── TodoApp.Domain/                    # Camada de Domínio (sem dependências)
│   │   ├── Common/BaseEntity.cs           # Entidade base com audit fields
│   │   ├── Entities/                      # TodoList, TodoItem
│   │   ├── Enums/TodoPriority.cs          # Low=0, Medium=1, High=2, Critical=3
│   │   └── Exceptions/DomainException.cs
│   │
│   ├── TodoApp.Application/               # Lógica de Aplicação
│   │   ├── Common/
│   │   │   ├── Behaviors/                 # UnhandledException, Validation, Logging
│   │   │   ├── Exceptions/                # NotFoundException, ValidationException
│   │   │   ├── Interfaces/                # IApplicationDbContext, ICurrentUserService, IJwtService
│   │   │   ├── Mappings/MappingProfile.cs
│   │   │   └── Models/PaginatedList.cs
│   │   ├── Features/
│   │   │   ├── Auth/Commands/{Login,Register}/
│   │   │   ├── TodoLists/
│   │   │   │   ├── Commands/{Create,Update,Delete}TodoList/
│   │   │   │   └── Queries/{GetTodoLists,GetTodoListById}/
│   │   │   └── TodoItems/
│   │   │       ├── Commands/{Create,Update,Complete,Delete}TodoItem/
│   │   │       └── Queries/{GetTodoItems,GetTodoItemById}/
│   │   └── DependencyInjection.cs
│   │
│   ├── TodoApp.Infrastructure/            # Implementações
│   │   ├── Data/
│   │   │   ├── ApplicationDbContext.cs
│   │   │   ├── Configurations/            # Fluent API (TodoList, TodoItem)
│   │   │   └── Migrations/
│   │   ├── Identity/                      # ApplicationUser, JwtService
│   │   ├── Services/CurrentUserService.cs
│   │   └── DependencyInjection.cs
│   │
│   └── TodoApp.WebApi/                    # API HTTP
│       ├── Configuration/                 # CorsSettings, SecurityHeadersSettings
│       ├── Controllers/                   # Auth, TodoLists, TodoItems
│       ├── Extensions/                    # ApiVersioning, RateLimiting, Security, Resilience
│       ├── Filters/ApiExceptionFilterAttribute.cs
│       ├── Middleware/                    # GlobalException, SecurityHeaders
│       └── Program.cs
│
├── tests/
│   ├── TodoApp.Domain.Tests/              # Testes unitários do domínio
│   ├── TodoApp.Application.Tests/         # Testes de handlers/validators
│   ├── TodoApp.Infrastructure.Tests/      # Testes de serviços
│   └── TodoApp.IntegrationTests/          # Testes E2E com Testcontainers
│
├── docs/architecture.md
├── docker-compose.yml
└── TodoApp.sln
```

### Arquivos Importantes

| Arquivo | Responsabilidade |
|---------|------------------|
| `src/TodoApp.Application/DependencyInjection.cs` | Registro de MediatR, AutoMapper, FluentValidation |
| `src/TodoApp.Infrastructure/DependencyInjection.cs` | Registro de DbContext, Identity, JWT |
| `src/TodoApp.WebApi/Program.cs` | Entry point e middleware pipeline |
| `src/TodoApp.Application/Common/Interfaces/IApplicationDbContext.cs` | Contrato do DbContext |
| `src/TodoApp.WebApi/Middleware/GlobalExceptionMiddleware.cs` | Tratamento de exceções RFC 7807 |

---

## Padrões de Código

### Convenções de Nomenclatura

| Contexto | Convenção | Exemplo |
|----------|-----------|---------|
| Classes C# | PascalCase | `TodoListController`, `CreateTodoListCommand` |
| Interfaces C# | I + PascalCase | `IApplicationDbContext`, `IJwtService` |
| Métodos C# | PascalCase | `GetTodoListsAsync()`, `ValidateAsync()` |
| Variáveis C# | camelCase | `todoList`, `currentUser` |
| Constantes C# | PascalCase | `MaxRetryAttempts` |
| Tabelas DB | snake_case | `todo_lists`, `todo_items` |
| Colunas DB | snake_case | `created_at`, `user_id` |
| Endpoints API | kebab-case (plural) | `/api/v1/todo-lists`, `/api/v1/todo-items` |
| Query Params | camelCase | `?pageSize=20&isCompleted=true` |
| Env Variables | SCREAMING_SNAKE_CASE | `JWT_SECRET`, `CONNECTION_STRING` |

### Padrão CQRS com MediatR

**Estrutura de Feature:**

```
Features/
└── TodoLists/
    ├── Commands/
    │   └── CreateTodoList/
    │       ├── CreateTodoListCommand.cs      # Record IRequest<Guid>
    │       ├── CreateTodoListCommandHandler.cs
    │       └── CreateTodoListCommandValidator.cs
    └── Queries/
        └── GetTodoLists/
            ├── GetTodoListsQuery.cs          # Record IRequest<PaginatedList<Dto>>
            ├── GetTodoListsQueryHandler.cs
            └── TodoListDto.cs
```

**Command Example:**

```csharp
// Command (imutável, record)
public record CreateTodoListCommand(
    string Title,
    string? Description) : IRequest<Guid>;

// Handler
public class CreateTodoListCommandHandler(
    IApplicationDbContext context,
    ICurrentUserService currentUser)
    : IRequestHandler<CreateTodoListCommand, Guid>
{
    public async Task<Guid> Handle(CreateTodoListCommand request, CancellationToken ct)
    {
        var entity = new TodoList
        {
            Title = request.Title,
            Description = request.Description,
            UserId = currentUser.UserId!
        };

        context.TodoLists.Add(entity);
        await context.SaveChangesAsync(ct);

        return entity.Id;
    }
}

// Validator (FluentValidation)
public class CreateTodoListCommandValidator : AbstractValidator<CreateTodoListCommand>
{
    public CreateTodoListCommandValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Título é obrigatório")
            .MaximumLength(200).WithMessage("Título deve ter no máximo 200 caracteres");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Descrição deve ter no máximo 1000 caracteres");
    }
}
```

---

## Domain Layer - Arquitetura Obrigatória

> ⚠️ **CRÍTICO**: Todas as novas entidades de domínio DEVEM seguir esta arquitetura. Código que não seguir será rejeitado.

### Hierarquia de Classes Base

```
┌─────────────────────────────────────────────────────────────┐
│                        Domain Layer                          │
├─────────────────────────────────────────────────────────────┤
│  ISoftDeletable ←── BaseEntity ←── AggregateRoot            │
│  IHasDomainEvents ←─────────────────┘                       │
│  IDomainEvent ←── DomainEventBase                           │
└─────────────────────────────────────────────────────────────┘
```

| Classe/Interface | Arquivo | Responsabilidade |
|------------------|---------|------------------|
| `ISoftDeletable` | `Domain/Common/ISoftDeletable.cs` | Contrato de soft-delete |
| `IDomainEvent` | `Domain/Common/IDomainEvent.cs` | Contrato de eventos de domínio |
| `IHasDomainEvents` | `Domain/Common/IHasDomainEvents.cs` | Contrato para agregados com eventos |
| `DomainEventBase` | `Domain/Common/IDomainEvent.cs` | Base para eventos de domínio |
| `BaseEntity` | `Domain/Common/BaseEntity.cs` | Entidade base com audit + soft-delete |
| `AggregateRoot` | `Domain/Common/AggregateRoot.cs` | Agregado com suporte a Domain Events |
| `IntegrationEventOutbox` | `Domain/Entities/IntegrationEventOutbox.cs` | Entidade de outbox para eventos |
| `IIntegrationEvent` | `Application/Common/Events/IIntegrationEvent.cs` | Contrato de eventos de integração |
| `IntegrationEventBase` | `Application/Common/Events/IIntegrationEvent.cs` | Base para eventos de integração |

### AggregateRoot vs BaseEntity (Padrão DDD)

> **Conceito DDD**: No Domain-Driven Design, um **Aggregate** é um cluster de entidades e value objects tratados como uma unidade. O **AggregateRoot** é a entidade principal que controla o acesso ao aggregate.

```
┌─────────────────────────────────────────────────────────────┐
│                    AGGREGATE: TodoList                       │
│  ┌───────────────────────────────────────────────────────┐  │
│  │  TodoList (AggregateRoot)                             │  │
│  │  ════════════════════════                             │  │
│  │  • Ponto de entrada do aggregate                      │  │
│  │  • Controla consistência interna                      │  │
│  │  • Referenciado externamente por ID                   │  │
│  │                                                       │  │
│  │     ┌─────────────┐  ┌─────────────┐                 │  │
│  │     │  TodoItem   │  │  TodoItem   │  (Entities)     │  │
│  │     │  (Entity)   │  │  (Entity)   │                 │  │
│  │     └─────────────┘  └─────────────┘                 │  │
│  └───────────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────────┘
```

| Classe | Herda de | Quando usar |
|--------|----------|-------------|
| `TodoList` | `AggregateRoot` | Entidade raiz - existe independentemente, é referenciada externamente |
| `TodoItem` | `BaseEntity` | Entidade filha - pertence a um `TodoList`, não faz sentido existir sozinha |

**Por que `TodoItem` herda de `BaseEntity` e não de `AggregateRoot`?**

- `TodoItem` **pertence** a um `TodoList` (não existe sem ele)
- Em DDD puro, operações em `TodoItem` deveriam passar pelo `TodoList`
- `BaseEntity` já fornece: `Id`, `TenantId`, audit fields, soft-delete e **Domain Events**
- `AggregateRoot` atualmente é apenas um **marcador semântico** (não adiciona funcionalidade extra)

> **Nota**: A implementação atual permite acesso direto a `TodoItem` via API (`/api/v1/todoitems`), o que é um **desvio pragmático** do DDD puro para simplificar a API.

### ✅ OBRIGATÓRIO: Novas Entidades DEVEM Herdar de `AggregateRoot`

```csharp
// ✅ CORRETO - Herda de AggregateRoot
public class MinhaNovaEntidade : AggregateRoot
{
    public string Nome { get; private set; } = string.Empty;

    private MinhaNovaEntidade() { }

    public static MinhaNovaEntidade Create(string nome)
    {
        var entidade = new MinhaNovaEntidade { Nome = nome };
        entidade.AddDomainEvent(new MinhaEntidadeCriadaEvent(entidade));
        return entidade;
    }
}

// ❌ ERRADO - Herda direto de BaseEntity (perde Domain Events)
public class MinhaNovaEntidade : BaseEntity { }

// ❌ ERRADO - Não herda de nada (perde tudo)
public class MinhaNovaEntidade { }
```

### O que `AggregateRoot` fornece automaticamente

| Feature | Propriedade/Método | Descrição |
|---------|-------------------|-----------|
| **Identificação** | `Id` (Guid) | PK gerado automaticamente |
| **Multi-tenancy** | `TenantId` (Guid) | Preenchido pelo interceptor |
| **Auditoria Criação** | `CreatedAt`, `CreatedBy` | Preenchidos automaticamente |
| **Auditoria Modificação** | `UpdatedAt`, `UpdatedBy` | Preenchidos automaticamente |
| **Soft-Delete** | `IsDeleted`, `DeletedAt`, `DeletedBy` | Exclusão lógica automática |
| **Soft-Delete Methods** | `SoftDelete()`, `Restore()` | Métodos de exclusão/restauração |
| **Domain Events** | `DomainEvents`, `AddDomainEvent()` | Suporte a eventos de domínio |
| **Equality** | `Equals()`, `GetHashCode()` | Igualdade baseada em Id |

### Criando Domain Events

```csharp
// 1. Criar o evento (herda de DomainEventBase)
public record MinhaEntidadeCriadaEvent(MinhaEntidade Entidade) : DomainEventBase;

// 2. Na entidade, adicionar o evento
public class MinhaEntidade : AggregateRoot
{
    public static MinhaEntidade Create(string nome)
    {
        var entidade = new MinhaEntidade { Nome = nome };
        entidade.AddDomainEvent(new MinhaEntidadeCriadaEvent(entidade));
        return entidade;
    }

    public void Atualizar(string novoNome)
    {
        Nome = novoNome;
        AddDomainEvent(new MinhaEntidadeAtualizadaEvent(this));
    }
}

// 3. Criar handler para o evento (opcional)
public class MinhaEntidadeCriadaEventHandler : INotificationHandler<MinhaEntidadeCriadaEvent>
{
    public async Task Handle(MinhaEntidadeCriadaEvent notification, CancellationToken ct)
    {
        // Reagir ao evento (enviar email, atualizar cache, etc.)
    }
}
```

### Fluxo de Interceptors

```
context.SaveChangesAsync()
         │
         ▼ SavingChanges
┌─────────────────────────────────────┐
│ 1. SoftDeleteInterceptor            │
│    - State=Deleted + ISoftDeletable │
│    → State=Modified + SoftDelete()  │
└─────────────────────────────────────┘
         │
         ▼ SavingChanges
┌─────────────────────────────────────┐
│ 2. AuditableEntityInterceptor       │
│    - Added → CreatedAt/By, TenantId │
│    - Modified (não deleted) → Updated│
└─────────────────────────────────────┘
         │
         ▼ SavingChanges
┌─────────────────────────────────────┐
│ 3. IntegrationEventOutboxInterceptor│
│    - Captura DomainEvents           │
│    - Converte → IntegrationEvents   │
│    - INSERT integration_event_outbox│
│    (mesma transação!)               │
└─────────────────────────────────────┘
         │
         ▼ Database Commit (dados + outbox)
         │
         ▼ SavedChanges
┌─────────────────────────────────────┐
│ 3. IntegrationEventOutboxInterceptor│
│    - Publica DomainEvents via MediatR│
│    (handlers internos)              │
└─────────────────────────────────────┘
         │
         ▼ Background (OutboxProcessorService)
┌─────────────────────────────────────┐
│ 4. OutboxProcessorService           │
│    - Polling a cada 1s              │
│    - Lê outbox pendentes            │
│    - Publica no Kafka:              │
│      todo-server-events.{tenantId}  │
│    - Marca como processado          │
└─────────────────────────────────────┘
```

### Soft-Delete Automático

O soft-delete é **transparente** - código existente continua funcionando:

```csharp
// Handler de Delete - NÃO precisa mudar nada
public async Task Handle(DeleteMeuRecursoCommand request, CancellationToken ct)
{
    var entidade = await context.MeusRecursos
        .FirstOrDefaultAsync(x => x.Id == request.Id, ct)
        ?? throw new NotFoundException(nameof(MeuRecurso), request.Id);

    context.MeusRecursos.Remove(entidade);  // Automaticamente convertido para soft-delete
    await context.SaveChangesAsync(ct);
}
```

**O que acontece internamente:**
1. `Remove()` marca entidade como `EntityState.Deleted`
2. `SoftDeleteInterceptor` intercepta
3. Muda estado para `EntityState.Modified`
4. Chama `entidade.SoftDelete(currentUser.UserId)`
5. Entidade é atualizada com `IsDeleted=true`, `DeletedAt`, `DeletedBy`

### Global Query Filters

Registros deletados são **automaticamente excluídos** de todas as queries:

```csharp
// ApplicationDbContext.cs
builder.Entity<TodoList>()
    .HasQueryFilter(x => !x.IsDeleted &&
                         (_currentUser == null ||
                          _currentUser.TenantId == null ||
                          x.TenantId == _currentUser.TenantId));
```

**Para incluir deletados** (casos especiais como auditoria):

```csharp
var todosIncluindoDeletados = await context.TodoLists
    .IgnoreQueryFilters()
    .ToListAsync();
```

---

### Pipeline Behaviors (ordem de execução)

```csharp
services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(assembly);
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(UnhandledExceptionBehavior<,>)); // 1º
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));         // 2º
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));            // 3º
});
```

| Behavior | Responsabilidade |
|----------|------------------|
| `UnhandledExceptionBehavior` | Captura exceções não tratadas e loga |
| `ValidationBehavior` | Executa FluentValidation, lança `ValidationException` |
| `LoggingBehavior` | Loga request/response com CorrelationId |

---

## Fluxo de Requisição

```
HTTP Request
    │
    ▼
┌─────────────────────────────────────────┐
│        Middleware Pipeline              │
│  ┌─────────────────────────────────┐    │
│  │ CorrelationIdMiddleware         │    │ → Gera/propaga X-Correlation-Id
│  ├─────────────────────────────────┤    │
│  │ SecurityHeadersMiddleware       │    │ → Injeta headers de segurança
│  ├─────────────────────────────────┤    │
│  │ GlobalExceptionMiddleware       │    │ → Captura exceções → ProblemDetails
│  ├─────────────────────────────────┤    │
│  │ RateLimitingMiddleware          │    │ → Aplica rate limiting
│  ├─────────────────────────────────┤    │
│  │ AuthenticationMiddleware        │    │ → Valida JWT
│  ├─────────────────────────────────┤    │
│  │ AuthorizationMiddleware         │    │ → Verifica [Authorize]
│  └─────────────────────────────────┘    │
└─────────────────────────────────────────┘
    │
    ▼
┌─────────────┐
│ Controller  │ → Recebe request, cria Command/Query
└─────────────┘
    │
    ▼
┌─────────────┐
│  MediatR    │ → sender.Send(command)
└─────────────┘
    │
    ▼
┌─────────────────────────────────────────┐
│           Pipeline Behaviors            │
│  1. UnhandledExceptionBehavior          │
│  2. ValidationBehavior → FluentValidation
│  3. LoggingBehavior                     │
└─────────────────────────────────────────┘
    │
    ▼
┌─────────────┐
│   Handler   │ → Executa lógica de negócio
└─────────────┘
    │
    ▼
┌─────────────────────────────────────────┐
│  IApplicationDbContext (EF Core)        │
│  → DbSet<TodoList>, DbSet<TodoItem>     │
│  → SaveChangesAsync() aplica audit      │
└─────────────────────────────────────────┘
    │
    ▼
HTTP Response
```

---

## API Reference

### Versionamento

| Aspecto | Valor |
|---------|-------|
| Formato | `/api/v{version}/[controller]` |
| Versão Atual | `v1` |
| Estratégia | URL Segment (`Asp.Versioning`) |

### Endpoints

#### Auth (`/api/v1/auth`)

| Método | Endpoint | Descrição | Auth |
|--------|----------|-----------|------|
| POST | `/api/v1/auth/register` | Registrar usuário | Não |
| POST | `/api/v1/auth/login` | Login | Não |

**POST /api/v1/auth/register**

```json
// Request
{
  "email": "user@example.com",
  "password": "Test@123456",
  "fullName": "John Doe",
  "tenantName": "Minha Empresa"    // Opcional: nome do tenant (slug gerado automaticamente)
}

// Response 200 OK
{
  "token": "eyJhbG...",
  "email": "user@example.com",
  "fullName": "John Doe",
  "expiresAt": "2024-01-01T12:00:00Z",
  "roles": ["Administrator"],
  "permissions": ["TodoLists.View", "TodoLists.Create", ...],
  "tenant": {
    "id": "uuid",
    "name": "Minha Empresa",
    "slug": "minha-empresa"
  },
  "tokenType": "Bearer"
}
```

> **Nota**: Registro sempre cria novo tenant. Para adicionar usuários a tenant existente, use `POST /api/v1/users`.

#### TodoLists (`/api/v1/todolists`)

| Método | Endpoint | Descrição | Auth |
|--------|----------|-----------|------|
| GET | `/api/v1/todolists` | Listar listas (paginado) | Sim |
| GET | `/api/v1/todolists/{id}` | Obter lista por ID | Sim |
| POST | `/api/v1/todolists` | Criar lista | Sim |
| PUT | `/api/v1/todolists/{id}` | Atualizar lista | Sim |
| DELETE | `/api/v1/todolists/{id}` | Excluir lista | Sim |

#### TodoItems (`/api/v1/todoitems`)

| Método | Endpoint | Descrição | Auth |
|--------|----------|-----------|------|
| GET | `/api/v1/todoitems?todoListId={guid}` | Listar tarefas | Sim |
| GET | `/api/v1/todoitems/{id}` | Obter tarefa por ID | Sim |
| POST | `/api/v1/todoitems` | Criar tarefa | Sim |
| PUT | `/api/v1/todoitems/{id}` | Atualizar tarefa | Sim |
| PATCH | `/api/v1/todoitems/{id}/complete` | Marcar como concluída | Sim |
| DELETE | `/api/v1/todoitems/{id}` | Excluir tarefa | Sim |

#### Users (`/api/v1/users`)

| Método | Endpoint | Descrição | Permissão |
|--------|----------|-----------|-----------|
| GET | `/api/v1/users` | Listar usuários | `Users.View` |
| GET | `/api/v1/users/roles` | Listar roles disponíveis | `Users.View` |
| GET | `/api/v1/users/permissions` | Listar permissões disponíveis | `Users.View` |
| GET | `/api/v1/users/{id}` | Obter usuário por ID | `Users.View` |
| POST | `/api/v1/users` | Criar usuário | `Users.Create` |
| PUT | `/api/v1/users/{id}` | Atualizar usuário | `Users.Edit` |
| DELETE | `/api/v1/users/{id}` | Excluir usuário | `Users.Delete` |
| GET | `/api/v1/users/{id}/roles` | Listar roles do usuário | `Users.View` |
| POST | `/api/v1/users/{id}/roles` | Adicionar role | `Users.ManageRoles` |
| DELETE | `/api/v1/users/{id}/roles/{role}` | Remover role | `Users.ManageRoles` |
| GET | `/api/v1/users/{id}/permissions` | Listar permissões do usuário | `Users.View` |
| POST | `/api/v1/users/{id}/permissions` | Adicionar permissão | `Users.ManagePermissions` |
| DELETE | `/api/v1/users/{id}/permissions/{perm}` | Remover permissão | `Users.ManagePermissions` |

**GET /api/v1/users** - Retorna lista de `UserSummaryDto` com roles e permissões:
```json
[{"id": "...", "email": "...", "fullName": "...", "roles": ["User"], "permissions": ["TodoLists.View", ...]}]
```

**GET /api/v1/users/roles** - Retorna `["Administrator", "User"]`

**GET /api/v1/users/permissions** - Retorna lista de `PermissionDefinition`:
```json
[{"key": "TodoLists.View", "module": "TodoLists", "action": "View", "description": "Visualizar listas"}]
```

#### Client Events (`/api/v1/client-events`) - Schema Documentation

Endpoints públicos para documentação dos eventos aceitos pelo sistema de sincronização offline.

| Método | Endpoint | Descrição | Auth |
|--------|----------|-----------|------|
| GET | `/api/v1/client-events/schema` | Schema completo do envelope e payloads | Não |
| GET | `/api/v1/client-events/types` | Tipos de eventos aceitos com descrições | Não |
| GET | `/api/v1/client-events/example/{eventType}` | Exemplo completo de evento | Não |

**GET /api/v1/client-events/types** - Retorna tipos de eventos aceitos:
```json
{
  "eventTypes": [
    { "type": "TodoListCreated", "description": "Cria uma nova lista", "payloadType": "todoList" },
    { "type": "TodoItemCreated", "description": "Cria um novo item", "payloadType": "todoItem" }
  ],
  "priorities": ["Low", "Medium", "High", "Critical"],
  "topicPattern": "todo-client-events.{tenantId}"
}
```

**GET /api/v1/client-events/example/TodoItemCreated** - Retorna exemplo de evento:
```json
{
  "eventId": "550e8400-e29b-41d4-a716-446655440000",
  "entityId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "eventType": "TodoItemCreated",
  "userId": "user-123",
  "tenantId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "clientId": "9b1deb4d-3b7d-4bad-9bdd-2b0d7b3dcb6d",
  "localSequence": 1,
  "clientTimestamp": "2026-01-18T12:30:00Z",
  "payload": "{\"title\":\"Tarefa\",\"todoListId\":\"...\"}"
}
```

### Códigos de Erro (RFC 7807)

```json
{
  "type": "https://todoapp.com/errors/validation",
  "title": "Validation Error",
  "status": 400,
  "detail": "One or more validation errors occurred.",
  "instance": "/api/v1/todolists",
  "traceId": "00-abc123...",
  "errorCode": "VAL-001",
  "errors": {
    "title": ["Título é obrigatório"]
  }
}
```

| Código | Categoria | Descrição | HTTP Status |
|--------|-----------|-----------|-------------|
| `VAL-001` | Validation | Erro de validação de campo | 400 |
| `VAL-002` | Validation | Formato de dados inválido | 400 |
| `AUTH-001` | Authentication | Token inválido ou expirado | 401 |
| `AUTH-002` | Authentication | Credenciais inválidas | 401 |
| `AUTH-003` | Authorization | Acesso não autorizado ao recurso | 403 |
| `RES-001` | Resource | Recurso não encontrado | 404 |
| `RES-002` | Resource | Conflito de recurso | 409 |
| `BUS-001` | Business | Regra de negócio violada | 400 |
| `SYS-001` | System | Erro interno do servidor | 500 |

### Mapeamento de Exceções

| Exceção | HTTP Status | Código |
|---------|-------------|--------|
| `ValidationException` | 400 Bad Request | VAL-001 |
| `NotFoundException` | 404 Not Found | RES-001 |
| `DomainException` | 400 Bad Request | BUS-001 |
| `UnauthorizedAccessException` | 403 Forbidden | AUTH-003 |
| `Exception` (genérica) | 500 Internal Server Error | SYS-001 |

---

## Autorização (Roles e Permissões)

### Arquitetura de Autorização

O sistema implementa autorização baseada em **Roles** e **Permissões** granulares via claims JWT.

```
┌─────────────────────────────────────────────────────────────┐
│                    Sistema de Autorização                    │
├─────────────────────────────────────────────────────────────┤
│  src/TodoApp.Application/Common/Authorization/              │
│  ├── Permissions.cs          # Definição de permissões      │
│  ├── PermissionDefinition.cs # Record com Key/Module/Action │
│  └── Roles.cs                # Definição de roles           │
├─────────────────────────────────────────────────────────────┤
│  src/TodoApp.Infrastructure/Identity/                        │
│  ├── Authorization/                                          │
│  │   ├── PermissionAuthorizationHandler.cs                  │
│  │   └── PermissionAuthorizationPolicyProvider.cs           │
│  ├── UserManagementService.cs  # CRUD de usuários           │
│  └── IdentityService.cs        # Autenticação               │
├─────────────────────────────────────────────────────────────┤
│  src/TodoApp.WebApi/Controllers/                             │
│  └── UsersController.cs        # Gestão de usuários         │
└─────────────────────────────────────────────────────────────┘
```

### Registro Sempre Cria Novo Tenant

> ⚠️ **IMPORTANTE**: O endpoint `/api/v1/auth/register` **sempre** cria um novo tenant. O usuário registrado se torna Administrator desse tenant.

**Fluxo de Registro:**
- `tenantName` fornecido → cria tenant com esse nome (slug gerado automaticamente)
- Nenhum fornecido → cria tenant automático (ex: "João Silva's Workspace")
- Usuário registrado **sempre** recebe role `Administrator`

**Para adicionar usuários a um tenant existente:**
- Um Administrator deve usar `POST /api/v1/users`
- Usuários criados via essa API recebem role `User` por padrão

### Roles

| Role | Comportamento |
|------|---------------|
| `Administrator` | Bypass completo - não verifica permissões |
| `User` | Verifica permissões no JWT |

### Permissões (15 total)

```csharp
// src/TodoApp.Application/Common/Authorization/Permissions.cs
public static class Permissions
{
    public static class TodoLists
    {
        public const string View = "TodoLists.View";
        public const string Create = "TodoLists.Create";
        public const string Edit = "TodoLists.Edit";
        public const string Delete = "TodoLists.Delete";
    }

    public static class TodoItems
    {
        public const string View = "TodoItems.View";
        public const string Create = "TodoItems.Create";
        public const string Edit = "TodoItems.Edit";
        public const string Delete = "TodoItems.Delete";
        public const string Complete = "TodoItems.Complete";
    }

    public static class Users
    {
        public const string View = "Users.View";
        public const string Create = "Users.Create";
        public const string Edit = "Users.Edit";
        public const string Delete = "Users.Delete";
        public const string ManageRoles = "Users.ManageRoles";
        public const string ManagePermissions = "Users.ManagePermissions";
    }

    // Lista de todas as permissões para exposição via API
    public static IReadOnlyList<PermissionDefinition> AllDefinitions => [...];
}
```

### PermissionDefinition

Record para exposição de permissões via API (`GET /api/v1/users/permissions`):

```csharp
// src/TodoApp.Application/Common/Authorization/PermissionDefinition.cs
public record PermissionDefinition(
    string Key,        // "TodoLists.View"
    string Module,     // "TodoLists"
    string Action,     // "View"
    string Description // "Visualizar listas de tarefas"
);
```

### Permissões Padrão por Role

```csharp
// src/TodoApp.Application/Common/Authorization/Roles.cs
public static IReadOnlyList<string> GetDefaultPermissions(string role)
{
    return role switch
    {
        Administrator => [], // Bypass - não precisa de permissões
        User => [
            // TodoLists
            Permissions.TodoLists.View,
            Permissions.TodoLists.Create,
            Permissions.TodoLists.Edit,
            Permissions.TodoLists.Delete,
            // TodoItems
            Permissions.TodoItems.View,
            Permissions.TodoItems.Create,
            Permissions.TodoItems.Edit,
            Permissions.TodoItems.Delete,
            Permissions.TodoItems.Complete,
            // Users (apenas visualização)
            Permissions.Users.View
        ],
        _ => []
    };
}
```

### Uso em Controllers

```csharp
// Proteger endpoint com permissão específica
[HttpGet]
[Authorize(Policy = Permissions.Users.View)]
public async Task<ActionResult<IReadOnlyList<UserSummaryDto>>> GetAll()
{
    // ...
}

// Múltiplas permissões (qualquer uma)
[HttpPost("{id}/roles")]
[Authorize(Policy = Permissions.Users.ManageRoles)]
public async Task<IActionResult> AddRole(string id, AddRoleRequest request)
{
    // ...
}
```

### Estrutura do JWT com Permissões e Tenant

```json
{
  "payload": {
    "sub": "user-guid",
    "email": "user@example.com",
    "name": "User Name",
    "tenant_id": "tenant-guid",
    "role": ["User"],
    "permission": [
      "TodoLists.View",
      "TodoLists.Create",
      "Users.View"
    ],
    "exp": 1234567890
  }
}
```

> **Nota**: O claim `tenant_id` é extraído pelo `CurrentUserService` e usado pelos Global Query Filters para isolamento de dados.

### Fluxo de Verificação

```
Request com JWT
    │
    ▼
┌─────────────────────────────┐
│ [Authorize] no Controller   │
└──────┬──────────────────────┘
       │
       ▼
┌─────────────────────────────────────────┐
│ PermissionAuthorizationHandler          │
│                                         │
│ 1. Extrai roles do JWT                  │
│ 2. Se role == "Administrator" → ALLOW   │
│ 3. Extrai permissions do JWT            │
│ 4. Se permission existe → ALLOW         │
│ 5. Senão → 403 Forbidden                │
└─────────────────────────────────────────┘
```

### Endpoints de Gestão de Usuários

| Método | Endpoint | Permissão |
|--------|----------|-----------|
| GET | `/api/v1/users` | `Users.View` |
| GET | `/api/v1/users/{id}` | `Users.View` |
| POST | `/api/v1/users` | `Users.Create` |
| PUT | `/api/v1/users/{id}` | `Users.Edit` |
| DELETE | `/api/v1/users/{id}` | `Users.Delete` |
| GET | `/api/v1/users/{id}/roles` | `Users.View` |
| POST | `/api/v1/users/{id}/roles` | `Users.ManageRoles` |
| DELETE | `/api/v1/users/{id}/roles/{role}` | `Users.ManageRoles` |
| GET | `/api/v1/users/{id}/permissions` | `Users.View` |
| POST | `/api/v1/users/{id}/permissions` | `Users.ManagePermissions` |
| DELETE | `/api/v1/users/{id}/permissions/{perm}` | `Users.ManagePermissions` |

### Validações de Segurança (Scoped por Tenant)

| Validação | Comportamento |
|-----------|---------------|
| Auto-exclusão | Usuário não pode excluir a si mesmo |
| Último admin do tenant | Não pode excluir último usuário com role Administrator **no tenant** |
| Última role admin do tenant | Não pode remover role Administrator do último admin **do tenant** |
| Isolamento de dados | Usuário só vê/gerencia usuários do seu próprio tenant |
| Role válida | Só aceita roles definidas em `Roles.All` |
| Permissão válida | Só aceita permissões definidas em `Permissions.All` |

> **Nota**: A verificação de "último admin" é por tenant, não global. Cada tenant deve ter pelo menos um Administrator.

### Arquivos Importantes

| Arquivo | Responsabilidade |
|---------|------------------|
| `Application/Common/Authorization/Permissions.cs` | Definição de todas as permissões |
| `Application/Common/Authorization/Roles.cs` | Definição de roles e permissões padrão |
| `Application/Common/Interfaces/IUserManagementService.cs` | Interface de gestão de usuários |
| `Infrastructure/Identity/UserManagementService.cs` | Implementação de gestão de usuários |
| `Infrastructure/Identity/Authorization/PermissionAuthorizationHandler.cs` | Handler de autorização |
| `WebApi/Controllers/UsersController.cs` | Endpoints de gestão de usuários |

---

## Client Events (Offline Sync)

O sistema suporta sincronização offline através do consumo de eventos de clientes via Kafka.

### Arquitetura

```
Client (offline) → Kafka (todo-client-events.{tenantId}) → Backend → PostgreSQL
                                                              ↓
                                                         Kafka (todo-server-events.{tenantId}) → Client
```

### Tópicos Kafka

| Tópico | Direção | Descrição |
|--------|---------|-----------|
| `todo-client-events.{tenantId}` | Client → Server | Eventos gerados por clientes offline |
| `todo-server-events.{tenantId}` | Server → Client | Eventos gerados pelo servidor (outbox) |

### Estrutura do Evento (ClientTodoEvent)

```csharp
public record ClientTodoEvent
{
    public required Guid EventId { get; init; }           // Idempotência
    public required Guid EntityId { get; init; }          // ID da entidade (gerado pelo cliente)
    public required string EventType { get; init; }       // Tipo do evento
    public required string UserId { get; init; }          // Usuário que executou
    public required Guid TenantId { get; init; }          // Tenant
    public required Guid ClientId { get; init; }          // Dispositivo cliente
    public required long LocalSequence { get; init; }     // Sequência local
    public required DateTimeOffset ClientTimestamp { get; init; } // Timestamp (conflitos)
    public required string Payload { get; init; }         // JSON do payload
}
```

### Tipos de Eventos Aceitos

| Evento | Payload | Descrição |
|--------|---------|-----------|
| `TodoListCreated` | `TodoListPayload` | Cria nova lista |
| `TodoListUpdated` | `TodoListPayload` | Atualiza lista |
| `TodoListDeleted` | - | Soft-delete lista |
| `TodoItemCreated` | `TodoItemPayload` | Cria novo item |
| `TodoItemUpdated` | `TodoItemPayload` | Atualiza item |
| `TodoItemCompleted` | `TodoItemPayload` | Completa/descompleta item |
| `TodoItemDeleted` | - | Soft-delete item |

### Payloads

```csharp
// TodoListPayload
public record TodoListPayload
{
    public required string Title { get; init; }
    public string? Description { get; init; }
}

// TodoItemPayload
public record TodoItemPayload
{
    public required string Title { get; init; }
    public string? Description { get; init; }
    public DateTime? DueDate { get; init; }
    public TodoPriority Priority { get; init; }
    public required Guid TodoListId { get; init; }
    public bool IsCompleted { get; init; }
}
```

### Garantias do Sistema

| Garantia | Implementação |
|----------|---------------|
| **Idempotência** | Tabela `ProcessedClientEvents` rastreia `EventId` já processados |
| **Conflict Resolution** | Last-Write-Wins baseado em `clientTimestamp` vs `UpdatedAt` |
| **Tenant Isolation** | Validação de `TenantId` em todas as operações |
| **At-Least-Once** | Offset commitado apenas após processamento bem-sucedido |

### Fluxo de Processamento

```
1. KafkaConsumerService recebe mensagem do tópico todo-client-events.*
2. ClientEventProcessor.ProcessAsync() é chamado
3. Verifica idempotência (EventId já processado?) → Skip se sim
4. Executa handler específico por EventType
5. Aplica Last-Write-Wins se entidade já existe
6. Valida TenantId antes de qualquer operação
7. Salva ProcessedClientEvent para idempotência
8. SaveChangesAsync() → Domain Events → Outbox → Kafka
9. Commit offset no Kafka
```

### Arquivos Importantes

| Arquivo | Responsabilidade |
|---------|------------------|
| `Infrastructure/Messaging/KafkaConsumerService.cs` | Background service que consome Kafka |
| `Infrastructure/Messaging/ClientEventProcessor.cs` | Processa eventos e aplica mudanças |
| `Infrastructure/Messaging/ClientEventContext.cs` | Context para rastrear origem do evento |
| `Domain/Entities/ProcessedClientEvent.cs` | Entidade para idempotência |
| `Application/Common/Events/ClientTodoEvent.cs` | Contrato do evento de cliente |
| `Application/Features/ClientEvents/Payloads/` | Payloads de TodoList e TodoItem |
| `Application/Features/ClientEvents/Queries/` | Queries para endpoints de schema |
| `WebApi/Controllers/ClientEventsController.cs` | Endpoints de documentação |

### Endpoints de Documentação (Schema)

Para facilitar a implementação do frontend:

| Endpoint | Descrição |
|----------|-----------|
| `GET /api/v1/client-events/schema` | Schema completo do envelope e payloads |
| `GET /api/v1/client-events/types` | Tipos de eventos aceitos com descrições |
| `GET /api/v1/client-events/example/{eventType}` | Exemplo de evento por tipo |

---

## Segurança

### JWT Bearer Authentication

```json
// appsettings.json
{
  "JwtSettings": {
    "Secret": "chave-secreta-minimo-32-caracteres",
    "Issuer": "TodoApp",
    "Audience": "TodoApp",
    "ExpirationMinutes": 60
  }
}
```

**Header de Autorização:**
```
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

### Rate Limiting

| Política | Limite | Janela | Aplicação |
|----------|--------|--------|-----------|
| `authenticated` | 200 req | 60s | Usuários autenticados |
| `anonymous` | 30 req | 60s | Requisições públicas |

### Security Headers

| Header | Valor |
|--------|-------|
| `X-Content-Type-Options` | `nosniff` |
| `X-Frame-Options` | `DENY` |
| `X-XSS-Protection` | `1; mode=block` |
| `Referrer-Policy` | `strict-origin-when-cross-origin` |
| `Content-Security-Policy` | `default-src 'self'` |

### CORS

Configurado via `appsettings.json`:

```json
{
  "CorsSettings": {
    "AllowedOrigins": ["https://app.example.com"],
    "AllowedMethods": ["GET", "POST", "PUT", "DELETE", "PATCH"],
    "AllowedHeaders": ["Content-Type", "Authorization", "X-Correlation-Id"],
    "AllowCredentials": true
  }
}
```

---

## Banco de Dados

### Schema

```
┌─────────────────────────────────┐
│            tenants              │
├─────────────────────────────────┤
│ id (PK, uuid)                   │
│ name (varchar 200)              │
│ slug (varchar 200, unique)      │
│ is_active (boolean)             │
│ created_at (timestamp)          │
└─────────────────────────────────┘
              │ 1:N
              ▼
┌─────────────────────────────────┐
│          AspNetUsers            │
├─────────────────────────────────┤
│ Id (PK, nvarchar)               │
│ UserName, Email, FullName       │
│ PasswordHash, ...               │
│ tenant_id (FK → tenants)        │
└─────────────────────────────────┘
              │ 1:N
              ▼
┌─────────────────────────────────┐
│          todo_lists             │
├─────────────────────────────────┤
│ id (PK, uuid)                   │
│ title (varchar 200)             │
│ description (text, nullable)    │
│ user_id (FK → AspNetUsers)      │
│ tenant_id (FK → tenants)        │
│ created_at, created_by          │
│ updated_at, updated_by          │
│ is_deleted, deleted_at,         │  ← Soft-delete
│ deleted_by                      │
└─────────────────────────────────┘
              │ 1:N
              ▼
┌─────────────────────────────────┐
│          todo_items             │
├─────────────────────────────────┤
│ id (PK, uuid)                   │
│ title (varchar 200)             │
│ description (text, nullable)    │
│ is_completed (boolean)          │
│ completed_at (timestamp, null)  │
│ due_date (timestamp, nullable)  │
│ priority (int: 0-3)             │
│ todo_list_id (FK → todo_lists)  │
│ tenant_id (FK → tenants)        │
│ created_at, created_by          │
│ updated_at, updated_by          │
│ is_deleted, deleted_at,         │  ← Soft-delete
│ deleted_by                      │
└─────────────────────────────────┘
```

> **Nota**: O `tenant_id` e campos de soft-delete estão em `BaseEntity` e são preenchidos automaticamente. Global Query Filters garantem isolamento e exclusão de registros deletados.

### Convenções

- **Nomenclatura**: `snake_case` para tabelas e colunas
- **PKs**: UUID/GUID gerados pelo banco
- **Audit Fields**: `created_at`, `created_by`, `updated_at`, `updated_by` (automático via `SaveChangesAsync`)
- **Soft Delete**: Implementado via `ISoftDeletable` (campos `is_deleted`, `deleted_at`, `deleted_by`)

### Migrations

```bash
# Criar nova migration
dotnet ef migrations add NomeDaMigration -p src/TodoApp.Infrastructure -s src/TodoApp.WebApi

# Aplicar migrations
dotnet ef database update -p src/TodoApp.Infrastructure -s src/TodoApp.WebApi

# Reverter migration
dotnet ef database update MigrationAnterior -p src/TodoApp.Infrastructure -s src/TodoApp.WebApi

# Gerar script SQL
dotnet ef migrations script -p src/TodoApp.Infrastructure -s src/TodoApp.WebApi -o migration.sql
```

---

## Testes

### Estrutura de Projetos

| Projeto | Tipo | Descrição |
|---------|------|-----------|
| `TodoApp.Domain.Tests` | Unit | Testes de entidades e regras de domínio |
| `TodoApp.Application.Tests` | Unit | Testes de handlers e validators |
| `TodoApp.Infrastructure.Tests` | Unit | Testes de serviços |
| `TodoApp.IntegrationTests` | Integration | Testes E2E com PostgreSQL real (Testcontainers) |

### Padrão de Nomenclatura

```
[Método]_[Cenário]_[ResultadoEsperado]
```

Exemplos:
- `Create_WithValidData_ShouldReturn201`
- `GetById_WithNonExistentId_ShouldReturn404`
- `Complete_AlreadyCompleted_ShouldThrowDomainException`

### Comandos

```bash
# Todos os testes
dotnet test

# Projeto específico
dotnet test tests/TodoApp.IntegrationTests

# Com filtro
dotnet test --filter "FullyQualifiedName~AuthController"

# Com cobertura
dotnet test --collect:"XPlat Code Coverage"

# Verboso
dotnet test --verbosity normal
```

---

## Comandos Úteis

### Build e Execução

```bash
# Restaurar dependências
dotnet restore

# Build
dotnet build

# Executar API
dotnet run --project src/TodoApp.WebApi

# Watch mode (hot reload)
dotnet watch run --project src/TodoApp.WebApi
```

### Docker

```bash
# Subir todos os serviços
docker-compose up -d

# Verificar logs
docker-compose logs -f api

# Parar serviços
docker-compose down

# Parar e limpar volumes
docker-compose down -v

# Build da imagem
docker build -t todoapp-api -f src/TodoApp.WebApi/Dockerfile .
```

### EF Core

```bash
# Criar migration
dotnet ef migrations add NomeDaMigration -p src/TodoApp.Infrastructure -s src/TodoApp.WebApi

# Aplicar migrations
dotnet ef database update -p src/TodoApp.Infrastructure -s src/TodoApp.WebApi

# Listar migrations
dotnet ef migrations list -p src/TodoApp.Infrastructure -s src/TodoApp.WebApi
```

---

## Regras para Modificações

### Ao Criar Nova Feature

1. **Criar estrutura de pastas**:
   ```
   Features/
   └── NovaFeature/
       ├── Commands/
       │   └── CreateNovaFeature/
       │       ├── CreateNovaFeatureCommand.cs
       │       ├── CreateNovaFeatureCommandHandler.cs
       │       └── CreateNovaFeatureCommandValidator.cs
       └── Queries/
           └── GetNovaFeature/
               ├── GetNovaFeatureQuery.cs
               ├── GetNovaFeatureQueryHandler.cs
               └── NovaFeatureDto.cs
   ```

2. **Command deve ser `record` implementando `IRequest<T>`**

3. **Handler deve usar `IApplicationDbContext` para acesso a dados**

4. **Validator deve usar FluentValidation com mensagens em português**

5. **Controller deve**:
   - Usar `[ApiVersion("1.0")]`
   - Usar `[Route("api/v{version:apiVersion}/[controller]")]`
   - Usar `[Authorize]` para endpoints protegidos
   - Usar `[EnableRateLimiting]` apropriado
   - Documentar com XML comments para Swagger

### Ao Modificar API

1. **Manter versionamento**: Não alterar comportamento de endpoints existentes v1
2. **Atualizar Swagger**: Adicionar `[ProducesResponseType]` para todos os status codes
3. **Adicionar testes de integração**: Em `tests/TodoApp.IntegrationTests/Controllers/`

### Ao Modificar Banco de Dados

1. **Criar migration**:
   ```bash
   dotnet ef migrations add DescricaoDaMudanca -p src/TodoApp.Infrastructure -s src/TodoApp.WebApi
   ```

2. **Atualizar Configuration** em `Infrastructure/Data/Configurations/`

3. **Manter audit fields**: `created_at`, `created_by`, `updated_at`, `updated_by`

4. **Usar snake_case** para tabelas e colunas

---

## Padrões de Qualidade Obrigatórios

> ⚠️ **IMPORTANTE**: Esta seção define regras **OBRIGATÓRIAS** de qualidade. Código que não seguir estes padrões **NÃO DEVE** ser aceito.

### 0. Domain Events Obrigatórios para Modificações de Entidades

> ⚠️ **CRÍTICO**: Toda operação que **cria, atualiza ou exclui** uma entidade DEVE gerar um Domain Event correspondente.

**Por que é obrigatório:**
- Eventos são publicados no Kafka para consumidores externos (tópico `todo-server-events.{tenantId}`)
- Garantem rastreabilidade e auditoria de todas as mudanças
- Permitem integração assíncrona com outros sistemas

**Regras para novas entidades:**

1. **Entidade DEVE herdar de `AggregateRoot`** (ou `BaseEntity` que já implementa `IHasDomainEvents`)

2. **Criar Domain Events** em `src/TodoApp.Domain/Events/`:
   ```csharp
   public record MinhaEntidadeCriadaEvent(MinhaEntidade Entidade) : DomainEventBase;
   public record MinhaEntidadeAtualizadaEvent(MinhaEntidade Entidade) : DomainEventBase;
   public record MinhaEntidadeExcluidaEvent(Guid Id, Guid TenantId) : DomainEventBase;
   ```

3. **Criar Integration Events** em `src/TodoApp.Application/Common/Events/`:
   ```csharp
   public record MinhaEntidadeCriadaIntegrationEvent : IntegrationEventBase
   {
       public required Guid MinhaEntidadeId { get; init; }
       // ... outros campos relevantes
   }
   ```

4. **Disparar eventos nos métodos da entidade**:
   ```csharp
   public class MinhaEntidade : AggregateRoot
   {
       public static MinhaEntidade Create(...)
       {
           var entidade = new MinhaEntidade { ... };
           entidade.AddDomainEvent(new MinhaEntidadeCriadaEvent(entidade));  // ✅ OBRIGATÓRIO
           return entidade;
       }

       public void Update(...)
       {
           // ... lógica de atualização
           AddDomainEvent(new MinhaEntidadeAtualizadaEvent(this));  // ✅ OBRIGATÓRIO
       }

       public override void SoftDelete(string? deletedBy = null)
       {
           if (IsDeleted) return;
           base.SoftDelete(deletedBy);
           AddDomainEvent(new MinhaEntidadeExcluidaEvent(Id, TenantId));  // ✅ OBRIGATÓRIO
       }
   }
   ```

5. **Adicionar conversão no `IntegrationEventOutboxInterceptor`**:
   ```csharp
   // Em ConvertToIntegrationEvent()
   MinhaEntidadeCriadaEvent e => new MinhaEntidadeCriadaIntegrationEvent
   {
       TenantId = e.Entidade.TenantId,
       MinhaEntidadeId = e.Entidade.Id,
       // ... mapear campos
   },
   ```

6. **Adicionar testes de integração para eventos**:
   ```csharp
   [Fact]
   public async Task CreateMinhaEntidade_ShouldSaveCreatedEventToOutbox()
   {
       // ... criar entidade via API

       // Verificar evento no outbox
       var outboxEvent = await db.IntegrationEventOutbox
           .FirstOrDefaultAsync(e => e.EventType == nameof(MinhaEntidadeCriadaIntegrationEvent));
       outboxEvent.Should().NotBeNull();
   }
   ```

**Checklist de Domain Events:**
- [ ] Domain Event criado para Create
- [ ] Domain Event criado para Update
- [ ] Domain Event criado para Delete (via `SoftDelete` override)
- [ ] Integration Event criado para cada Domain Event
- [ ] Conversão adicionada no `IntegrationEventOutboxInterceptor`
- [ ] Testes de integração verificam eventos no outbox

**Arquivos a modificar:**

| Arquivo | Ação |
|---------|------|
| `Domain/Events/MinhaEntidade*Event.cs` | Criar Domain Events |
| `Application/Common/Events/MinhaEntidade*IntegrationEvent.cs` | Criar Integration Events |
| `Domain/Entities/MinhaEntidade.cs` | Disparar eventos nos métodos |
| `Infrastructure/Data/Interceptors/IntegrationEventOutboxInterceptor.cs` | Adicionar conversão |
| `IntegrationTests/Events/IntegrationEventsTests.cs` | Adicionar testes |

---

### 1. Autorização Obrigatória em CRUDs

> ⚠️ **CRÍTICO**: Todo novo CRUD implementado DEVE ter autorização baseada em permissões.

**Passos obrigatórios para criar novo módulo/CRUD:**

1. **Definir Permissões** em `src/TodoApp.Application/Common/Authorization/Permissions.cs`:
   ```csharp
   public static class NovoModulo
   {
       public const string View = "NovoModulo.View";
       public const string Create = "NovoModulo.Create";
       public const string Edit = "NovoModulo.Edit";
       public const string Delete = "NovoModulo.Delete";
   }
   ```

2. **Adicionar em `Permissions.All`** (lista de strings)

3. **Adicionar em `Permissions.AllDefinitions`** (lista de PermissionDefinition com descrições)

4. **Atualizar `Roles.GetDefaultPermissions()`** em `Roles.cs` para role `User`

5. **Proteger cada endpoint** no Controller:
   ```csharp
   [HttpGet]
   [Authorize(Policy = Permissions.NovoModulo.View)]
   public async Task<ActionResult<IReadOnlyList<Dto>>> GetAll() { ... }

   [HttpPost]
   [Authorize(Policy = Permissions.NovoModulo.Create)]
   public async Task<ActionResult<Response>> Create() { ... }
   ```

6. **Adicionar testes de autorização**:
   - Teste 401 (sem token)
   - Teste 403 (token válido, sem permissão)
   - Teste 200/201 (com permissão correta)

**Arquivos a modificar ao criar novo módulo:**

| Arquivo | Ação |
|---------|------|
| `Application/Common/Authorization/Permissions.cs` | Adicionar classe com permissões + atualizar `All` e `AllDefinitions` |
| `Application/Common/Authorization/Roles.cs` | Atualizar `GetDefaultPermissions()` |
| `WebApi/Controllers/NovoController.cs` | Usar `[Authorize(Policy = Permissions.X.Y)]` |
| `IntegrationTests/Controllers/NovoControllerTests.cs` | Adicionar testes de 401/403 |

### 1. Respostas de Endpoints

#### ❌ PROIBIDO: Retornar tipos primitivos em POST/PUT

```csharp
// ❌ ERRADO - Retorna GUID raw como string
[HttpPost]
public async Task<ActionResult<Guid>> Create(CreateCommand cmd, CancellationToken ct)
{
    var id = await sender.Send(cmd, ct);
    return CreatedAtAction(nameof(GetById), new { id }, id); // Retorna: "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

#### ✅ CORRETO: Retornar DTO estruturado

```csharp
// ✅ CORRETO - Retorna objeto JSON completo
[HttpPost]
[ProducesResponseType(typeof(CreateTodoListResponse), StatusCodes.Status201Created)]
public async Task<ActionResult<CreateTodoListResponse>> Create(CreateCommand cmd, CancellationToken ct)
{
    var response = await sender.Send(cmd, ct);
    return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
}
// Retorna: {"id":"...", "title":"...", "createdAt":"..."}
```

**Regra**: Todo endpoint `POST` que cria recurso DEVE retornar um DTO com pelo menos:
- `Id` - Identificador do recurso criado
- Campos principais do recurso
- `CreatedAt` - Timestamp de criação

### 2. Status Codes HTTP Corretos

| Cenário | Status Code | Exceção |
|---------|-------------|---------|
| Recurso não encontrado por ID na URL (GET/PUT/DELETE) | `404 Not Found` | `NotFoundException` |
| Referência inválida no body do request (POST) | `422 Unprocessable Entity` | `InvalidReferenceException` |
| Validação de campos falhou | `400 Bad Request` | `ValidationException` |
| Usuário sem permissão para o recurso | `403 Forbidden` | `ForbiddenException` |
| Conflito (duplicidade, etc) | `409 Conflict` | `ConflictException` |

#### ❌ ERRADO: 404 para referência inválida em POST

```csharp
// ❌ ERRADO - POST com TodoListId inválido retorna 404
// Isso confunde: 404 é para "URL não existe", não "dado no body é inválido"
throw new NotFoundException(nameof(TodoList), request.TodoListId);
```

#### ✅ CORRETO: 422 para referência inválida em POST

```csharp
// ✅ CORRETO - POST com referência inválida retorna 422
throw new InvalidReferenceException(nameof(TodoList), request.TodoListId);
```

### 3. Documentação OpenAPI Obrigatória

Todo endpoint DEVE ter:

```csharp
/// <summary>
/// Descrição clara do que o endpoint faz
/// </summary>
/// <param name="command">Descrição do parâmetro</param>
/// <param name="ct">Token de cancelamento</param>
/// <returns>Descrição do retorno</returns>
/// <response code="201">Recurso criado com sucesso</response>
/// <response code="400">Dados de entrada inválidos</response>
/// <response code="401">Usuário não autenticado</response>
/// <response code="422">Referência a entidade inexistente</response>
[HttpPost]
[ProducesResponseType(typeof(CreateTodoItemResponse), StatusCodes.Status201Created)]
[ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
public async Task<ActionResult<CreateTodoItemResponse>> Create(...)
```

**Checklist OpenAPI:**
- [ ] XML comment com `<summary>`
- [ ] `<param>` para cada parâmetro
- [ ] `<returns>` descrevendo o retorno
- [ ] `<response code="XXX">` para cada status possível
- [ ] `[ProducesResponseType]` para cada status code
- [ ] Tipo correto no `ProducesResponseType` (não usar `typeof(Guid)`)

### 4. Testes Obrigatórios

#### Cobertura Mínima Exigida

| Componente | Teste Unitário | Teste Integração |
|------------|----------------|------------------|
| Command Handler | ✅ Obrigatório | - |
| Query Handler | ✅ Obrigatório | - |
| Validator | ✅ Obrigatório | - |
| Entidade de Domínio | ✅ Obrigatório | - |
| Endpoint POST | - | ✅ Obrigatório |
| Endpoint GET | - | ✅ Obrigatório |
| Endpoint PUT | - | ✅ Obrigatório |
| Endpoint DELETE | - | ✅ Obrigatório |
| Endpoint PATCH | - | ✅ Obrigatório |

#### Cenários de Teste Obrigatórios

**Para cada endpoint POST:**
```
- Create_WithValidData_ShouldReturn201
- Create_WithInvalidData_ShouldReturn400
- Create_WithInvalidReference_ShouldReturn422  (se aplicável)
- Create_WithoutAuth_ShouldReturn401
```

**Para cada endpoint GET por ID:**
```
- GetById_WithValidId_ShouldReturn200
- GetById_WithInvalidId_ShouldReturn404
- GetById_FromOtherUser_ShouldReturn404  (isolamento de dados)
```

**Para cada endpoint PUT:**
```
- Update_WithValidData_ShouldReturn204
- Update_WithInvalidId_ShouldReturn404
- Update_WithMismatchedId_ShouldReturn400
- Update_WithInvalidData_ShouldReturn400
```

**Para cada endpoint DELETE:**
```
- Delete_WithValidId_ShouldReturn204
- Delete_WithInvalidId_ShouldReturn404
- Delete_FromOtherUser_ShouldReturn404
```

### 5. Bibliotecas e Padrões Obrigatórios

| Funcionalidade | Biblioteca | Obrigatório |
|----------------|------------|-------------|
| Validação de Commands/Queries | FluentValidation | ✅ Sim |
| Mapeamento de DTOs | AutoMapper | ✅ Sim |
| Mediator Pattern | MediatR | ✅ Sim |
| Assertions em Testes | FluentAssertions | ✅ Sim |
| Mocking | NSubstitute | ✅ Sim |
| Testes de Integração | Testcontainers | ✅ Sim |
| Dados Fake | Bogus | ✅ Sim |

### 6. Estrutura de Response DTOs

#### Para operações de criação (POST):

```csharp
// Arquivo: CreateTodoListResponse.cs
public record CreateTodoListResponse(
    Guid Id,
    string Title,
    string? Description,
    DateTimeOffset CreatedAt);
```

#### Para operações de leitura (GET):

```csharp
// DTO de lista (sem detalhes)
public record TodoListDto(
    Guid Id,
    string Title,
    string? Description,
    int ItemCount,
    int CompletedItemCount,
    DateTimeOffset CreatedAt);

// DTO de detalhe (com relacionamentos)
public record TodoListDetailDto(
    Guid Id,
    string Title,
    string? Description,
    IReadOnlyList<TodoItemDto> Items,
    DateTimeOffset CreatedAt);
```

### 7. Exceções Padronizadas

| Exceção | Uso | Status Code |
|---------|-----|-------------|
| `NotFoundException` | Recurso não encontrado por ID na URL | 404 |
| `InvalidReferenceException` | Referência inválida no body | 422 |
| `ValidationException` | Falha de validação FluentValidation | 400 |
| `ForbiddenException` | Sem permissão para o recurso | 403 |
| `ConflictException` | Conflito de dados (duplicidade) | 409 |
| `DomainException` | Regra de negócio violada | 400 |

---

## Checklist de Qualidade

Antes de finalizar qualquer modificação, verificar **TODOS** os itens:

### Build e Testes
- [ ] `dotnet build` passa sem erros
- [ ] `dotnet test` passa (todos os testes)
- [ ] Sem warnings críticos no build

### Endpoints
- [ ] Endpoints usam `/api/v{version}/` (versionamento)
- [ ] POST retorna DTO estruturado (não Guid/string)
- [ ] Status codes corretos (422 para referência inválida, não 404)
- [ ] `[ProducesResponseType]` para todos os status codes
- [ ] XML comments completos (`<summary>`, `<param>`, `<returns>`, `<response>`)

### Validações e Exceções
- [ ] FluentValidation para todos os Commands
- [ ] Exceções apropriadas (`NotFoundException`, `InvalidReferenceException`, etc.)
- [ ] Mensagens de erro em português

### Dados e Domain Layer
- [ ] Entidades herdam de `AggregateRoot` (não de `BaseEntity` diretamente)
- [ ] Domain Events herdam de `DomainEventBase`
- [ ] Snake_case em tabelas e colunas
- [ ] Migration criada se houve mudança no schema
- [ ] Global Query Filter configurado para nova entidade (tenant + soft-delete)
- [ ] Índice `is_deleted` configurado na EntityConfiguration

### Domain Events e Integração (OBRIGATÓRIO)
- [ ] Domain Event criado para **Create** (`AddDomainEvent` no método `Create`)
- [ ] Domain Event criado para **Update** (`AddDomainEvent` no método `Update`)
- [ ] Domain Event criado para **Delete** (`AddDomainEvent` no override de `SoftDelete`)
- [ ] Integration Events criados em `Application/Common/Events/`
- [ ] Conversão adicionada no `IntegrationEventOutboxInterceptor`
- [ ] Testes de integração verificam eventos no outbox (`IntegrationEventsTests.cs`)

### Testes
- [ ] Testes unitários para Handlers
- [ ] Testes unitários para Validators
- [ ] Testes de integração para endpoints
- [ ] Testes de integração para eventos no outbox
- [ ] Cenários de erro testados (400, 404, 422, etc.)

### Segurança e Autorização
- [ ] Sem secrets hardcoded
- [ ] `[Authorize(Policy = Permissions.X.Y)]` em cada endpoint com permissão específica
- [ ] Rate limiting aplicado
- [ ] Permissões definidas em `Permissions.cs` (classe + `All` + `AllDefinitions`)
- [ ] Permissões padrão atualizadas em `Roles.GetDefaultPermissions()`
- [ ] Testes de autorização: 401 (sem token) e 403 (sem permissão)

---

## Referência Rápida

### Criando um Command com Response DTO

```csharp
// 1. Response DTO (sempre criar para POST)
public record CreateMeuRecursoResponse(
    Guid Id,
    string Campo,
    DateTimeOffset CreatedAt);

// 2. Command (retorna DTO, não Guid)
public record CreateMeuRecursoCommand(string Campo) : IRequest<CreateMeuRecursoResponse>;

// 3. Handler
public class CreateMeuRecursoCommandHandler(IApplicationDbContext context)
    : IRequestHandler<CreateMeuRecursoCommand, CreateMeuRecursoResponse>
{
    public async Task<CreateMeuRecursoResponse> Handle(CreateMeuRecursoCommand request, CancellationToken ct)
    {
        var entity = new MeuRecurso { Campo = request.Campo };

        context.MeusRecursos.Add(entity);
        await context.SaveChangesAsync(ct);

        return new CreateMeuRecursoResponse(entity.Id, entity.Campo, entity.CreatedAt);
    }
}

// 4. Validator (obrigatório)
public class CreateMeuRecursoCommandValidator : AbstractValidator<CreateMeuRecursoCommand>
{
    public CreateMeuRecursoCommandValidator()
    {
        RuleFor(x => x.Campo)
            .NotEmpty().WithMessage("Campo é obrigatório")
            .MaximumLength(200).WithMessage("Campo deve ter no máximo 200 caracteres");
    }
}
```

### Criando um Endpoint (padrão correto)

```csharp
/// <summary>
/// Cria um novo recurso
/// </summary>
/// <param name="command">Dados do recurso</param>
/// <param name="ct">Token de cancelamento</param>
/// <returns>Recurso criado</returns>
/// <response code="201">Recurso criado com sucesso</response>
/// <response code="400">Dados de entrada inválidos</response>
/// <response code="401">Usuário não autenticado</response>
[HttpPost]
[ProducesResponseType(typeof(CreateMeuRecursoResponse), StatusCodes.Status201Created)]
[ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public async Task<ActionResult<CreateMeuRecursoResponse>> Create(
    CreateMeuRecursoCommand command,
    CancellationToken ct)
{
    var response = await sender.Send(command, ct);
    return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
}
```

### Endpoint com Referência a Outra Entidade

```csharp
/// <summary>
/// Cria um item vinculado a uma lista
/// </summary>
/// <response code="201">Item criado com sucesso</response>
/// <response code="400">Dados de entrada inválidos</response>
/// <response code="422">Lista referenciada não encontrada</response>
[HttpPost]
[ProducesResponseType(typeof(CreateItemResponse), StatusCodes.Status201Created)]
[ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
public async Task<ActionResult<CreateItemResponse>> Create(CreateItemCommand command, CancellationToken ct)
{
    // Handler usa InvalidReferenceException se ListaId não existir
    var response = await sender.Send(command, ct);
    return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
}
```

### Testes de Integração Completos

```csharp
public class MeuControllerTests : IntegrationTestBase
{
    [Fact]
    public async Task Create_WithValidData_ShouldReturn201WithFullResponse()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var command = new CreateMeuRecursoCommand("Valor");

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/meusrecursos", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();

        var result = await response.Content.ReadFromJsonAsync<CreateMeuRecursoResponse>();
        result.Should().NotBeNull();
        result!.Id.Should().NotBeEmpty();
        result.Campo.Should().Be("Valor");
        result.CreatedAt.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task Create_WithInvalidData_ShouldReturn400()
    {
        var client = await CreateAuthenticatedClientAsync();
        var command = new CreateMeuRecursoCommand(""); // Campo vazio

        var response = await client.PostAsJsonAsync("/api/v1/meusrecursos", command);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_WithInvalidReference_ShouldReturn422()
    {
        var client = await CreateAuthenticatedClientAsync();
        var command = new CreateItemCommand(Guid.NewGuid(), "Titulo"); // ListaId inexistente

        var response = await client.PostAsJsonAsync("/api/v1/itens", command);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Create_WithoutAuth_ShouldReturn401()
    {
        var command = new CreateMeuRecursoCommand("Valor");

        var response = await Client.PostAsJsonAsync("/api/v1/meusrecursos", command);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
```

### Teste Unitário de Handler

```csharp
public class CreateMeuRecursoCommandHandlerTests
{
    private readonly MockDbContext _context;
    private readonly CreateMeuRecursoCommandHandler _handler;

    public CreateMeuRecursoCommandHandlerTests()
    {
        _context = MockDbContext.Create();
        _handler = new CreateMeuRecursoCommandHandler(_context);
    }

    [Fact]
    public async Task Handle_WithValidCommand_ShouldReturnCompleteResponse()
    {
        // Arrange
        var command = new CreateMeuRecursoCommand("Valor");

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Id.Should().NotBeEmpty();
        result.Campo.Should().Be("Valor");
        result.CreatedAt.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(1));

        _context.MeusRecursos.Should().ContainSingle(x => x.Id == result.Id);
    }

    [Fact]
    public async Task Handle_WithInvalidReference_ShouldThrowInvalidReferenceException()
    {
        // Arrange
        var command = new CreateItemCommand(Guid.NewGuid(), "Titulo");

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<InvalidReferenceException>();
    }
}
```
