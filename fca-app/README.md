# TodoApp - Backend API

API RESTful para gerenciamento de tarefas construída com .NET 10, seguindo os princípios de Clean Architecture e CQRS.

## Sumário

- [Tecnologias](#tecnologias)
- [Arquitetura](#arquitetura)
- [Estrutura do Projeto](#estrutura-do-projeto)
- [Configuração e Execução](#configuração-e-execução)
- [Observabilidade](#observabilidade)
- [Multi-Tenancy](#multi-tenancy)
- [Autenticação](#autenticação)
- [Segurança](#segurança)
- [Versionamento da API](#versionamento-da-api)
- [Tratamento de Erros](#tratamento-de-erros)
- [Resiliência](#resiliência)
- [Endpoints da API](#endpoints-da-api)
- [Banco de Dados](#banco-de-dados)
- [Testes](#testes)
- [Docker](#docker)
- [Contribuição](#contribuição)
- [Padrões de Qualidade](#padrões-de-qualidade)

---

## Tecnologias

| Tecnologia | Versão | Descrição |
|------------|--------|-----------|
| .NET | 10.0 | Framework principal |
| ASP.NET Core | 10.0 | Web API framework |
| Entity Framework Core | 10.0 | ORM para acesso a dados |
| PostgreSQL | 16 | Banco de dados relacional |
| MediatR | 12.x | Implementação de Mediator pattern |
| FluentValidation | 11.x | Validação de comandos e queries |
| AutoMapper | 13.x | Mapeamento objeto-objeto |
| ASP.NET Core Identity | 10.0 | Gerenciamento de usuários |
| JWT Bearer | - | Autenticação via tokens |
| Confluent.Kafka | 2.6.x | Producer Kafka nativo para eventos |
| MassTransit | 8.2.x | Bus in-memory para MediatR |
| Swashbuckle | 7.x | Documentação OpenAPI/Swagger |
| Asp.Versioning | 8.1 | Versionamento de API via URL |
| Microsoft.Extensions.Http.Resilience | 10.x | Padrões de resiliência HTTP |
| xUnit | 2.9 | Framework de testes |
| FluentAssertions | 8.x | Assertions fluentes para testes |
| Testcontainers | 4.x | Containers para testes de integração |
| Bogus | 35.x | Geração de dados fake para testes |
| Serilog | 10.x | Logging estruturado |
| Seq | - | Agregação e visualização de logs |
| OpenTelemetry | 1.x | Métricas e tracing |
| Prometheus | - | Coleta de métricas |
| Grafana | - | Dashboards e visualização |

---

## Arquitetura

O projeto segue os princípios de **Clean Architecture** com separação clara de responsabilidades:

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

### Princípios Aplicados

- **SOLID**: Single Responsibility, Open/Closed, Liskov Substitution, Interface Segregation, Dependency Inversion
- **CQRS**: Command Query Responsibility Segregation via MediatR
- **DDD**: Domain-Driven Design com entidades ricas e value objects
- **Clean Architecture**: Dependências apontam para o centro (Domain)

### Padrão DDD: AggregateRoot vs Entity

No Domain-Driven Design, um **Aggregate** é um cluster de entidades tratadas como uma unidade. O **AggregateRoot** é a entidade principal que controla o acesso.

| Entidade | Herda de | Justificativa |
|----------|----------|---------------|
| `TodoList` | `AggregateRoot` | Entidade raiz - existe independentemente, referenciada externamente |
| `TodoItem` | `BaseEntity` | Entidade filha - pertence a um `TodoList`, não existe sozinha |

```
AGGREGATE: TodoList
┌────────────────────────────────────────┐
│  TodoList (AggregateRoot)              │
│  └── TodoItem[] (Entities)             │
└────────────────────────────────────────┘
```

> **Nota**: `BaseEntity` já fornece Domain Events, audit fields e soft-delete. `AggregateRoot` é um marcador semântico. A API permite acesso direto a `TodoItem` como desvio pragmático do DDD puro.

### Fluxo de uma Requisição

```
HTTP Request
    │
    ▼
┌─────────────┐
│ Controller  │ ──► Recebe request, valida modelo básico
└─────────────┘
    │
    ▼
┌─────────────┐
│  MediatR    │ ──► Roteia para o handler apropriado
└─────────────┘
    │
    ▼
┌─────────────────────────────────────────┐
│           Pipeline Behaviors            │
│  ┌─────────────────────────────────┐    │
│  │ UnhandledExceptionBehavior      │    │
│  ├─────────────────────────────────┤    │
│  │ ValidationBehavior              │    │ ──► FluentValidation
│  ├─────────────────────────────────┤    │
│  │ LoggingBehavior                 │    │ ──► Serilog
│  └─────────────────────────────────┘    │
└─────────────────────────────────────────┘
    │
    ▼
┌─────────────┐
│   Handler   │ ──► Executa lógica de negócio
└─────────────┘
    │
    ▼
┌─────────────┐
│  DbContext  │ ──► Persiste/consulta dados
└─────────────┘
    │
    ▼
HTTP Response
```

---

## Estrutura do Projeto

```
TodoApp/
├── src/
│   ├── TodoApp.Domain/                    # Camada de Domínio
│   │   ├── Common/
│   │   │   └── BaseEntity.cs              # Entidade base com audit fields
│   │   ├── Entities/
│   │   │   ├── TodoList.cs                # Agregado raiz de lista
│   │   │   └── TodoItem.cs                # Entidade de tarefa
│   │   ├── Enums/
│   │   │   └── TodoPriority.cs            # Low, Medium, High, Critical
│   │   └── Exceptions/
│   │       └── DomainException.cs         # Exceção de domínio
│   │
│   ├── TodoApp.Application/               # Camada de Aplicação
│   │   ├── Common/
│   │   │   ├── Behaviors/                 # MediatR Pipeline Behaviors
│   │   │   │   ├── LoggingBehavior.cs
│   │   │   │   ├── UnhandledExceptionBehavior.cs
│   │   │   │   └── ValidationBehavior.cs
│   │   │   ├── Exceptions/
│   │   │   │   ├── NotFoundException.cs
│   │   │   │   └── ValidationException.cs
│   │   │   ├── Interfaces/
│   │   │   │   ├── IApplicationDbContext.cs
│   │   │   │   ├── ICurrentUserService.cs
│   │   │   │   └── IJwtService.cs
│   │   │   ├── Mappings/
│   │   │   │   └── MappingProfile.cs      # AutoMapper profiles
│   │   │   └── Models/
│   │   │       └── PaginatedList.cs       # Paginação genérica
│   │   ├── Features/
│   │   │   ├── Auth/                      # Feature de autenticação
│   │   │   │   ├── Commands/
│   │   │   │   │   ├── Login/
│   │   │   │   │   └── Register/
│   │   │   │   └── Models/
│   │   │   │       └── AuthResponse.cs
│   │   │   ├── TodoLists/                 # Feature de listas
│   │   │   │   ├── Commands/
│   │   │   │   │   ├── CreateTodoList/
│   │   │   │   │   ├── UpdateTodoList/
│   │   │   │   │   └── DeleteTodoList/
│   │   │   │   └── Queries/
│   │   │   │       ├── GetTodoLists/
│   │   │   │       └── GetTodoListById/
│   │   │   └── TodoItems/                 # Feature de tarefas
│   │   │       ├── Commands/
│   │   │       │   ├── CreateTodoItem/
│   │   │       │   ├── UpdateTodoItem/
│   │   │       │   ├── CompleteTodoItem/
│   │   │       │   └── DeleteTodoItem/
│   │   │       └── Queries/
│   │   │           ├── GetTodoItems/
│   │   │           └── GetTodoItemById/
│   │   └── DependencyInjection.cs         # Registro de serviços
│   │
│   ├── TodoApp.Infrastructure/            # Camada de Infraestrutura
│   │   ├── Data/
│   │   │   ├── ApplicationDbContext.cs    # EF Core DbContext
│   │   │   ├── ApplicationDbContextInitializer.cs
│   │   │   ├── Configurations/            # Fluent API configurations
│   │   │   │   ├── TodoListConfiguration.cs
│   │   │   │   └── TodoItemConfiguration.cs
│   │   │   └── Migrations/                # EF Core migrations
│   │   ├── Identity/
│   │   │   ├── ApplicationUser.cs         # User entity com FullName
│   │   │   ├── IdentityService.cs         # Wrapper do UserManager
│   │   │   └── JwtService.cs              # Geração de JWT tokens
│   │   ├── Services/
│   │   │   └── CurrentUserService.cs      # Extrai user do HttpContext
│   │   └── DependencyInjection.cs
│   │
│   └── TodoApp.WebApi/                    # Camada de Apresentação
│       ├── Configuration/
│       │   ├── CorsSettings.cs            # Configurações de CORS
│       │   ├── SecurityHeadersSettings.cs # Configurações de headers de segurança
│       │   └── ConfigureSwaggerOptions.cs # Configuração do Swagger com versionamento
│       ├── Controllers/
│       │   ├── AuthController.cs          # Login/Register
│       │   ├── TodoListsController.cs     # CRUD de listas
│       │   └── TodoItemsController.cs     # CRUD de tarefas
│       ├── Extensions/
│       │   ├── ApiVersioningExtensions.cs # Configuração de versionamento de API
│       │   ├── RateLimitingExtensions.cs  # Configuração de rate limiting
│       │   ├── SecurityExtensions.cs      # CORS e headers de segurança
│       │   └── HttpResilienceExtensions.cs # Políticas de resiliência HTTP
│       ├── Filters/
│       │   └── ApiExceptionFilterAttribute.cs
│       ├── Middleware/
│       │   ├── GlobalExceptionMiddleware.cs    # Tratamento global de exceções (RFC 7807)
│       │   └── SecurityHeadersMiddleware.cs    # Injeção de headers de segurança
│       ├── appsettings.json
│       ├── appsettings.Development.json
│       ├── Dockerfile
│       └── Program.cs                     # Entry point e configurações
│
├── tests/
│   ├── TodoApp.Domain.Tests/              # Testes unitários do domínio
│   │   └── Entities/
│   │       ├── TodoListTests.cs
│   │       └── TodoItemTests.cs
│   ├── TodoApp.Application.Tests/         # Testes da camada de aplicação
│   ├── TodoApp.Infrastructure.Tests/      # Testes de infraestrutura
│   └── TodoApp.IntegrationTests/          # Testes de integração E2E
│       ├── Fixtures/
│       │   ├── CustomWebApplicationFactory.cs
│       │   ├── IntegrationTestBase.cs
│       │   ├── TestDataHelper.cs
│       │   └── PaginatedListResponse.cs
│       └── Controllers/
│           ├── AuthControllerTests.cs
│           ├── TodoListsControllerTests.cs
│           └── TodoItemsControllerTests.cs
│
├── docker-compose.yml
├── .dockerignore
├── .gitignore
└── TodoApp.sln
```

---

## Configuração e Execução

### Pré-requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker](https://www.docker.com/get-started) (para PostgreSQL e execução containerizada)
- [Git](https://git-scm.com/)

### Variáveis de Ambiente

| Variável | Descrição | Padrão |
|----------|-----------|--------|
| `ConnectionStrings__DefaultConnection` | String de conexão PostgreSQL | Ver appsettings.json |
| `JwtSettings__Secret` | Chave secreta para assinatura JWT (mín. 32 chars) | Definido em appsettings |
| `JwtSettings__Issuer` | Emissor do token | TodoApp |
| `JwtSettings__Audience` | Audiência do token | TodoApp |
| `JwtSettings__ExpirationMinutes` | Tempo de expiração do token | 60 |

### Execução Local (sem Docker)

```bash
# 1. Clone o repositório
git clone <repo-url>
cd fca-app

# 2. Restaurar dependências
dotnet restore

# 3. Subir PostgreSQL (via Docker)
docker run -d --name postgres-dev \
  -e POSTGRES_DB=todoapp \
  -e POSTGRES_USER=postgres \
  -e POSTGRES_PASSWORD=postgres \
  -p 5432:5432 \
  postgres:16-alpine

# 4. Aplicar migrations
dotnet ef database update -p src/TodoApp.Infrastructure -s src/TodoApp.WebApi

# 5. Executar a API
dotnet run --project src/TodoApp.WebApi

# A API estará disponível em https://localhost:5001 ou http://localhost:5000
```

### Execução com Docker Compose

```bash
# Subir todos os serviços (API + PostgreSQL)
docker-compose up -d

# Verificar logs
docker-compose logs -f api

# Parar serviços
docker-compose down

# Parar e remover volumes (limpa dados)
docker-compose down -v
```

### Acessar a Documentação

- **Swagger UI**: http://localhost:5000/swagger
- **OpenAPI JSON**: http://localhost:5000/swagger/v1/swagger.json

---

## Observabilidade

O projeto implementa observabilidade completa com logging estruturado, métricas e health checks.

### Stack de Observabilidade

| Componente | URL | Descrição |
|------------|-----|-----------|
| Seq | http://localhost:8081 | Agregação e visualização de logs |
| Prometheus | http://localhost:9090 | Coleta e armazenamento de métricas |
| Grafana | http://localhost:3000 | Dashboards (login: admin/admin) |

### Endpoints de Saúde

| Endpoint | Descrição | Uso |
|----------|-----------|-----|
| `GET /health` | Liveness check - verifica se a aplicação está rodando | Kubernetes liveness probe |
| `GET /ready` | Readiness check - verifica conexão com banco de dados | Kubernetes readiness probe |
| `GET /metrics` | Métricas em formato Prometheus | Scraping pelo Prometheus |

### Correlation ID

Todas as requisições são rastreadas através de um Correlation ID único:

- **Header**: `X-Correlation-Id`
- Se não fornecido, um ID único é gerado automaticamente
- O ID é propagado em todos os logs e retornado no header de resposta

```bash
# Testar com Correlation ID específico
curl -H "X-Correlation-Id: meu-teste-123" http://localhost:5000/api/v1/todolists

# O mesmo ID aparecerá:
# - Nos logs do Seq
# - No header de resposta X-Correlation-Id
```

### Logging Estruturado

Os logs são enviados para o Seq em formato JSON estruturado com:

- `CorrelationId` - ID único da requisição
- `RequestMethod` - Método HTTP
- `RequestPath` - Caminho da requisição
- `StatusCode` - Código de resposta
- `Elapsed` - Tempo de processamento (ms)
- `ElapsedMilliseconds` - Duração precisa em milissegundos
- `UserAgent` - Cliente que fez a requisição
- `MachineName` - Servidor que processou
- `ThreadId` - Thread de processamento

### OpenTelemetry Tracing

Tracing distribuído para rastreamento de requisições através de múltiplos serviços:

```csharp
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddEntityFrameworkCoreInstrumentation()
        .AddOtlpExporter());
```

**Instrumentações habilitadas:**
- ASP.NET Core (requisições HTTP)
- HttpClient (chamadas externas)
- Entity Framework Core (queries de banco)
- Custom spans para operações de negócio

### Request Logging Middleware

Middleware customizado que registra métricas de tempo para cada requisição:

```
[14:32:15 INF] HTTP GET /api/v1/todolists responded 200 in 45.32 ms
```

**Propriedades capturadas:**
- Duração total da requisição
- Tempo de processamento do handler
- Overhead do middleware pipeline

### Métricas Disponíveis

Métricas expostas no endpoint `/metrics`:

**Métricas de Sistema (Runtime)**:
- `process_cpu_seconds_total` - Uso de CPU
- `dotnet_gc_*` - Métricas de Garbage Collection
- `process_working_set_bytes` - Uso de memória

**Métricas HTTP**:
- `http_server_request_duration_seconds` - Duração das requisições
- `http_server_active_requests` - Requisições em andamento

**Métricas de Negócio Customizadas**:
- `todoapp_todos_created_total` - Total de todos criados
- `todoapp_todos_completed_total` - Total de todos completados
- `todoapp_users_registered_total` - Total de usuários registrados

### Verificação Rápida

```bash
# 1. Subir a stack completa
docker-compose up -d

# 2. Verificar health checks
curl http://localhost:5000/health
# Resposta: {"status":"Healthy","totalDuration":"00:00:00.001",...}

curl http://localhost:5000/ready
# Resposta: {"status":"Healthy","entries":{"postgresql":{"status":"Healthy",...}}}

# 3. Verificar métricas
curl http://localhost:5000/metrics
# Resposta: Métricas em formato Prometheus

# 4. Acessar UIs
# - Seq: http://localhost:8081
# - Prometheus: http://localhost:9090
# - Grafana: http://localhost:3000 (admin/admin)
```

---

## Multi-Tenancy

A API implementa um sistema completo de multi-tenancy para isolamento de dados entre organizações.

### Arquitetura Multi-Tenant

| Aspecto | Implementação |
|---------|---------------|
| **Estratégia** | Tenant-per-row (coluna `tenant_id` em todas as entidades) |
| **Isolamento** | Global Query Filters no EF Core |
| **Identificação** | Claim `tenant_id` no JWT token |
| **Administração** | Primeiro usuário de cada tenant se torna Administrator |

### Entidade Tenant

```csharp
public class Tenant
{
    public Guid Id { get; private set; }
    public string Name { get; private set; }      // Ex: "Minha Empresa"
    public string Slug { get; private set; }      // Ex: "minha-empresa" (único)
    public DateTime CreatedAt { get; private set; }
    public bool IsActive { get; private set; }
}
```

### Fluxo de Registro com Tenant

```
POST /api/v1/auth/register
{
  "email": "user@example.com",
  "password": "Password123!",
  "fullName": "John Doe",
  "tenantName": "Minha Empresa"     // Opcional: nome do tenant (slug gerado automaticamente)
}
```

**Lógica de criação:**

| Cenário | Comportamento |
|---------|---------------|
| `tenantName` fornecido | Cria novo tenant com slug gerado automaticamente (ex: "minha-empresa") |
| Nenhum fornecido | Cria tenant automático baseado no nome do usuário (ex: "João Silva's Workspace") |

> **Nota**: Todo usuário registrado se torna **Administrator** do seu próprio tenant. Para adicionar usuários a um tenant existente, use `POST /api/v1/users` (requer permissão `Users.Create`).

### Registro Sempre Cria Novo Tenant

> ⚠️ **IMPORTANTE**: O endpoint de registro **sempre** cria um novo tenant. O usuário registrado se torna Administrator desse tenant.

- Registro via `/api/v1/auth/register` → cria novo tenant → usuário recebe role `Administrator`
- Criação via `/api/v1/users` (por admin) → usuário no mesmo tenant → recebe role `User`

Para adicionar usuários a um tenant existente, um Administrator deve usar o endpoint `POST /api/v1/users`.

### Isolamento Automático de Dados

O isolamento é garantido por **Global Query Filters** do EF Core:

```csharp
// Todas as queries automaticamente filtram por tenant
builder.Entity<TodoList>()
    .HasQueryFilter(x => x.TenantId == _currentUser.TenantId);

// Exemplo de query que é automaticamente filtrada
var lists = await context.TodoLists.ToListAsync();
// SQL gerado: SELECT * FROM todo_lists WHERE tenant_id = @currentTenantId
```

**Garantias:**
- Usuários do Tenant A **nunca** veem dados do Tenant B
- O filtro é aplicado automaticamente em todas as queries
- Não há possibilidade de "esquecer" o filtro em uma query

### TenantId em BaseEntity

Todas as entidades de domínio herdam de `BaseEntity` que inclui `TenantId`:

```csharp
public abstract class BaseEntity
{
    public Guid Id { get; protected set; }
    public Guid TenantId { get; protected set; }  // ← Isolamento multi-tenant
    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}
```

O `TenantId` é automaticamente preenchido pelo `AuditableEntityInterceptor` quando uma entidade é criada.

### JWT com Informações de Tenant

O token JWT inclui o `tenant_id` do usuário:

```json
{
  "payload": {
    "sub": "user-guid",
    "email": "user@example.com",
    "tenant_id": "tenant-guid",
    "role": ["User"],
    "permission": ["TodoLists.View", "TodoLists.Create"],
    "exp": 1234567890
  }
}
```

### Resposta de Autenticação com Tenant

Endpoints de autenticação retornam informações do tenant:

```json
{
  "token": "eyJ...",
  "email": "user@example.com",
  "fullName": "John Doe",
  "roles": ["Administrator"],
  "permissions": ["TodoLists.View", ...],
  "tenant": {
    "id": "550e8400-e29b-41d4-a716-446655440000",
    "name": "Minha Empresa",
    "slug": "minha-empresa"
  },
  "tokenType": "Bearer"
}
```

### Gestão de Usuários Scoped por Tenant

Todas as operações de gestão de usuários são automaticamente filtradas pelo tenant do usuário logado:

- `GET /api/v1/users` → Lista apenas usuários do mesmo tenant
- `POST /api/v1/users` → Cria usuário no tenant do usuário logado
- `DELETE /api/v1/users/{id}` → Só pode excluir usuários do mesmo tenant

**Validações de segurança:**
- Não pode excluir o último Administrator do tenant
- Não pode remover a role Administrator do último admin do tenant

---

## Autorização (Roles e Permissões)

A API implementa um sistema de autorização baseado em **Roles** e **Permissões** granulares.

### Roles Disponíveis

| Role | Descrição | Bypass de Permissões |
|------|-----------|----------------------|
| `Administrator` | Acesso total ao sistema | Sim (todas as permissões implícitas) |
| `User` | Usuário padrão com permissões limitadas | Não |

### Permissões Disponíveis

| Módulo | Permissão | Descrição |
|--------|-----------|-----------|
| **TodoLists** | `TodoLists.View` | Visualizar listas de tarefas |
| | `TodoLists.Create` | Criar listas de tarefas |
| | `TodoLists.Edit` | Editar listas de tarefas |
| | `TodoLists.Delete` | Excluir listas de tarefas |
| **TodoItems** | `TodoItems.View` | Visualizar itens de tarefa |
| | `TodoItems.Create` | Criar itens de tarefa |
| | `TodoItems.Edit` | Editar itens de tarefa |
| | `TodoItems.Delete` | Excluir itens de tarefa |
| | `TodoItems.Complete` | Marcar itens como concluídos |
| **Users** | `Users.View` | Visualizar usuários |
| | `Users.Create` | Criar usuários |
| | `Users.Edit` | Editar usuários |
| | `Users.Delete` | Excluir usuários |
| | `Users.ManageRoles` | Gerenciar roles dos usuários |
| | `Users.ManagePermissions` | Gerenciar permissões dos usuários |

### Primeiro Usuário por Tenant

O **primeiro usuário a se registrar em cada tenant** automaticamente recebe a role `Administrator`. Isso permite que cada organização tenha seu próprio administrador inicial.

Usuários subsequentes no mesmo tenant recebem a role `User` com as permissões padrão.

> **Nota**: Este comportamento é por tenant, não global. Cada tenant pode ter múltiplos administradores.

### Permissões Padrão por Role

**Administrator:**
- Bypass completo - todas as permissões são concedidas implicitamente

**User:**
- Todas as permissões de TodoLists (View, Create, Edit, Delete)
- Todas as permissões de TodoItems (View, Create, Edit, Delete, Complete)
- `Users.View` (apenas visualização de usuários)

### Fluxo de Verificação de Permissões

```
┌─────────────┐
│  Request    │
└──────┬──────┘
       │
       ▼
┌─────────────────────────┐
│ É Administrator?        │
│ (role check)            │
└──────┬──────────────────┘
       │
   Sim │          Não
       │            │
       ▼            ▼
┌──────────┐  ┌─────────────────────────┐
│ PERMITIR │  │ Tem permissão no JWT?   │
└──────────┘  └──────┬──────────────────┘
                     │
                 Sim │          Não
                     │            │
                     ▼            ▼
              ┌──────────┐  ┌──────────┐
              │ PERMITIR │  │ 403      │
              └──────────┘  └──────────┘
```

---

## Autenticação

A API utiliza **JWT Bearer Tokens** para autenticação.

### Fluxo de Autenticação

```
┌─────────┐          ┌─────────┐          ┌──────────┐
│ Cliente │          │   API   │          │ Database │
└────┬────┘          └────┬────┘          └────┬─────┘
     │                    │                    │
     │ POST /api/v1/auth/register              │
     │ {email, password, fullName}             │
     │───────────────────>│                    │
     │                    │ Criar usuário      │
     │                    │───────────────────>│
     │                    │<───────────────────│
     │                    │                    │
     │    {token, email, fullName, expiresAt}  │
     │<───────────────────│                    │
     │                    │                    │
     │ GET /api/v1/todolists                   │
     │ Authorization: Bearer <token>           │
     │───────────────────>│                    │
     │                    │ Validar JWT        │
     │                    │ Extrair userId     │
     │                    │───────────────────>│
     │                    │<───────────────────│
     │    {items: [...]}  │                    │
     │<───────────────────│                    │
```

### Estrutura do Token JWT

```json
{
  "header": {
    "alg": "HS256",
    "typ": "JWT"
  },
  "payload": {
    "sub": "user-guid",
    "email": "user@example.com",
    "name": "User Name",
    "tenant_id": "tenant-guid",
    "role": ["User"],
    "permission": ["TodoLists.View", "TodoLists.Create", ...],
    "jti": "unique-token-id",
    "exp": 1234567890,
    "iss": "TodoApp",
    "aud": "TodoApp"
  }
}
```

> **Nota**: O claim `tenant_id` é usado para identificar o tenant do usuário e garantir isolamento de dados.

### Exemplo de Uso

```bash
# 1. Registrar usuário
curl -X POST http://localhost:5000/api/v1/auth/register \
  -H "Content-Type: application/json" \
  -d '{"email":"user@example.com","password":"Test@123456","fullName":"John Doe"}'

# Resposta:
# {"token":"eyJhbG...","email":"user@example.com","fullName":"John Doe","expiresAt":"..."}

# 2. Usar token em requisições autenticadas
curl http://localhost:5000/api/v1/todolists \
  -H "Authorization: Bearer eyJhbG..."
```

---

## Segurança

A API implementa múltiplas camadas de segurança para proteger contra ameaças comuns.

### CORS (Cross-Origin Resource Sharing)

Configuração via `appsettings.json`:

```json
{
  "CorsSettings": {
    "AllowedOrigins": ["https://app.example.com", "https://admin.example.com"],
    "AllowedMethods": ["GET", "POST", "PUT", "DELETE", "PATCH"],
    "AllowedHeaders": ["Content-Type", "Authorization", "X-Correlation-Id"],
    "AllowCredentials": true,
    "MaxAgeSeconds": 3600
  }
}
```

### Security Headers

Headers de segurança injetados automaticamente em todas as respostas:

| Header | Valor | Propósito |
|--------|-------|-----------|
| `X-Content-Type-Options` | `nosniff` | Previne MIME type sniffing |
| `X-Frame-Options` | `DENY` | Previne clickjacking |
| `X-XSS-Protection` | `1; mode=block` | Proteção XSS legada |
| `Referrer-Policy` | `strict-origin-when-cross-origin` | Controla informações de referrer |
| `Content-Security-Policy` | `default-src 'self'` | Previne injeção de conteúdo |
| `Permissions-Policy` | `geolocation=(), camera=()` | Restringe APIs do browser |

### Rate Limiting

Limites de requisições para proteção contra abuso:

| Política | Limite | Janela | Aplicação |
|----------|--------|--------|-----------|
| `authenticated` | 200 requisições | 60 segundos | Usuários autenticados |
| `anonymous` | 30 requisições | 60 segundos | Requisições não autenticadas |

**Resposta ao exceder limite:**
```json
{
  "type": "https://httpstatuses.com/429",
  "title": "Too Many Requests",
  "status": 429,
  "detail": "Rate limit exceeded. Try again in 45 seconds.",
  "retryAfter": 45
}
```

Headers de rate limiting na resposta:
- `X-RateLimit-Limit`: Limite total
- `X-RateLimit-Remaining`: Requisições restantes
- `X-RateLimit-Reset`: Tempo até reset (Unix timestamp)

---

## Versionamento da API

A API utiliza versionamento via URL para garantir compatibilidade e evolução controlada.

### Formato de URL

```
/api/v{version}/[controller]
```

**Exemplos:**
- `/api/v1/todolists` - Versão 1
- `/api/v2/todolists` - Versão 2 (futuro)

### Configuração

Baseado no pacote `Asp.Versioning.Mvc`:

```csharp
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
    options.ApiVersionReader = new UrlSegmentApiVersionReader();
})
.AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
});
```

### Headers de Resposta

Todas as respostas incluem informações de versão:

- `api-supported-versions`: Versões suportadas (ex: `1.0`)
- `api-deprecated-versions`: Versões deprecadas (se houver)

---

## Tratamento de Erros

A API implementa o padrão **RFC 7807 Problem Details** para respostas de erro estruturadas.

### Estrutura do Problema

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

### Códigos de Erro

| Código | Categoria | Descrição |
|--------|-----------|-----------|
| `VAL-001` | Validation | Erro de validação de campo |
| `VAL-002` | Validation | Formato de dados inválido |
| `AUTH-001` | Authentication | Token inválido ou expirado |
| `AUTH-002` | Authentication | Credenciais inválidas |
| `AUTH-003` | Authorization | Acesso não autorizado ao recurso |
| `RES-001` | Resource | Recurso não encontrado (por ID na URL) |
| `RES-002` | Resource | Conflito de recurso |
| `RES-004` | Resource | Referência inválida (entidade no body não existe) |
| `BUS-001` | Business | Regra de negócio violada |
| `SYS-001` | System | Erro interno do servidor |

### Mapeamento de Exceções

| Exceção | Status HTTP | Código | Uso |
|---------|-------------|--------|-----|
| `ValidationException` | 400 Bad Request | VAL-001 | Validação de campos (FluentValidation) |
| `NotFoundException` | 404 Not Found | RES-001 | Recurso não encontrado por ID na URL |
| `InvalidReferenceException` | 422 Unprocessable Entity | RES-004 | Referência inválida no body do request |
| `ForbiddenException` | 403 Forbidden | AUTH-003 | Sem permissão para acessar o recurso |
| `ConflictException` | 409 Conflict | RES-002 | Conflito de dados (duplicidade) |
| `DomainException` | 400 Bad Request | BUS-001 | Regra de negócio violada |
| `Exception` (genérica) | 500 Internal Server Error | SYS-001 | Erro inesperado |

> ⚠️ **Importante**: Use `NotFoundException` (404) apenas quando o recurso é buscado por ID na URL.
> Para referências inválidas no body de um POST (ex: `todoListId` inexistente), use `InvalidReferenceException` (422).

---

## Resiliência

A API implementa padrões de resiliência para garantir estabilidade e recuperação automática de falhas.

### HTTP Resilience

Políticas de resiliência para chamadas HTTP externas usando `Microsoft.Extensions.Http.Resilience`:

| Política | Configuração | Descrição |
|----------|--------------|-----------|
| Retry | 3 tentativas, backoff exponencial (2s base) | Retentar em falhas transientes |
| Circuit Breaker | 50% falhas, 30s duração | Evitar sobrecarga em serviços degradados |
| Timeout | 30 segundos | Limite de tempo por requisição |

**Exemplo de configuração:**
```csharp
builder.Services.AddHttpClient("ExternalApi")
    .AddStandardResilienceHandler(options =>
    {
        options.Retry.MaxRetryAttempts = 3;
        options.Retry.Delay = TimeSpan.FromSeconds(2);
        options.CircuitBreaker.FailureRatio = 0.5;
        options.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(30);
        options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(30);
    });
```

### Database Resilience

Políticas de resiliência para operações de banco de dados:

```csharp
options.UseNpgsql(connectionString, npgsqlOptions =>
{
    npgsqlOptions.EnableRetryOnFailure(
        maxRetryCount: 3,
        maxRetryDelay: TimeSpan.FromSeconds(10),
        errorCodesToAdd: null);
});
```

| Configuração | Valor | Descrição |
|--------------|-------|-----------|
| Max Retry Count | 3 | Número máximo de retentativas |
| Max Retry Delay | 10 segundos | Tempo máximo entre retentativas |
| Transient Errors | Automático | Detecta erros transientes do PostgreSQL |

---

## Endpoints da API

### Auth Controller

| Método | Endpoint | Descrição | Auth |
|--------|----------|-----------|------|
| POST | `/api/v1/auth/register` | Registrar novo usuário | Não |
| POST | `/api/v1/auth/login` | Autenticar usuário | Não |

#### POST /api/v1/auth/register

**Request:**
```json
{
  "email": "string (required, valid email)",
  "password": "string (required, min 8 chars, uppercase, lowercase, digit)",
  "fullName": "string (required)",
  "tenantName": "string (optional) - nome do tenant (slug gerado automaticamente)"
}
```

**Response (200 OK):**
```json
{
  "token": "string (JWT token)",
  "email": "string",
  "fullName": "string",
  "expiresAt": "datetime",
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

**Comportamento:**
- Sempre cria um **novo tenant** para o usuário registrado
- Se `tenantName` fornecido → cria tenant com esse nome (slug gerado automaticamente)
- Se nenhum → cria tenant automático (ex: "João Silva's Workspace")
- Usuário registrado sempre recebe role `Administrator` do seu tenant

> **Nota**: Para adicionar usuários a um tenant existente, use `POST /api/v1/users` (requer permissão `Users.Create`).

**Erros:**
- `400 Bad Request` - Email já em uso ou validação falhou
- `429 Too Many Requests` - Limite de requisições excedido

#### POST /api/v1/auth/login

**Request:**
```json
{
  "email": "string (required)",
  "password": "string (required)"
}
```

**Response (200 OK):**
```json
{
  "token": "string (JWT token)",
  "email": "string",
  "fullName": "string",
  "expiresAt": "datetime",
  "roles": ["User"],
  "permissions": ["TodoLists.View", "TodoLists.Create", ...],
  "tenant": {
    "id": "uuid",
    "name": "Minha Empresa",
    "slug": "minha-empresa"
  },
  "tokenType": "Bearer"
}
```

**Erros:**
- `401 Unauthorized` - Credenciais inválidas
- `429 Too Many Requests` - Limite de requisições excedido

---

### TodoLists Controller

| Método | Endpoint | Descrição | Auth |
|--------|----------|-----------|------|
| GET | `/api/v1/todolists` | Listar todas as listas do usuário | Sim |
| GET | `/api/v1/todolists/{id}` | Obter lista por ID | Sim |
| POST | `/api/v1/todolists` | Criar nova lista | Sim |
| PUT | `/api/v1/todolists/{id}` | Atualizar lista | Sim |
| DELETE | `/api/v1/todolists/{id}` | Excluir lista | Sim |

#### GET /api/v1/todolists

**Query Parameters:**
- `page` (int, default: 1) - Número da página
- `pageSize` (int, default: 20) - Itens por página

**Response (200 OK):**
```json
{
  "items": [
    {
      "id": "guid",
      "title": "string",
      "description": "string | null",
      "itemCount": "int",
      "completedItemCount": "int",
      "createdAt": "datetime"
    }
  ],
  "pageNumber": 1,
  "totalPages": 1,
  "totalCount": 1,
  "hasPreviousPage": false,
  "hasNextPage": false
}
```

#### GET /api/v1/todolists/{id}

**Response (200 OK):**
```json
{
  "id": "guid",
  "title": "string",
  "description": "string | null",
  "items": [
    {
      "id": "guid",
      "title": "string",
      "isCompleted": false,
      "dueDate": "datetime | null",
      "priority": 0
    }
  ],
  "createdAt": "datetime"
}
```

**Erros:**
- `404 Not Found` - Lista não encontrada
- `429 Too Many Requests` - Limite de requisições excedido

#### POST /api/v1/todolists

**Request:**
```json
{
  "title": "string (required)",
  "description": "string | null"
}
```

**Response (201 Created):**
```json
{
  "id": "guid",
  "title": "string",
  "description": "string | null",
  "createdAt": "datetime"
}
```

**Headers:**
- `Location: /api/v1/todolists/{id}`

**Erros:**
- `400 Bad Request` - Validação de campos falhou
- `401 Unauthorized` - Usuário não autenticado

#### PUT /api/v1/todolists/{id}

**Request:**
```json
{
  "id": "guid (must match route)",
  "title": "string (required)",
  "description": "string | null"
}
```

**Response:** `204 No Content`

**Erros:**
- `400 Bad Request` - ID não confere ou validação falhou
- `404 Not Found` - Lista não encontrada
- `429 Too Many Requests` - Limite de requisições excedido

#### DELETE /api/v1/todolists/{id}

**Response:** `204 No Content`

**Erros:**
- `404 Not Found` - Lista não encontrada
- `429 Too Many Requests` - Limite de requisições excedido

---

### TodoItems Controller

| Método | Endpoint | Descrição | Auth |
|--------|----------|-----------|------|
| GET | `/api/v1/todoitems` | Listar tarefas de uma lista | Sim |
| GET | `/api/v1/todoitems/{id}` | Obter tarefa por ID | Sim |
| POST | `/api/v1/todoitems` | Criar nova tarefa | Sim |
| PUT | `/api/v1/todoitems/{id}` | Atualizar tarefa | Sim |
| PATCH | `/api/v1/todoitems/{id}/complete` | Marcar como concluída | Sim |
| DELETE | `/api/v1/todoitems/{id}` | Excluir tarefa | Sim |

### Users Controller

| Método | Endpoint | Descrição | Permissão |
|--------|----------|-----------|-----------|
| GET | `/api/v1/users` | Listar todos os usuários | `Users.View` |
| GET | `/api/v1/users/roles` | Listar roles disponíveis no sistema | `Users.View` |
| GET | `/api/v1/users/permissions` | Listar permissões disponíveis no sistema | `Users.View` |
| GET | `/api/v1/users/{id}` | Obter usuário por ID | `Users.View` |
| POST | `/api/v1/users` | Criar novo usuário | `Users.Create` |
| PUT | `/api/v1/users/{id}` | Atualizar usuário | `Users.Edit` |
| DELETE | `/api/v1/users/{id}` | Excluir usuário | `Users.Delete` |
| GET | `/api/v1/users/{id}/roles` | Listar roles do usuário | `Users.View` |
| POST | `/api/v1/users/{id}/roles` | Adicionar role ao usuário | `Users.ManageRoles` |
| DELETE | `/api/v1/users/{id}/roles/{role}` | Remover role do usuário | `Users.ManageRoles` |
| GET | `/api/v1/users/{id}/permissions` | Listar permissões do usuário | `Users.View` |
| POST | `/api/v1/users/{id}/permissions` | Adicionar permissão ao usuário | `Users.ManagePermissions` |
| DELETE | `/api/v1/users/{id}/permissions/{perm}` | Remover permissão do usuário | `Users.ManagePermissions` |

#### GET /api/v1/users

Lista todos os usuários do tenant atual com suas roles e permissões.

**Response (200 OK):**
```json
[
  {
    "id": "string",
    "email": "user@example.com",
    "fullName": "John Doe",
    "roles": ["User"],
    "permissions": ["TodoLists.View", "TodoLists.Create", ...]
  }
]
```

#### GET /api/v1/users/roles

Retorna todas as roles disponíveis no sistema.

**Response (200 OK):**
```json
["Administrator", "User"]
```

#### GET /api/v1/users/permissions

Retorna todas as permissões disponíveis no sistema com detalhes.

**Response (200 OK):**
```json
[
  {
    "key": "TodoLists.View",
    "module": "TodoLists",
    "action": "View",
    "description": "Visualizar listas de tarefas"
  },
  {
    "key": "TodoLists.Create",
    "module": "TodoLists",
    "action": "Create",
    "description": "Criar listas de tarefas"
  }
]
```

#### POST /api/v1/users

**Request:**
```json
{
  "email": "string (required, valid email)",
  "password": "string (required, min 8 chars)",
  "fullName": "string (required)"
}
```

**Response (201 Created):**
```json
{
  "id": "string",
  "email": "string",
  "fullName": "string"
}
```

**Erros:**
- `400 Bad Request` - Email já em uso ou validação falhou
- `403 Forbidden` - Sem permissão `Users.Create`

#### GET /api/v1/users/{id}

**Response (200 OK):**
```json
{
  "id": "string",
  "email": "string",
  "fullName": "string",
  "roles": ["Administrator", "User"],
  "permissions": ["TodoLists.View", "TodoLists.Create", ...]
}
```

#### POST /api/v1/users/{id}/roles

**Request:**
```json
{
  "roleName": "Administrator"
}
```

**Erros:**
- `400 Bad Request` - Role inválida ou usuário já possui a role
- `404 Not Found` - Usuário não encontrado

#### POST /api/v1/users/{id}/permissions

**Request:**
```json
{
  "permission": "Users.Create"
}
```

**Erros:**
- `400 Bad Request` - Permissão inválida ou usuário já possui
- `404 Not Found` - Usuário não encontrado

#### Validações Especiais

- **Não pode excluir a si mesmo**: Tentativa de auto-exclusão retorna 400
- **Não pode excluir último admin**: Proteção contra remoção do último administrador
- **Não pode remover role de último admin**: Proteção da role Administrator

#### GET /api/v1/todoitems

**Query Parameters:**
- `todoListId` (guid, required) - ID da lista
- `isCompleted` (bool, optional) - Filtrar por status
- `priority` (int, optional) - Filtrar por prioridade (0-3)
- `page` (int, default: 1) - Número da página
- `pageSize` (int, default: 20) - Itens por página

**Response (200 OK):**
```json
{
  "items": [
    {
      "id": "guid",
      "title": "string",
      "description": "string | null",
      "isCompleted": false,
      "dueDate": "datetime | null",
      "priority": 0,
      "completedAt": "datetime | null",
      "createdAt": "datetime"
    }
  ],
  "pageNumber": 1,
  "totalPages": 1,
  "totalCount": 1,
  "hasPreviousPage": false,
  "hasNextPage": false
}
```

#### POST /api/v1/todoitems

**Request:**
```json
{
  "todoListId": "guid (required)",
  "title": "string (required)",
  "description": "string | null",
  "dueDate": "datetime | null",
  "priority": 0
}
```

**Priority Values:**
- `0` - Low
- `1` - Medium
- `2` - High
- `3` - Critical

**Response (201 Created):**
```json
{
  "id": "guid",
  "title": "string",
  "description": "string | null",
  "dueDate": "datetime | null",
  "priority": 0,
  "isCompleted": false,
  "createdAt": "datetime"
}
```

**Erros:**
- `400 Bad Request` - Validação de campos falhou
- `401 Unauthorized` - Usuário não autenticado
- `422 Unprocessable Entity` - TodoListId não existe ou não pertence ao usuário

#### PATCH /api/v1/todoitems/{id}/complete

**Response:** `204 No Content`

Marca a tarefa como concluída e registra `completedAt`.

---

### Client Events Controller (Schema Documentation)

Endpoints públicos para documentação dos eventos aceitos pelo sistema de sincronização offline.

| Método | Endpoint | Descrição | Auth |
|--------|----------|-----------|------|
| GET | `/api/v1/client-events/schema` | Schema completo do envelope e payloads | Não |
| GET | `/api/v1/client-events/types` | Tipos de eventos aceitos com descrições | Não |
| GET | `/api/v1/client-events/example/{eventType}` | Exemplo completo de evento | Não |

#### GET /api/v1/client-events/schema

Retorna a estrutura completa do `ClientTodoEvent` e todos os payloads.

**Response (200 OK):**
```json
{
  "envelope": {
    "eventId": { "type": "guid", "description": "Identificador único do evento (para idempotência)", "required": true },
    "entityId": { "type": "guid", "description": "ID da entidade (TodoList ou TodoItem)", "required": true },
    "eventType": { "type": "string", "description": "Tipo do evento (ver eventTypes)", "required": true },
    "userId": { "type": "string", "description": "ID do usuário que executou a ação", "required": true },
    "tenantId": { "type": "guid", "description": "ID do tenant", "required": true },
    "clientId": { "type": "guid", "description": "UUID do dispositivo cliente", "required": true },
    "localSequence": { "type": "long", "description": "Sequência local no dispositivo", "required": true },
    "clientTimestamp": { "type": "datetime", "description": "Timestamp ISO 8601 (para conflitos)", "required": true },
    "payload": { "type": "string", "description": "JSON serializado do payload específico", "required": true }
  },
  "payloads": {
    "todoList": {
      "title": { "type": "string", "description": "Título da lista", "required": true },
      "description": { "type": "string?", "description": "Descrição opcional", "required": false }
    },
    "todoItem": {
      "title": { "type": "string", "description": "Título do item", "required": true },
      "description": { "type": "string?", "description": "Descrição opcional", "required": false },
      "dueDate": { "type": "datetime?", "description": "Data de vencimento", "required": false },
      "priority": { "type": "string", "description": "Low | Medium | High | Critical", "required": true },
      "todoListId": { "type": "guid", "description": "ID da lista pai", "required": true },
      "isCompleted": { "type": "boolean", "description": "Status de conclusão", "required": true }
    }
  }
}
```

#### GET /api/v1/client-events/types

Retorna os tipos de eventos aceitos com descrição e payload esperado.

**Response (200 OK):**
```json
{
  "eventTypes": [
    { "type": "TodoListCreated", "description": "Cria uma nova lista de tarefas", "payloadType": "todoList", "entityIdDescription": "ID da nova lista (gerado pelo cliente)" },
    { "type": "TodoListUpdated", "description": "Atualiza título/descrição de uma lista existente", "payloadType": "todoList", "entityIdDescription": "ID da lista a ser atualizada" },
    { "type": "TodoListDeleted", "description": "Remove uma lista (soft-delete)", "payloadType": "todoList", "entityIdDescription": "ID da lista a ser removida" },
    { "type": "TodoItemCreated", "description": "Cria um novo item de tarefa", "payloadType": "todoItem", "entityIdDescription": "ID do novo item (gerado pelo cliente)" },
    { "type": "TodoItemUpdated", "description": "Atualiza um item existente", "payloadType": "todoItem", "entityIdDescription": "ID do item a ser atualizado" },
    { "type": "TodoItemCompleted", "description": "Marca item como completo ou incompleto", "payloadType": "todoItem", "entityIdDescription": "ID do item" },
    { "type": "TodoItemDeleted", "description": "Remove um item (soft-delete)", "payloadType": "todoItem", "entityIdDescription": "ID do item a ser removido" }
  ],
  "priorities": ["Low", "Medium", "High", "Critical"],
  "topicPattern": "todo-client-events.{tenantId}"
}
```

#### GET /api/v1/client-events/example/{eventType}

Retorna um exemplo completo de evento para um tipo específico.

**Path Parameters:**
- `eventType` (string, required) - Tipo do evento (case-insensitive): `TodoListCreated`, `TodoListUpdated`, `TodoListDeleted`, `TodoItemCreated`, `TodoItemUpdated`, `TodoItemCompleted`, `TodoItemDeleted`

**Response (200 OK) para `TodoItemCreated`:**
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
  "payload": "{\"title\":\"Minha Tarefa\",\"description\":\"Descrição da tarefa\",\"dueDate\":\"2026-01-20T00:00:00Z\",\"priority\":\"Medium\",\"todoListId\":\"3fa85f64-5717-4562-b3fc-2c963f66afa6\",\"isCompleted\":false}"
}
```

**Erros:**
- `404 Not Found` - Tipo de evento não encontrado

---

## Banco de Dados

### Modelo de Dados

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
              │
              │ 1:N
              ▼
┌─────────────────────────────────┐
│          AspNetUsers            │
├─────────────────────────────────┤
│ Id (PK)                         │
│ UserName                        │
│ Email                           │
│ FullName                        │
│ PasswordHash                    │
│ tenant_id (FK → tenants)        │
│ ...                             │
└─────────────────────────────────┘
              │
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
│ created_at (timestamp)          │
│ created_by (varchar, nullable)  │
│ updated_at (timestamp, nullable)│
│ updated_by (varchar, nullable)  │
│ is_deleted (boolean)            │  ← Soft-delete
│ deleted_at (timestamp, nullable)│
│ deleted_by (varchar, nullable)  │
└─────────────────────────────────┘
              │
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
│ priority (int)                  │
│ todo_list_id (FK → todo_lists)  │
│ tenant_id (FK → tenants)        │
│ created_at (timestamp)          │
│ created_by (varchar, nullable)  │
│ updated_at (timestamp, nullable)│
│ updated_by (varchar, nullable)  │
│ is_deleted (boolean)            │  ← Soft-delete
│ deleted_at (timestamp, nullable)│
│ deleted_by (varchar, nullable)  │
└─────────────────────────────────┘
```

> **Nota**: O `tenant_id` é incluído em `BaseEntity` e é automaticamente preenchido quando entidades são criadas. Global Query Filters garantem isolamento automático entre tenants.

### Convenções

- **Nomenclatura**: snake_case para tabelas e colunas
- **Primary Keys**: UUID/GUID gerados pelo banco
- **Audit Fields**: `created_at`, `created_by`, `updated_at`, `updated_by`
- **Soft Delete**: Implementado via `ISoftDeletable` (campos `is_deleted`, `deleted_at`, `deleted_by`)
- **Índices**: Criados automaticamente para FKs, campos de busca frequente e `is_deleted`

### Soft-Delete

O sistema implementa soft-delete automático para todas as entidades que herdam de `BaseEntity`:

| Campo | Tipo | Descrição |
|-------|------|-----------|
| `is_deleted` | boolean | Flag de exclusão lógica |
| `deleted_at` | timestamp | Data/hora da exclusão |
| `deleted_by` | varchar | Usuário que excluiu |

**Funcionamento:**
- Quando `Remove()` é chamado, o `SoftDeleteInterceptor` converte para soft-delete
- Global Query Filters excluem automaticamente registros deletados das consultas
- Nenhuma alteração necessária nos handlers existentes

```csharp
// Código existente continua funcionando
context.TodoLists.Remove(todoList);  // Automaticamente convertido para soft-delete
await context.SaveChangesAsync(ct);
```

### Domain Events e Integration Events

O sistema suporta Domain Events para entidades que herdam de `AggregateRoot`, com publicação automática para Kafka via Outbox Pattern:

```csharp
// Publicar evento de domínio
public class TodoList : AggregateRoot
{
    public static TodoList Create(string title, string? description, string userId)
    {
        var todoList = new TodoList { Title = title, Description = description, UserId = userId };
        todoList.AddDomainEvent(new TodoListCreatedEvent(todoList));
        return todoList;
    }
}
```

**Arquitetura de Eventos:**

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                              Application Flow                                │
├─────────────────────────────────────────────────────────────────────────────┤
│  1. Command Handler → 2. Domain Method → 3. AddDomainEvent()                │
│           │                                                                  │
│           ▼                                                                  │
│  4. SaveChangesAsync()                                                       │
│           │                                                                  │
│           ▼ SavingChanges                                                    │
│  ┌─────────────────────────────────────────────────────────────┐            │
│  │ IntegrationEventOutboxInterceptor                           │            │
│  │   → Captura Domain Events                                   │            │
│  │   → Converte para Integration Events                        │            │
│  │   → INSERT INTO integration_event_outbox (mesma transação)  │            │
│  └─────────────────────────────────────────────────────────────┘            │
│           │                                                                  │
│           ▼ COMMIT (dados + outbox atomicamente)                            │
│           │                                                                  │
│           ▼ SavedChanges                                                     │
│  ┌─────────────────────────────────────────────────────────────┐            │
│  │ IntegrationEventOutboxInterceptor                           │            │
│  │   → Publica Domain Events via MediatR (handlers internos)   │            │
│  └─────────────────────────────────────────────────────────────┘            │
│           │                                                                  │
│           ▼ Background (polling 1s)                                          │
│  ┌─────────────────────────────────────────────────────────────┐            │
│  │ OutboxProcessorService                                      │            │
│  │   → SELECT FROM integration_event_outbox WHERE ProcessedAt IS NULL       │
│  │   → Confluent.Kafka IProducer<string, string>               │            │
│  │   → Topic: todo-server-events.{tenantId}                    │            │
│  │   → UPDATE ProcessedAt = NOW()                              │            │
│  └─────────────────────────────────────────────────────────────┘            │
└─────────────────────────────────────────────────────────────────────────────┘
```

**Benefícios:**
- ✅ **Atomicidade**: Dados e outbox commitam na mesma transação
- ✅ **Tenant Isolation**: Tópicos dinâmicos `todo-server-events.{tenantId}`
- ✅ **Resiliência**: Retry automático (até 5 tentativas) pelo OutboxProcessorService
- ✅ **At-least-once delivery**: Se Kafka estiver indisponível, eventos aguardam no outbox

**Integration Events Disponíveis:**

| Evento | Descrição |
|--------|-----------|
| `TodoListCreatedIntegrationEvent` | Lista criada |
| `TodoListUpdatedIntegrationEvent` | Lista atualizada |
| `TodoListDeletedIntegrationEvent` | Lista excluída |
| `TodoItemCreatedIntegrationEvent` | Item criado |
| `TodoItemUpdatedIntegrationEvent` | Item atualizado |
| `TodoItemCompletedIntegrationEvent` | Item completado |
| `TodoItemDeletedIntegrationEvent` | Item excluído |

**Configuração Kafka:**

```json
// appsettings.json
{
  "Kafka": {
    "BootstrapServers": "localhost:19092",
    "ConsumerGroupId": "backend-consumer-group"
  }
}
```

### Client Events (Offline Sync)

O sistema suporta sincronização offline através do consumo de eventos de clientes via Kafka. Clientes mobile/web podem operar offline e sincronizar mudanças quando reconectarem.

**Arquitetura:**

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                          Client → Server Sync                                │
├─────────────────────────────────────────────────────────────────────────────┤
│                                                                              │
│  ┌──────────────┐     ┌─────────────────────────────┐     ┌──────────────┐ │
│  │ Mobile/Web   │     │         Kafka               │     │   Backend    │ │
│  │   Client     │────▶│ todo-client-events.{tenant} │────▶│   API        │ │
│  │              │     │                             │     │              │ │
│  └──────────────┘     └─────────────────────────────┘     └──────┬───────┘ │
│        │                                                          │        │
│        │ Gera eventos                          KafkaConsumerService│        │
│        │ offline com                           consome e processa │        │
│        │ EventId único                                 │          │        │
│        │ (idempotência)                               ▼          │        │
│        │                                    ┌─────────────────────┐        │
│        │                                    │ ClientEventProcessor│        │
│        │                                    │  • Idempotência     │        │
│        │                                    │  • Last-Write-Wins  │        │
│        │                                    │  • Tenant Isolation │        │
│        │                                    └─────────┬───────────┘        │
│        │                                              │                    │
│        │                                              ▼                    │
│        │                                    ┌─────────────────────┐        │
│        │                                    │    PostgreSQL       │        │
│        │◀───────────────────────────────────│ • TodoLists         │        │
│                                             │ • TodoItems         │        │
│        Recebe eventos de volta              │ • ProcessedEvents   │        │
│        via todo-server-events.{tenant}      └─────────────────────┘        │
│                                                                              │
└─────────────────────────────────────────────────────────────────────────────┘
```

**Tópicos Kafka:**

| Tópico | Direção | Descrição |
|--------|---------|-----------|
| `todo-client-events.{tenantId}` | Client → Server | Eventos gerados por clientes offline |
| `todo-server-events.{tenantId}` | Server → Client | Eventos gerados pelo servidor (outbox) |

**Estrutura do Evento (ClientTodoEvent):**

```json
{
  "eventId": "guid - Identificador único para idempotência",
  "entityId": "guid - ID da entidade (gerado pelo cliente)",
  "eventType": "string - TodoListCreated | TodoListUpdated | etc.",
  "userId": "string - ID do usuário",
  "tenantId": "guid - ID do tenant",
  "clientId": "guid - UUID do dispositivo cliente",
  "localSequence": "long - Sequência local no dispositivo",
  "clientTimestamp": "datetime - Timestamp ISO 8601",
  "payload": "string - JSON serializado do payload"
}
```

**Tipos de Eventos Aceitos:**

| Evento | Payload | Descrição |
|--------|---------|-----------|
| `TodoListCreated` | `TodoListPayload` | Cria nova lista (EntityId gerado pelo cliente) |
| `TodoListUpdated` | `TodoListPayload` | Atualiza lista existente |
| `TodoListDeleted` | - | Remove lista (soft-delete) |
| `TodoItemCreated` | `TodoItemPayload` | Cria novo item (EntityId gerado pelo cliente) |
| `TodoItemUpdated` | `TodoItemPayload` | Atualiza item existente |
| `TodoItemCompleted` | `TodoItemPayload` | Marca item como completo/incompleto |
| `TodoItemDeleted` | - | Remove item (soft-delete) |

**Payloads:**

```json
// TodoListPayload
{
  "title": "string (required)",
  "description": "string?"
}

// TodoItemPayload
{
  "title": "string (required)",
  "description": "string?",
  "dueDate": "datetime?",
  "priority": "Low | Medium | High | Critical",
  "todoListId": "guid (required)",
  "isCompleted": "boolean"
}
```

**Garantias:**

| Garantia | Implementação |
|----------|---------------|
| **Idempotência** | `ProcessedClientEvents` tabela rastreia `EventId` já processados |
| **Conflict Resolution** | Last-Write-Wins baseado em `clientTimestamp` vs `UpdatedAt` |
| **Tenant Isolation** | Validação de `TenantId` em todas as operações |
| **At-Least-Once** | Offset commitado apenas após processamento bem-sucedido |
| **Ordering** | `localSequence` para ordenar eventos do mesmo cliente |

**Fluxo de Processamento:**

```
1. KafkaConsumerService recebe mensagem
           │
           ▼
2. ClientEventProcessor.ProcessAsync()
           │
           ▼
3. Verifica idempotência (EventId já processado?)
           │
   ├── Sim → Skip (retorna sucesso)
   │
   └── Não ↓
           │
           ▼
4. Executa handler por EventType
   • TodoListCreated → Cria ou atualiza (last-write-wins)
   • TodoListUpdated → Atualiza se timestamp mais recente
   • TodoListDeleted → Soft-delete
   • TodoItemCreated → Cria ou atualiza (last-write-wins)
   • TodoItemUpdated → Atualiza se timestamp mais recente
   • TodoItemCompleted → Complete/Uncomplete
   • TodoItemDeleted → Soft-delete
           │
           ▼
5. Salva ProcessedClientEvent (marca como processado)
           │
           ▼
6. SaveChangesAsync() → Domain Events → Outbox → Kafka
           │
           ▼
7. Commit offset no Kafka
```

**Arquivos Importantes:**

| Arquivo | Responsabilidade |
|---------|------------------|
| `Infrastructure/Messaging/KafkaConsumerService.cs` | Background service que consome do Kafka |
| `Infrastructure/Messaging/ClientEventProcessor.cs` | Processa eventos e aplica mudanças |
| `Infrastructure/Messaging/ClientEventContext.cs` | Context para rastrear origem do evento |
| `Domain/Entities/ProcessedClientEvent.cs` | Entidade para idempotência |
| `Application/Common/Events/ClientTodoEvent.cs` | Contrato do evento de cliente |
| `Application/Features/ClientEvents/Payloads/` | Payloads de TodoList e TodoItem |

**Endpoints de Documentação:**

Para facilitar a implementação do frontend, existem endpoints que retornam o schema dos eventos:

- `GET /api/v1/client-events/schema` - Schema completo
- `GET /api/v1/client-events/types` - Tipos de eventos aceitos
- `GET /api/v1/client-events/example/{eventType}` - Exemplo de evento

### Migrations

```bash
# Criar nova migration
dotnet ef migrations add NomeDaMigration \
  -p src/TodoApp.Infrastructure \
  -s src/TodoApp.WebApi

# Aplicar migrations pendentes
dotnet ef database update \
  -p src/TodoApp.Infrastructure \
  -s src/TodoApp.WebApi

# Reverter última migration
dotnet ef database update PreviousMigrationName \
  -p src/TodoApp.Infrastructure \
  -s src/TodoApp.WebApi

# Gerar script SQL
dotnet ef migrations script \
  -p src/TodoApp.Infrastructure \
  -s src/TodoApp.WebApi \
  -o migration.sql
```

---

## Testes

### Estrutura de Testes

| Projeto | Tipo | Quantidade | Descrição |
|---------|------|------------|-----------|
| TodoApp.Domain.Tests | Unit | 33 | Testes de entidades e regras de domínio |
| TodoApp.Application.Tests | Unit | 189 | Testes de handlers e validators |
| TodoApp.Infrastructure.Tests | Unit | 73 | Testes de serviços de infraestrutura |
| TodoApp.WebApi.Tests | Unit | 14 | Testes de controllers e middleware |
| TodoApp.IntegrationTests | Integration | 148 | Testes E2E com banco real |
| **Total** | - | **457** | - |

### Executar Testes

```bash
# Todos os testes
dotnet test

# Com verbosidade
dotnet test --verbosity normal

# Projeto específico
dotnet test tests/TodoApp.IntegrationTests

# Com cobertura de código
dotnet test --collect:"XPlat Code Coverage"

# Filtrar por nome
dotnet test --filter "FullyQualifiedName~AuthController"
```

### Testes de Integração

Os testes de integração utilizam:

- **Testcontainers**: Sobe um container PostgreSQL real para cada execução
- **WebApplicationFactory**: Cria um servidor in-memory da API
- **Bogus**: Gera dados fake realistas

```csharp
public class TodoListsControllerTests : IntegrationTestBase
{
    [Fact]
    public async Task Create_WithValidData_ShouldReturn201()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var command = new CreateTodoListCommand("My List", null);

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/todolists", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }
}
```

### Padrões de Teste

- **Nomenclatura**: `[Método]_[Cenário]_[ResultadoEsperado]`
- **Estrutura**: Arrange-Act-Assert (AAA)
- **Assertions**: FluentAssertions para legibilidade
- **Dados**: Bogus/Faker para geração de dados

---

## Docker

### Dockerfile

O Dockerfile utiliza multi-stage build para otimização:

```dockerfile
# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish -c Release -o /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
USER appuser
ENTRYPOINT ["dotnet", "TodoApp.WebApi.dll"]
```

### Docker Compose

```yaml
services:
  api:
    build: .
    ports:
      - "5000:8080"
    depends_on:
      db:
        condition: service_healthy
    environment:
      - ConnectionStrings__DefaultConnection=Host=db;...

  db:
    image: postgres:16-alpine
    environment:
      POSTGRES_DB: todoapp
      POSTGRES_USER: postgres
      POSTGRES_PASSWORD: postgres
    ports:
      - "5432:5432"
    volumes:
      - postgres_data:/var/lib/postgresql/data
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U postgres"]
```

### Comandos Úteis

```bash
# Build da imagem
docker build -t todoapp-api -f src/TodoApp.WebApi/Dockerfile .

# Executar container isolado
docker run -d -p 5000:8080 --name todoapp todoapp-api

# Verificar logs
docker logs -f todoapp

# Acessar container
docker exec -it todoapp /bin/bash

# Limpar recursos
docker system prune -a
```

---

## Contribuição

### Conventional Commits

Este projeto segue o padrão [Conventional Commits](https://www.conventionalcommits.org/):

```
<type>[optional scope]: <description>

[optional body]

[optional footer(s)]
```

**Tipos:**
- `feat`: Nova funcionalidade
- `fix`: Correção de bug
- `docs`: Documentação
- `style`: Formatação
- `refactor`: Refatoração
- `test`: Testes
- `chore`: Manutenção

**Exemplos:**
```bash
feat(auth): add JWT token refresh endpoint
fix(todoitems): correct priority filter logic
docs: update API endpoints documentation
test(integration): add complete endpoint tests
```

---

## Padrões de Qualidade

> ⚠️ **IMPORTANTE**: O código desta API segue padrões rigorosos de qualidade. Todas as contribuições devem seguir estas regras.

### Regras de Endpoints

| Regra | Descrição |
|-------|-----------|
| **Retorno de POST** | Endpoints POST devem retornar DTO estruturado, nunca GUID/string raw |
| **Status 404** | Usar apenas quando recurso não é encontrado por ID na URL |
| **Status 422** | Usar para referências inválidas no body (ex: `todoListId` inexistente) |
| **Documentação** | Todo endpoint deve ter XML comments e `[ProducesResponseType]` |
| **Autorização** | Todo CRUD deve ter `[Authorize(Policy = Permissions.X.Y)]` com permissão específica |

### Domain Events Obrigatórios

> ⚠️ **CRÍTICO**: Toda operação que **cria, atualiza ou exclui** uma entidade DEVE gerar um Domain Event.

**Por que:**
- Eventos são publicados no Kafka (`todo-server-events.{tenantId}`)
- Garantem rastreabilidade e integração com sistemas externos

**Para cada nova entidade, criar:**
1. Domain Events em `Domain/Events/` (Created, Updated, Deleted)
2. Integration Events em `Application/Common/Events/`
3. Conversão no `IntegrationEventOutboxInterceptor`
4. Testes em `IntegrationTests/Events/IntegrationEventsTests.cs`

```csharp
// Na entidade - OBRIGATÓRIO disparar eventos
public static MinhaEntidade Create(...) {
    var e = new MinhaEntidade { ... };
    e.AddDomainEvent(new MinhaEntidadeCriadaEvent(e));  // ✅
    return e;
}

public void Update(...) {
    // ... lógica
    AddDomainEvent(new MinhaEntidadeAtualizadaEvent(this));  // ✅
}

public override void SoftDelete(string? deletedBy = null) {
    base.SoftDelete(deletedBy);
    AddDomainEvent(new MinhaEntidadeExcluidaEvent(Id, TenantId));  // ✅
}
```

> 📚 Documentação completa em [AGENT.md](./AGENT.md) seção "Domain Events Obrigatórios".

---

### Regras de Autorização Obrigatórias

> ⚠️ **CRÍTICO**: Todo novo CRUD implementado DEVE seguir o padrão de autorização baseada em permissões.

1. **Definir Permissões**: Adicionar constantes em `Permissions.cs` para o novo módulo
2. **Definir Permissões Padrão**: Atualizar `Roles.GetDefaultPermissions()` em `Roles.cs`
3. **Atualizar AllDefinitions**: Adicionar em `Permissions.AllDefinitions` com descrições
4. **Proteger Endpoints**: Usar `[Authorize(Policy = Permissions.Modulo.Acao)]` em cada endpoint
5. **Testar Autorização**: Adicionar testes para verificar 401 (sem token) e 403 (sem permissão)

**Exemplo de estrutura para novo módulo:**

```csharp
// 1. Em Permissions.cs
public static class NovoModulo
{
    public const string View = "NovoModulo.View";
    public const string Create = "NovoModulo.Create";
    public const string Edit = "NovoModulo.Edit";
    public const string Delete = "NovoModulo.Delete";
}

// 2. Em Controller
[HttpGet]
[Authorize(Policy = Permissions.NovoModulo.View)]
public async Task<ActionResult<IReadOnlyList<Dto>>> GetAll() { ... }
```

### Bibliotecas Obrigatórias

| Funcionalidade | Biblioteca |
|----------------|------------|
| Validação | FluentValidation |
| Mapeamento | AutoMapper |
| Mediator | MediatR |
| Testes (Assertions) | FluentAssertions |
| Mocking | NSubstitute |
| Integração | Testcontainers |
| Dados Fake | Bogus |

### Testes Obrigatórios

- **Testes Unitários**: Handlers, Validators, Entidades de Domínio
- **Testes de Integração**: Todos os endpoints (cenários de sucesso e erro)

### Checklist Antes de Merge

- [ ] Build passa sem erros (`dotnet build`)
- [ ] Todos os testes passam (`dotnet test`)
- [ ] POST retorna DTO (não GUID/string)
- [ ] Status codes corretos (422 para referência inválida)
- [ ] `[ProducesResponseType]` para todos os status codes
- [ ] Testes unitários adicionados
- [ ] Testes de integração adicionados
- [ ] FluentValidation para Commands
- [ ] Endpoints protegidos com `[Authorize(Policy = Permissions.X.Y)]`
- [ ] Permissões definidas em `Permissions.cs` e `Permissions.AllDefinitions`
- [ ] Testes de autorização (401 sem token, 403 sem permissão)
- [ ] **Domain Events**: Create/Update/Delete disparam eventos
- [ ] **Integration Events**: Conversão adicionada no interceptor
- [ ] **Testes de Eventos**: Verificam eventos salvos no outbox

> 📚 Para mais detalhes, consulte o arquivo [AGENT.md](./AGENT.md) na seção "Padrões de Qualidade Obrigatórios".

---

## Licença

Este projeto é privado e de uso interno.

---

## Contato

Para dúvidas ou sugestões, entre em contato com a equipe de desenvolvimento.
