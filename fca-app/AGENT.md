# AGENT.md - Guia para Agentes de IA

Documentação técnica para agentes de IA (como Claude) trabalharem efetivamente com o codebase do TodoApp.

## Sumário

- [Visão Geral do Projeto](#visão-geral-do-projeto)
- [Estrutura do Codebase](#estrutura-do-codebase)
- [Padrões de Código](#padrões-de-código)
- [Fluxo de Requisição](#fluxo-de-requisição)
- [API Reference](#api-reference)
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

### Arquitetura: Clean Architecture + CQRS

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
  "fullName": "John Doe"
}

// Response 200 OK
{
  "token": "eyJhbG...",
  "email": "user@example.com",
  "fullName": "John Doe",
  "expiresAt": "2024-01-01T12:00:00Z"
}
```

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
│          AspNetUsers            │
├─────────────────────────────────┤
│ Id (PK, nvarchar)               │
│ UserName, Email, FullName       │
│ PasswordHash, ...               │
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
│ created_at, created_by          │
│ updated_at, updated_by          │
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
│ created_at, created_by          │
│ updated_at, updated_by          │
└─────────────────────────────────┘
```

### Convenções

- **Nomenclatura**: `snake_case` para tabelas e colunas
- **PKs**: UUID/GUID gerados pelo banco
- **Audit Fields**: `created_at`, `created_by`, `updated_at`, `updated_by` (automático via `SaveChangesAsync`)
- **Soft Delete**: Não implementado (hard delete)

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

## Checklist de Qualidade

Antes de finalizar qualquer modificação:

- [ ] **Build passa sem erros**: `dotnet build`
- [ ] **Todos os testes passam**: `dotnet test`
- [ ] **Sem warnings críticos**: Verificar output do build
- [ ] **Endpoints usam `/api/v1/`**: Manter padrão de versionamento
- [ ] **Validações implementadas**: FluentValidation para Commands
- [ ] **Exceções tratadas**: Usar exceções apropriadas (NotFoundException, ValidationException)
- [ ] **Audit fields**: Entidades herdam de BaseEntity
- [ ] **Snake_case no DB**: Tabelas e colunas seguem convenção
- [ ] **Testes adicionados**: Unit e/ou Integration conforme necessidade
- [ ] **Sem secrets hardcoded**: Usar appsettings ou environment variables
- [ ] **Documentação Swagger**: XML comments e ProducesResponseType

---

## Referência Rápida

### Criando um Command

```csharp
// 1. Command
public record MeuCommand(string Campo) : IRequest<Guid>;

// 2. Handler
public class MeuCommandHandler(IApplicationDbContext context)
    : IRequestHandler<MeuCommand, Guid>
{
    public async Task<Guid> Handle(MeuCommand request, CancellationToken ct)
    {
        // Lógica
        await context.SaveChangesAsync(ct);
        return id;
    }
}

// 3. Validator
public class MeuCommandValidator : AbstractValidator<MeuCommand>
{
    public MeuCommandValidator()
    {
        RuleFor(x => x.Campo).NotEmpty();
    }
}
```

### Criando um Endpoint

```csharp
[HttpPost]
[ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
[ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
public async Task<ActionResult<Guid>> Create(MeuCommand command, CancellationToken ct)
{
    var id = await sender.Send(command, ct);
    return CreatedAtAction(nameof(GetById), new { id }, id);
}
```

### Adicionando Teste de Integração

```csharp
public class MeuControllerTests : IntegrationTestBase
{
    [Fact]
    public async Task Create_WithValidData_ShouldReturn201()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var command = new MeuCommand("Valor");

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/meu", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }
}
```
