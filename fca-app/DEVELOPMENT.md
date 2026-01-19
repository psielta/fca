# Guia de Desenvolvimento

Este documento descreve como configurar o ambiente de desenvolvimento, compilar, testar e debugar o projeto TodoApp.

## Pré-requisitos

| Ferramenta | Versão | Download |
|------------|--------|----------|
| .NET SDK | 10.0+ | [dotnet.microsoft.com](https://dotnet.microsoft.com/download) |
| Docker Desktop | 4.0+ | [docker.com](https://www.docker.com/products/docker-desktop) |
| PostgreSQL | 16+ | Via Docker ou [postgresql.org](https://www.postgresql.org/download/) |
| IDE | - | Visual Studio 2022, VS Code ou Rider |

## Setup Inicial

### 1. Clonar o repositório

```bash
git clone <repository-url>
cd fca-app
```

### 2. Restaurar dependências

```bash
dotnet restore
```

### 3. Configurar o banco de dados

**Opção A: Docker (recomendado)**

```bash
# Subir apenas o PostgreSQL
docker-compose up -d db

# Ou subir a stack completa (inclui Seq, Prometheus, Grafana)
docker-compose up -d
```

**Opção B: PostgreSQL local**

Crie um banco chamado `todoapp` e atualize a connection string em `appsettings.Development.json`.

### 4. Aplicar migrations

```bash
dotnet ef database update --project src/TodoApp.Infrastructure --startup-project src/TodoApp.WebApi
```

## Build

### Compilar a solução

```bash
# Debug
dotnet build

# Release
dotnet build -c Release
```

### Compilar projeto específico

```bash
dotnet build src/TodoApp.WebApi
```

## Executar a API

### Via CLI

```bash
# Desenvolvimento (hot reload)
dotnet watch run --project src/TodoApp.WebApi

# Sem hot reload
dotnet run --project src/TodoApp.WebApi
```

### Via Docker

```bash
# Build e run
docker-compose up -d api

# Rebuild após mudanças
docker-compose up -d --build api
```

### Ver logs da API

```bash
# Últimas 50 linhas
docker-compose logs api --tail 50

# Acompanhar em tempo real (follow)
docker-compose logs api -f

# Acompanhar com limite de linhas iniciais
docker-compose logs api -f --tail 100

# Ver todos os logs desde o início
docker-compose logs api

# Ver logs de múltiplos serviços
docker-compose logs -f api db
```

> **Dica:** O Seq (http://localhost:8081) oferece uma interface web para busca e filtragem de logs com mais recursos.

### URLs

| Ambiente | URL |
|----------|-----|
| API (CLI) | http://localhost:5000 |
| API (Docker) | http://localhost:5000 |
| Swagger UI | http://localhost:5000/swagger |
| Health Check | http://localhost:5000/health |
| Métricas | http://localhost:5000/metrics |

## Testes

### Executar todos os testes

```bash
dotnet test
```

### Executar com cobertura

```bash
dotnet test --collect:"XPlat Code Coverage"
```

### Executar testes específicos

```bash
# Por projeto
dotnet test tests/TodoApp.Domain.Tests
dotnet test tests/TodoApp.Application.Tests
dotnet test tests/TodoApp.Infrastructure.Tests
dotnet test tests/TodoApp.WebApi.Tests
dotnet test tests/TodoApp.IntegrationTests

# Por nome/filtro
dotnet test --filter "FullyQualifiedName~CreateTodoList"
dotnet test --filter "ClassName=TodoListTests"

# Com verbosidade
dotnet test --verbosity normal
```

### Testes de integração

Os testes de integração usam [Testcontainers](https://dotnet.testcontainers.org/) para provisionar um PostgreSQL automaticamente.

```bash
# Requer Docker rodando
dotnet test tests/TodoApp.IntegrationTests
```

## Debug

### Visual Studio / Rider

1. Abra `TodoApp.sln`
2. Defina `TodoApp.WebApi` como projeto de inicialização
3. Pressione F5 para iniciar com debugger

### VS Code

1. Instale a extensão C# Dev Kit
2. Abra a pasta do projeto
3. Pressione F5 e selecione ".NET Core Launch (web)"

### Debug com Docker

```bash
# Adicione ao docker-compose.yml ou use docker-compose.override.yml
environment:
  - ASPNETCORE_ENVIRONMENT=Development
  - DOTNET_USE_POLLING_FILE_WATCHER=1
```

## Estrutura de Configuração

### Arquivos de configuração

| Arquivo | Uso |
|---------|-----|
| `appsettings.json` | Configuração base (produção) |
| `appsettings.Development.json` | Sobrescreve para desenvolvimento |
| `docker-compose.yml` | Variáveis de ambiente para Docker |

### Variáveis importantes

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=todoapp;Username=postgres;Password=postgres"
  },
  "JwtSettings": {
    "Secret": "YourSuperSecretKeyThatIsAtLeast32CharactersLong!",
    "Issuer": "TodoApp",
    "Audience": "TodoApp",
    "ExpirationMinutes": 60
  }
}
```

## Migrations (Entity Framework)

### Criar nova migration

```bash
dotnet ef migrations add <NomeDaMigration> \
  --project src/TodoApp.Infrastructure \
  --startup-project src/TodoApp.WebApi \
  --output-dir Data/Migrations
```

### Aplicar migrations

```bash
dotnet ef database update \
  --project src/TodoApp.Infrastructure \
  --startup-project src/TodoApp.WebApi
```

### Reverter migration

```bash
dotnet ef database update <MigrationAnterior> \
  --project src/TodoApp.Infrastructure \
  --startup-project src/TodoApp.WebApi
```

### Gerar script SQL

```bash
dotnet ef migrations script \
  --project src/TodoApp.Infrastructure \
  --startup-project src/TodoApp.WebApi \
  --output migrations.sql
```

## Ferramentas de Observabilidade

Quando executando via `docker-compose up -d`:

| Serviço | URL | Credenciais |
|---------|-----|-------------|
| Seq (Logs) | http://localhost:8081 | - |
| Prometheus (Métricas) | http://localhost:9090 | - |
| Grafana (Dashboards) | http://localhost:3000 | admin/admin |

## Convenções de Código

### Commits

Usamos [Conventional Commits](https://www.conventionalcommits.org/):

```
feat: adiciona endpoint de exportação
fix: corrige validação de email
test: adiciona testes para TodoListService
docs: atualiza README com instruções de deploy
refactor: extrai lógica de validação
chore: atualiza dependências
```

### Branches

```
main        → produção
develop     → desenvolvimento
feature/*   → novas funcionalidades
bugfix/*    → correções
hotfix/*    → correções urgentes em produção
```

## Troubleshooting

### Erro de conexão com banco

```bash
# Verificar se o container está rodando
docker-compose ps

# Verificar logs do PostgreSQL
docker-compose logs db

# Testar conexão
docker-compose exec db psql -U postgres -d todoapp -c "SELECT 1"
```

### Porta em uso

```bash
# Windows
netstat -ano | findstr :5000

# Linux/Mac
lsof -i :5000
```

### Limpar e rebuild

```bash
# Limpar artefatos
dotnet clean

# Limpar caches do NuGet
dotnet nuget locals all --clear

# Rebuild completo
dotnet restore && dotnet build
```

### Reset do banco de dados

```bash
# Via Docker
docker-compose down -v
docker-compose up -d db
dotnet ef database update --project src/TodoApp.Infrastructure --startup-project src/TodoApp.WebApi
```
