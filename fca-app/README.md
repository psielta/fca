# TodoApp - Backend API

API RESTful para gerenciamento de tarefas construída com .NET 10, seguindo os princípios de Clean Architecture e CQRS.

## Sumário

- [Tecnologias](#tecnologias)
- [Arquitetura](#arquitetura)
- [Estrutura do Projeto](#estrutura-do-projeto)
- [Configuração e Execução](#configuração-e-execução)
- [Observabilidade](#observabilidade)
- [Autenticação](#autenticação)
- [Endpoints da API](#endpoints-da-api)
- [Banco de Dados](#banco-de-dados)
- [Testes](#testes)
- [Docker](#docker)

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
| Swashbuckle | 7.x | Documentação OpenAPI/Swagger |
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
│       ├── Controllers/
│       │   ├── AuthController.cs          # Login/Register
│       │   ├── TodoListsController.cs     # CRUD de listas
│       │   └── TodoItemsController.cs     # CRUD de tarefas
│       ├── Filters/
│       │   └── ApiExceptionFilterAttribute.cs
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
curl -H "X-Correlation-Id: meu-teste-123" http://localhost:5000/api/todolists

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
- `Elapsed` - Tempo de processamento
- `UserAgent` - Cliente que fez a requisição
- `MachineName` - Servidor que processou
- `ThreadId` - Thread de processamento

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

## Autenticação

A API utiliza **JWT Bearer Tokens** para autenticação.

### Fluxo de Autenticação

```
┌─────────┐          ┌─────────┐          ┌──────────┐
│ Cliente │          │   API   │          │ Database │
└────┬────┘          └────┬────┘          └────┬─────┘
     │                    │                    │
     │ POST /api/auth/register                 │
     │ {email, password, fullName}             │
     │───────────────────>│                    │
     │                    │ Criar usuário      │
     │                    │───────────────────>│
     │                    │<───────────────────│
     │                    │                    │
     │    {token, email, fullName, expiresAt}  │
     │<───────────────────│                    │
     │                    │                    │
     │ GET /api/todolists                      │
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
    "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier": "user-guid",
    "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress": "user@example.com",
    "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name": "User Name",
    "jti": "unique-token-id",
    "exp": 1234567890,
    "iss": "TodoApp",
    "aud": "TodoApp"
  }
}
```

### Exemplo de Uso

```bash
# 1. Registrar usuário
curl -X POST http://localhost:5000/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"email":"user@example.com","password":"Test@123456","fullName":"John Doe"}'

# Resposta:
# {"token":"eyJhbG...","email":"user@example.com","fullName":"John Doe","expiresAt":"..."}

# 2. Usar token em requisições autenticadas
curl http://localhost:5000/api/todolists \
  -H "Authorization: Bearer eyJhbG..."
```

---

## Endpoints da API

### Auth Controller

| Método | Endpoint | Descrição | Auth |
|--------|----------|-----------|------|
| POST | `/api/auth/register` | Registrar novo usuário | Não |
| POST | `/api/auth/login` | Autenticar usuário | Não |

#### POST /api/auth/register

**Request:**
```json
{
  "email": "string (required, valid email)",
  "password": "string (required, min 8 chars, uppercase, lowercase, digit)",
  "fullName": "string (required)"
}
```

**Response (200 OK):**
```json
{
  "token": "string (JWT token)",
  "email": "string",
  "fullName": "string",
  "expiresAt": "datetime"
}
```

**Erros:**
- `400 Bad Request` - Email já em uso ou validação falhou

#### POST /api/auth/login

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
  "expiresAt": "datetime"
}
```

**Erros:**
- `401 Unauthorized` - Credenciais inválidas

---

### TodoLists Controller

| Método | Endpoint | Descrição | Auth |
|--------|----------|-----------|------|
| GET | `/api/todolists` | Listar todas as listas do usuário | Sim |
| GET | `/api/todolists/{id}` | Obter lista por ID | Sim |
| POST | `/api/todolists` | Criar nova lista | Sim |
| PUT | `/api/todolists/{id}` | Atualizar lista | Sim |
| DELETE | `/api/todolists/{id}` | Excluir lista | Sim |

#### GET /api/todolists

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

#### GET /api/todolists/{id}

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

#### POST /api/todolists

**Request:**
```json
{
  "title": "string (required)",
  "description": "string | null"
}
```

**Response (201 Created):**
```json
"guid (ID da lista criada)"
```

**Headers:**
- `Location: /api/todolists/{id}`

#### PUT /api/todolists/{id}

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

#### DELETE /api/todolists/{id}

**Response:** `204 No Content`

**Erros:**
- `404 Not Found` - Lista não encontrada

---

### TodoItems Controller

| Método | Endpoint | Descrição | Auth |
|--------|----------|-----------|------|
| GET | `/api/todoitems` | Listar tarefas de uma lista | Sim |
| GET | `/api/todoitems/{id}` | Obter tarefa por ID | Sim |
| POST | `/api/todoitems` | Criar nova tarefa | Sim |
| PUT | `/api/todoitems/{id}` | Atualizar tarefa | Sim |
| PATCH | `/api/todoitems/{id}/complete` | Marcar como concluída | Sim |
| DELETE | `/api/todoitems/{id}` | Excluir tarefa | Sim |

#### GET /api/todoitems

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

#### POST /api/todoitems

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
"guid (ID da tarefa criada)"
```

#### PATCH /api/todoitems/{id}/complete

**Response:** `204 No Content`

Marca a tarefa como concluída e registra `completedAt`.

---

## Banco de Dados

### Modelo de Dados

```
┌─────────────────────────────────┐
│          AspNetUsers            │
├─────────────────────────────────┤
│ Id (PK)                         │
│ UserName                        │
│ Email                           │
│ FullName                        │
│ PasswordHash                    │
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
│ created_at (timestamp)          │
│ created_by (varchar, nullable)  │
│ updated_at (timestamp, nullable)│
│ updated_by (varchar, nullable)  │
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
│ created_at (timestamp)          │
│ created_by (varchar, nullable)  │
│ updated_at (timestamp, nullable)│
│ updated_by (varchar, nullable)  │
└─────────────────────────────────┘
```

### Convenções

- **Nomenclatura**: snake_case para tabelas e colunas
- **Primary Keys**: UUID/GUID gerados pelo banco
- **Audit Fields**: `created_at`, `created_by`, `updated_at`, `updated_by`
- **Soft Delete**: Não implementado (hard delete)
- **Índices**: Criados automaticamente para FKs e campos de busca frequente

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
| TodoApp.Domain.Tests | Unit | 22 | Testes de entidades e regras de domínio |
| TodoApp.Application.Tests | Unit | 1 | Testes de handlers e validators |
| TodoApp.Infrastructure.Tests | Unit | 1 | Testes de serviços de infraestrutura |
| TodoApp.IntegrationTests | Integration | 65 | Testes E2E com banco real |
| **Total** | - | **89** | - |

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
        var response = await client.PostAsJsonAsync("/api/todolists", command);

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

## Licença

Este projeto é privado e de uso interno.

---

## Contato

Para dúvidas ou sugestões, entre em contato com a equipe de desenvolvimento.
