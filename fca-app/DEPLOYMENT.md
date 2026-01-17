# Guia de Deployment

Este documento descreve a estratégia de CI/CD, configuração de ambientes, gerenciamento de secrets e infraestrutura do projeto TodoApp.

## Visão Geral da Arquitetura de Deploy

```
┌─────────────┐     ┌─────────────┐     ┌─────────────┐
│   GitHub    │────▶│   CI/CD     │────▶│   Cloud     │
│  (código)   │     │  Pipeline   │     │  Provider   │
└─────────────┘     └─────────────┘     └─────────────┘
                           │
                    ┌──────┴──────┐
                    ▼             ▼
              ┌──────────┐  ┌──────────┐
              │ Staging  │  │Production│
              └──────────┘  └──────────┘
```

## Ambientes

| Ambiente | Propósito | URL | Branch |
|----------|-----------|-----|--------|
| Development | Desenvolvimento local | localhost:5000 | feature/* |
| Staging | Testes de integração e QA | staging.exemplo.com | develop |
| Production | Ambiente produtivo | api.exemplo.com | main |

### Configuração por Ambiente

#### Development
```json
{
  "ASPNETCORE_ENVIRONMENT": "Development",
  "Serilog:MinimumLevel:Default": "Debug",
  "RateLimiting:EnableRateLimiting": false,
  "SecurityHeaders:EnableHsts": false
}
```

#### Staging
```json
{
  "ASPNETCORE_ENVIRONMENT": "Staging",
  "Serilog:MinimumLevel:Default": "Information",
  "RateLimiting:EnableRateLimiting": true,
  "SecurityHeaders:EnableHsts": true
}
```

#### Production
```json
{
  "ASPNETCORE_ENVIRONMENT": "Production",
  "Serilog:MinimumLevel:Default": "Warning",
  "RateLimiting:EnableRateLimiting": true,
  "SecurityHeaders:EnableHsts": true,
  "SecurityHeaders:HstsMaxAgeSeconds": 31536000
}
```

## CI/CD Pipeline

### GitHub Actions (Recomendado)

Crie `.github/workflows/ci-cd.yml`:

```yaml
name: CI/CD Pipeline

on:
  push:
    branches: [main, develop]
  pull_request:
    branches: [main, develop]

env:
  DOTNET_VERSION: '10.0.x'
  REGISTRY: ghcr.io
  IMAGE_NAME: ${{ github.repository }}

jobs:
  build-and-test:
    runs-on: ubuntu-latest

    services:
      postgres:
        image: postgres:16-alpine
        env:
          POSTGRES_USER: postgres
          POSTGRES_PASSWORD: postgres
          POSTGRES_DB: todoapp_test
        ports:
          - 5432:5432
        options: >-
          --health-cmd pg_isready
          --health-interval 10s
          --health-timeout 5s
          --health-retries 5

    steps:
      - uses: actions/checkout@v4

      - name: Setup .NET
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: ${{ env.DOTNET_VERSION }}

      - name: Restore dependencies
        run: dotnet restore

      - name: Build
        run: dotnet build --no-restore -c Release

      - name: Run unit tests
        run: dotnet test --no-build -c Release --filter "Category!=Integration"

      - name: Run integration tests
        run: dotnet test --no-build -c Release --filter "Category=Integration"
        env:
          ConnectionStrings__DefaultConnection: "Host=localhost;Port=5432;Database=todoapp_test;Username=postgres;Password=postgres"

  build-docker:
    needs: build-and-test
    runs-on: ubuntu-latest
    if: github.event_name == 'push'

    permissions:
      contents: read
      packages: write

    steps:
      - uses: actions/checkout@v4

      - name: Log in to Container Registry
        uses: docker/login-action@v3
        with:
          registry: ${{ env.REGISTRY }}
          username: ${{ github.actor }}
          password: ${{ secrets.GITHUB_TOKEN }}

      - name: Extract metadata
        id: meta
        uses: docker/metadata-action@v5
        with:
          images: ${{ env.REGISTRY }}/${{ env.IMAGE_NAME }}
          tags: |
            type=ref,event=branch
            type=sha,prefix=
            type=raw,value=latest,enable=${{ github.ref == 'refs/heads/main' }}

      - name: Build and push
        uses: docker/build-push-action@v5
        with:
          context: .
          file: src/TodoApp.WebApi/Dockerfile
          push: true
          tags: ${{ steps.meta.outputs.tags }}
          labels: ${{ steps.meta.outputs.labels }}

  deploy-staging:
    needs: build-docker
    runs-on: ubuntu-latest
    if: github.ref == 'refs/heads/develop'
    environment: staging

    steps:
      - name: Deploy to Staging
        run: |
          # Exemplo: kubectl, docker-compose, ou cloud CLI
          echo "Deploying to staging..."

  deploy-production:
    needs: build-docker
    runs-on: ubuntu-latest
    if: github.ref == 'refs/heads/main'
    environment: production

    steps:
      - name: Deploy to Production
        run: |
          echo "Deploying to production..."
```

### Azure DevOps (Alternativa)

Crie `azure-pipelines.yml`:

```yaml
trigger:
  branches:
    include:
      - main
      - develop

pool:
  vmImage: 'ubuntu-latest'

variables:
  buildConfiguration: 'Release'
  dotnetVersion: '10.0.x'

stages:
  - stage: Build
    jobs:
      - job: BuildAndTest
        steps:
          - task: UseDotNet@2
            inputs:
              version: $(dotnetVersion)

          - script: dotnet restore
            displayName: 'Restore'

          - script: dotnet build -c $(buildConfiguration) --no-restore
            displayName: 'Build'

          - script: dotnet test -c $(buildConfiguration) --no-build
            displayName: 'Test'

  - stage: DeployStaging
    condition: and(succeeded(), eq(variables['Build.SourceBranch'], 'refs/heads/develop'))
    jobs:
      - deployment: DeployStaging
        environment: 'staging'
        strategy:
          runOnce:
            deploy:
              steps:
                - script: echo "Deploy to staging"

  - stage: DeployProduction
    condition: and(succeeded(), eq(variables['Build.SourceBranch'], 'refs/heads/main'))
    jobs:
      - deployment: DeployProduction
        environment: 'production'
        strategy:
          runOnce:
            deploy:
              steps:
                - script: echo "Deploy to production"
```

## Gerenciamento de Secrets

### Secrets Necessários

| Secret | Descrição | Exemplo |
|--------|-----------|---------|
| `ConnectionStrings__DefaultConnection` | Connection string do PostgreSQL | `Host=...;Database=...` |
| `JwtSettings__Secret` | Chave de assinatura JWT (min 32 chars) | `YourSuperSecret...` |
| `Serilog__SeqUrl` | URL do servidor Seq | `https://seq.exemplo.com` |

### Configuração de Secrets

#### GitHub Actions

```bash
# Via CLI
gh secret set CONNECTION_STRING --body "Host=..."
gh secret set JWT_SECRET --body "YourSuperSecretKey..."

# Ou via UI: Settings → Secrets and variables → Actions
```

#### Azure Key Vault

```bash
# Criar Key Vault
az keyvault create --name todoapp-kv --resource-group todoapp-rg

# Adicionar secrets
az keyvault secret set --vault-name todoapp-kv --name "ConnectionString" --value "Host=..."
az keyvault secret set --vault-name todoapp-kv --name "JwtSecret" --value "..."

# Configurar acesso via Managed Identity
az keyvault set-policy --name todoapp-kv \
  --object-id <managed-identity-id> \
  --secret-permissions get list
```

#### AWS Secrets Manager

```bash
# Criar secret
aws secretsmanager create-secret \
  --name todoapp/production \
  --secret-string '{"ConnectionString":"Host=...","JwtSecret":"..."}'

# Atualizar
aws secretsmanager update-secret \
  --secret-id todoapp/production \
  --secret-string '{"ConnectionString":"Host=...","JwtSecret":"..."}'
```

### Injeção de Secrets no Container

```yaml
# docker-compose.production.yml
services:
  api:
    image: ghcr.io/seu-usuario/todoapp:latest
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - ConnectionStrings__DefaultConnection=${CONNECTION_STRING}
      - JwtSettings__Secret=${JWT_SECRET}
    secrets:
      - db_password
      - jwt_secret

secrets:
  db_password:
    external: true
  jwt_secret:
    external: true
```

## Infraestrutura

### Docker Compose (Desenvolvimento/Staging)

```bash
# Staging
docker-compose -f docker-compose.yml -f docker-compose.staging.yml up -d

# Production (não recomendado para produção real)
docker-compose -f docker-compose.yml -f docker-compose.production.yml up -d
```

### Kubernetes

#### Deployment

```yaml
# k8s/deployment.yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: todoapp-api
  labels:
    app: todoapp-api
spec:
  replicas: 3
  selector:
    matchLabels:
      app: todoapp-api
  template:
    metadata:
      labels:
        app: todoapp-api
    spec:
      containers:
        - name: api
          image: ghcr.io/seu-usuario/todoapp:latest
          ports:
            - containerPort: 8080
          env:
            - name: ASPNETCORE_ENVIRONMENT
              value: "Production"
            - name: ConnectionStrings__DefaultConnection
              valueFrom:
                secretKeyRef:
                  name: todoapp-secrets
                  key: connection-string
            - name: JwtSettings__Secret
              valueFrom:
                secretKeyRef:
                  name: todoapp-secrets
                  key: jwt-secret
          resources:
            requests:
              memory: "256Mi"
              cpu: "250m"
            limits:
              memory: "512Mi"
              cpu: "500m"
          livenessProbe:
            httpGet:
              path: /health
              port: 8080
            initialDelaySeconds: 10
            periodSeconds: 30
          readinessProbe:
            httpGet:
              path: /health
              port: 8080
            initialDelaySeconds: 5
            periodSeconds: 10
```

#### Service

```yaml
# k8s/service.yaml
apiVersion: v1
kind: Service
metadata:
  name: todoapp-api
spec:
  selector:
    app: todoapp-api
  ports:
    - port: 80
      targetPort: 8080
  type: ClusterIP
```

#### Ingress

```yaml
# k8s/ingress.yaml
apiVersion: networking.k8s.io/v1
kind: Ingress
metadata:
  name: todoapp-ingress
  annotations:
    nginx.ingress.kubernetes.io/ssl-redirect: "true"
    cert-manager.io/cluster-issuer: "letsencrypt-prod"
spec:
  ingressClassName: nginx
  tls:
    - hosts:
        - api.exemplo.com
      secretName: todoapp-tls
  rules:
    - host: api.exemplo.com
      http:
        paths:
          - path: /
            pathType: Prefix
            backend:
              service:
                name: todoapp-api
                port:
                  number: 80
```

### Terraform (IaC)

```hcl
# terraform/main.tf

# Azure Example
resource "azurerm_resource_group" "main" {
  name     = "todoapp-rg"
  location = "East US"
}

resource "azurerm_container_registry" "main" {
  name                = "todoappcr"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
  sku                 = "Standard"
  admin_enabled       = true
}

resource "azurerm_postgresql_flexible_server" "main" {
  name                   = "todoapp-db"
  resource_group_name    = azurerm_resource_group.main.name
  location               = azurerm_resource_group.main.location
  version                = "16"
  administrator_login    = "postgres"
  administrator_password = var.db_password
  storage_mb             = 32768
  sku_name               = "B_Standard_B1ms"
}

resource "azurerm_container_app" "main" {
  name                         = "todoapp-api"
  container_app_environment_id = azurerm_container_app_environment.main.id
  resource_group_name          = azurerm_resource_group.main.name
  revision_mode                = "Single"

  template {
    container {
      name   = "api"
      image  = "${azurerm_container_registry.main.login_server}/todoapp:latest"
      cpu    = 0.5
      memory = "1Gi"

      env {
        name  = "ASPNETCORE_ENVIRONMENT"
        value = "Production"
      }

      env {
        name        = "ConnectionStrings__DefaultConnection"
        secret_name = "connection-string"
      }
    }
  }
}
```

## Monitoramento em Produção

### Health Checks

```bash
# Endpoint de health
curl https://api.exemplo.com/health

# Resposta esperada
{
  "status": "Healthy",
  "results": {
    "database": { "status": "Healthy" },
    "self": { "status": "Healthy" }
  }
}
```

### Métricas (Prometheus)

```bash
# Endpoint de métricas
curl https://api.exemplo.com/metrics
```

### Logs (Seq/ELK)

Configurar sink de logs para produção:

```json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Warning",
      "Override": {
        "Microsoft.AspNetCore": "Warning",
        "TodoApp": "Information"
      }
    },
    "WriteTo": [
      {
        "Name": "Seq",
        "Args": {
          "serverUrl": "https://seq.exemplo.com",
          "apiKey": "${SEQ_API_KEY}"
        }
      }
    ]
  }
}
```

## Rollback

### Docker/Kubernetes

```bash
# Ver histórico de revisões
kubectl rollout history deployment/todoapp-api

# Rollback para revisão anterior
kubectl rollout undo deployment/todoapp-api

# Rollback para revisão específica
kubectl rollout undo deployment/todoapp-api --to-revision=2
```

### Database

```bash
# Reverter migration
dotnet ef database update <MigrationAnterior> \
  --project src/TodoApp.Infrastructure \
  --startup-project src/TodoApp.WebApi \
  --connection "Host=prod-db;..."
```

## Checklist de Deploy

### Pré-deploy

- [ ] Todos os testes passando
- [ ] Code review aprovado
- [ ] Migrations testadas em staging
- [ ] Secrets configurados
- [ ] Documentação atualizada

### Deploy

- [ ] Backup do banco de dados
- [ ] Aplicar migrations
- [ ] Deploy da nova versão
- [ ] Verificar health checks
- [ ] Verificar logs

### Pós-deploy

- [ ] Smoke tests manuais
- [ ] Monitorar métricas por 15min
- [ ] Verificar alertas
- [ ] Comunicar stakeholders
