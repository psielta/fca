# Arquitetura do TodoApp

## Visão Geral

O TodoApp segue os princípios de **Clean Architecture** com separação clara de responsabilidades em camadas concêntricas.

## Camadas da Arquitetura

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

### Domain Layer

A camada mais interna, sem dependências externas:

- **Entities**: TodoList, TodoItem
- **Enums**: TodoPriority
- **Exceptions**: DomainException
- **Common**: BaseEntity com campos de auditoria

### Application Layer

Contém a lógica de aplicação:

- **Commands/Queries**: CQRS via MediatR
- **Behaviors**: Pipeline behaviors (logging, validação, exceções)
- **DTOs**: Objetos de transferência de dados
- **Interfaces**: Contratos para infraestrutura

### Infrastructure Layer

Implementações concretas:

- **Data**: EF Core DbContext, Configurations, Migrations
- **Identity**: ASP.NET Core Identity, JWT Service
- **Services**: CurrentUserService, CorrelationContext

### WebApi Layer

Interface HTTP:

- **Controllers**: REST endpoints
- **Middleware**: CorrelationId, Exception handling
- **Filters**: ApiExceptionFilter
- **Extensions**: Serilog, OpenTelemetry, HealthChecks

---

## Observabilidade

### Arquitetura de Observabilidade

```
┌─────────────┐     ┌─────────────┐     ┌─────────────┐
│   Grafana   │────▶│ Prometheus  │────▶│  TodoApp    │
│  :3000      │     │   :9090     │     │   :5000     │
└─────────────┘     └─────────────┘     └──────┬──────┘
                                               │
                    ┌─────────────┐             │
                    │     Seq     │◀────────────┘
                    │   :8081     │     Logs via Serilog
                    └─────────────┘
```

### Fluxo de Observabilidade

```
HTTP Request
    │
    ▼
┌───────────────────────────────────────────────────┐
│           CorrelationIdMiddleware                  │
│  • Extrai ou gera X-Correlation-Id                │
│  • Adiciona ao HttpContext.Items                  │
│  • Push para LogContext (Serilog)                 │
└───────────────────────────────────────────────────┘
    │
    ▼
┌───────────────────────────────────────────────────┐
│              Health Checks                         │
│  • /health → Liveness (self check)                │
│  • /ready  → Readiness (PostgreSQL check)         │
└───────────────────────────────────────────────────┘
    │
    ▼
┌───────────────────────────────────────────────────┐
│           OpenTelemetry                            │
│  • /metrics → Prometheus exporter                 │
│  • ASP.NET Core instrumentation                   │
│  • EF Core instrumentation                        │
│  • Runtime instrumentation                        │
└───────────────────────────────────────────────────┘
    │
    ▼
┌───────────────────────────────────────────────────┐
│         Serilog Request Logging                    │
│  • Enriquece com CorrelationId                    │
│  • Adiciona RequestHost, UserAgent                │
│  • Ajusta LogLevel por status code                │
└───────────────────────────────────────────────────┘
    │
    ▼
Controller → MediatR Pipeline → Handler → Response
```

### Componentes de Observabilidade

#### 1. CorrelationIdMiddleware

Localização: `src/TodoApp.WebApi/Middleware/CorrelationIdMiddleware.cs`

```csharp
// Extrai do header ou gera novo
var correlationId = context.Request.Headers["X-Correlation-Id"].FirstOrDefault()
                   ?? Guid.NewGuid().ToString("N");

// Adiciona à resposta
context.Response.Headers.TryAdd("X-Correlation-Id", correlationId);

// Disponibiliza via HttpContext.Items
context.Items["CorrelationId"] = correlationId;

// Push para LogContext do Serilog
using (LogContext.PushProperty("CorrelationId", correlationId))
{
    await next(context);
}
```

#### 2. SerilogExtensions

Localização: `src/TodoApp.WebApi/Extensions/SerilogExtensions.cs`

Configuração:
- Enriquecedores: MachineName, ThreadId, FromLogContext
- Sinks: Console (texto legível em dev, JSON em prod), Seq
- Request logging com enriquecimento customizado
- Ajuste dinâmico de LogLevel por status code

#### 3. HealthCheckExtensions

Localização: `src/TodoApp.WebApi/Extensions/HealthCheckExtensions.cs`

Endpoints:
- `/health` - Liveness probe (tag: `live`)
- `/ready` - Readiness probe (tags: `ready`, `db`)

Checks implementados:
- `self` - Verifica se a aplicação está respondendo
- `postgresql` - Verifica conexão com o banco de dados

#### 4. OpenTelemetryExtensions

Localização: `src/TodoApp.WebApi/Extensions/OpenTelemetryExtensions.cs`

Métricas:
- ASP.NET Core instrumentation
- HTTP Client instrumentation
- Runtime instrumentation (.NET CLR)
- Custom meters (TodoApp.Api)

Tracing:
- ASP.NET Core (com filtro para health checks)
- HTTP Client
- Entity Framework Core

#### 5. ApiMetrics

Localização: `src/TodoApp.WebApi/Services/ApiMetrics.cs`

Métricas de negócio:
- `todoapp.todos.created` - Counter de todos criados
- `todoapp.todos.completed` - Counter de todos completados
- `todoapp.users.registered` - Counter de usuários registrados
- `todoapp.request.duration` - Histogram de duração de requests

### Configuração

#### appsettings.json

```json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "Microsoft.EntityFrameworkCore": "Warning",
        "Microsoft.AspNetCore.Diagnostics.HealthChecks": "Warning"
      }
    },
    "SeqUrl": "http://seq:5341"
  },
  "OpenTelemetry": {
    "ServiceName": "TodoApp.Api",
    "ServiceVersion": "1.0.0"
  }
}
```

#### docker-compose.yml (Serviços de Observabilidade)

```yaml
services:
  seq:
    image: datalust/seq:latest
    ports:
      - "5341:5341"   # Ingest
      - "8081:80"     # UI

  prometheus:
    image: prom/prometheus:latest
    ports:
      - "9090:9090"
    volumes:
      - ./observability/prometheus/prometheus.yml:/etc/prometheus/prometheus.yml

  grafana:
    image: grafana/grafana:latest
    ports:
      - "3000:3000"
    environment:
      - GF_SECURITY_ADMIN_USER=admin
      - GF_SECURITY_ADMIN_PASSWORD=admin
```

### Pipeline Order no Program.cs

```csharp
app.UseCorrelationId();           // 1. Captura correlation ID
app.UseHealthChecksConfiguration(); // 2. Health checks (antes de auth)
app.UseOpenTelemetryConfiguration(); // 3. Metrics endpoint
app.UseSerilogRequestLoggingWithCorrelation(); // 4. Request logging
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
```

---

## Padrões Aplicados

### CQRS (Command Query Responsibility Segregation)

Separação clara entre operações de leitura (Queries) e escrita (Commands):

```
Commands/                    Queries/
├── CreateTodoList/         ├── GetTodoLists/
│   ├── Command.cs          │   ├── Query.cs
│   ├── CommandHandler.cs   │   ├── QueryHandler.cs
│   └── CommandValidator.cs │   └── Dto.cs
```

### MediatR Pipeline Behaviors

Ordem de execução:
1. `UnhandledExceptionBehavior` - Captura exceções não tratadas
2. `ValidationBehavior` - FluentValidation
3. `LoggingBehavior` - Logging com CorrelationId

### Repository Pattern

Abstraído via `IApplicationDbContext` para desacoplamento do EF Core.

---

## Estrutura de Diretórios

```
fca-app/
├── docs/
│   └── architecture.md
├── observability/
│   ├── prometheus/
│   │   └── prometheus.yml
│   └── grafana/
│       └── provisioning/
│           └── datasources/
│               └── datasources.yml
├── src/
│   ├── TodoApp.Domain/
│   ├── TodoApp.Application/
│   ├── TodoApp.Infrastructure/
│   └── TodoApp.WebApi/
│       ├── Controllers/
│       ├── Extensions/
│       │   ├── HealthCheckExtensions.cs
│       │   ├── OpenTelemetryExtensions.cs
│       │   └── SerilogExtensions.cs
│       ├── Filters/
│       ├── Middleware/
│       │   └── CorrelationIdMiddleware.cs
│       └── Services/
│           ├── ApiMetrics.cs
│           └── CorrelationContext.cs
├── tests/
├── docker-compose.yml
└── TodoApp.sln
```
