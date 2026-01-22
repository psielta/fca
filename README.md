<p align="center">
  <img src="fca-front/public/logo.svg" alt="FCA Logo" width="120" />
</p>

<h1 align="center">FCA - Full-Stack Todo App with Real-Time Sync</h1>

<p align="center">
  Sistema completo de gerenciamento de tarefas com <strong>sincronizacao em tempo real via Kafka/Redpanda</strong>, demonstrando arquitetura moderna para aplicacoes com suporte offline (Desktop) e online (Web).
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-10.0-512BD4?style=flat&logo=dotnet" alt=".NET 10" />
  <img src="https://img.shields.io/badge/MAUI-10.0-512BD4?style=flat&logo=dotnet" alt=".NET MAUI" />
  <img src="https://img.shields.io/badge/React-19-61DAFB?style=flat&logo=react" alt="React 19" />
  <img src="https://img.shields.io/badge/TypeScript-5.9-3178C6?style=flat&logo=typescript" alt="TypeScript" />
  <img src="https://img.shields.io/badge/Kafka-Redpanda-E32529?style=flat&logo=apachekafka" alt="Kafka/Redpanda" />
  <img src="https://img.shields.io/badge/PostgreSQL-16-4169E1?style=flat&logo=postgresql" alt="PostgreSQL" />
</p>

## Sobre o Projeto

**FCA** e uma solucao completa que demonstra como modernizar stacks tradicionalmente usadas em sistemas ERP/PDV (Windows Forms, Delphi) utilizando tecnologias atuais com suporte a **sincronizacao em tempo real** e **funcionamento offline**.

### Motivacao

Em sistemas ERP tradicionais, a comunicacao entre o aplicativo de retaguarda (servidor) e o PDV (ponto de venda) geralmente e feita via **polling**, que:
- Sobrecarrega o servidor com requisicoes constantes
- Nao oferece atualizacoes em tempo real
- Cria latencia perceptivel na experiencia do usuario

Este projeto demonstra uma arquitetura moderna onde:
- **Kafka/Redpanda** fornece comunicacao em tempo real bidirecionalmente
- O **app desktop** funciona completamente **offline** com SQLite
- A **sincronizacao** acontece automaticamente quando a conexao e restabelecida
- Apenas um **polling inicial** e necessario no login para sincronizacao inicial

### Arquitetura de Sincronizacao

```
┌─────────────────────────────────────────────────────────────────────────┐
│                         SERVIDOR (Retaguarda)                           │
│  ┌──────────────┐      ┌─────────────┐      ┌─────────────────────┐    │
│  │   Backend    │◄────►│  PostgreSQL │      │   Kafka/Redpanda    │    │
│  │  (.NET 10)   │      └─────────────┘      │                     │    │
│  └──────┬───────┘                           │  ┌───────────────┐  │    │
│         │                                   │  │ server-events │──┼────┼──► Eventos para clientes
│         │ Publica eventos                   │  │    (topic)    │  │    │
│         └──────────────────────────────────►│  └───────────────┘  │    │
│                                             │                     │    │
│         ┌──────────────────────────────────►│  ┌───────────────┐  │    │
│         │ Consome eventos                   │  │ client-events │◄─┼────┼─── Eventos dos clientes
│         │                                   │  │    (topic)    │  │    │
│  ┌──────┴───────┐                           │  └───────────────┘  │    │
│  │   Backend    │                           └─────────────────────┘    │
│  │  (consumer)  │                                                      │
│  └──────────────┘                                                      │
└─────────────────────────────────────────────────────────────────────────┘
                                      │
                                      │ Internet (tempo real)
                                      │
┌─────────────────────────────────────┴───────────────────────────────────┐
│                         CLIENTES (PDV/Desktop)                          │
│  ┌──────────────┐      ┌─────────────┐      ┌─────────────────────┐    │
│  │ Desktop App  │◄────►│   SQLite    │      │   Kafka Consumer    │    │
│  │   (.MAUI)    │      │  (offline)  │      │   & Producer        │    │
│  └──────────────┘      └─────────────┘      └─────────────────────┘    │
│                                                                         │
│  - Funciona 100% offline                                                │
│  - Sincroniza automaticamente ao reconectar                             │
│  - Outbox pattern para garantia de entrega                              │
└─────────────────────────────────────────────────────────────────────────┘
```

### Fluxo de Sincronizacao

1. **Login**: Polling unico para sincronizacao inicial de dados
2. **Online**: Kafka consome/produz eventos em tempo real
3. **Offline**: Operacoes salvas no SQLite + Outbox pattern
4. **Reconexao**: Outbox relay envia eventos pendentes automaticamente

## Estrutura do Projeto

```
FCA/
├── fca-app/              # Backend API (.NET 10 + Clean Architecture)
├── fca-desktop-app/      # App Desktop (.NET MAUI + SQLite + Kafka)
└── fca-front/            # Frontend Web (React 19 + TypeScript + Redux)
```

## Stack Tecnologica

### Backend (fca-app)

| Tecnologia | Versao | Descricao |
|------------|--------|-----------|
| .NET | 10.0 | Framework principal |
| ASP.NET Core | 10.0 | Web API com Clean Architecture |
| Entity Framework Core | 10.0 | ORM com PostgreSQL |
| MediatR | 12.x | CQRS pattern |
| Confluent.Kafka | 2.6.x | Producer de eventos |
| ASP.NET Core Identity | 10.0 | Autenticacao JWT |
| FluentValidation | 11.x | Validacao |
| OpenTelemetry | 1.x | Observabilidade |

### Desktop (fca-desktop-app)

| Tecnologia | Versao | Descricao |
|------------|--------|-----------|
| .NET MAUI | 10.0 | UI multiplataforma |
| SQLite | - | Banco local offline |
| Confluent.Kafka | 2.6.1 | Consumer/Producer de eventos |
| CommunityToolkit.Mvvm | 8.4.0 | MVVM com source generators |
| Serilog | 4.2.0 | Logging estruturado |

### Frontend (fca-front)

| Tecnologia | Versao | Descricao |
|------------|--------|-----------|
| React | 19.2.0 | UI library |
| TypeScript | 5.9.3 | Tipagem estatica |
| Vite | 7.2.4 | Build tool |
| Redux Toolkit | 2.5.0 | State management |
| Redux Observable | 3.0.0 | Side effects com RxJS |
| PrimeReact | 10.8.5 | Componentes UI |
| React Hook Form | 7.54.2 | Formularios |
| Zod | 3.24.1 | Validacao de schemas |

## Funcionalidades

### Backend
- Autenticacao JWT com Identity Framework
- Multi-tenancy com isolamento de dados
- CRUD completo de Todos (listas e itens)
- Eventos publicados via Kafka para sincronizacao
- API versionada com documentacao OpenAPI
- Observabilidade (Serilog, Prometheus, Grafana)

### Desktop (Offline-First)
- Login com sincronizacao inicial
- CRUD de Todos com persistencia local (SQLite)
- Consumo de eventos Kafka em tempo real
- Outbox pattern para eventos pendentes
- Sincronizacao automatica ao reconectar
- Interface nativa Windows/macOS/Android/iOS

### Frontend (Web)
- Login e registro de usuarios
- Gerenciamento de usuarios (admin)
- CRUD de Todos com interface responsiva
- Theme toggle (light/dark/auto)
- Cliente API gerado via NSwag

## Quick Start

### Pre-requisitos

- Docker Desktop
- .NET SDK 10
- Node.js 20+

### 1. Infraestrutura

```bash
cd fca-app
docker compose up -d
```

Isso inicia: PostgreSQL, Kafka/Redpanda, Seq, Grafana, Prometheus

### 2. Backend

```bash
cd fca-app

# Aplicar migrations
dotnet ef database update --project src/TodoApp.Infrastructure --startup-project src/TodoApp.WebApi

# Iniciar API
dotnet run --project src/TodoApp.WebApi
```

### 3. Frontend

```bash
cd fca-front

npm install
npm run dev
```

### 4. Desktop (Opcional)

```bash
cd fca-desktop-app/FCA_MauiApp/FCA_MauiApp

# Windows
dotnet run -f net10.0-windows10.0.19041.0
```

### Acessos

| Servico | URL |
|---------|-----|
| Frontend | http://localhost:5173 |
| API | http://localhost:5000 |
| Swagger | http://localhost:5000/swagger |
| Seq (Logs) | http://localhost:5580 |
| Grafana | http://localhost:3000 |
| Redpanda Console | http://localhost:8080 |

### Usuario Padrao

- **Email**: `admin@email.com`
- **Senha**: `Admin@123`

## Documentacao Detalhada

| Projeto | Conteudo |
|---------|----------|
| [Backend](fca-app/README.md) | Arquitetura, endpoints, eventos, testes |
| [Desktop](fca-desktop-app/README.md) | Setup, sincronizacao offline, Kafka |
| [Frontend](fca-front/README.md) | Estrutura, componentes, state management |

## Padroes de Desenvolvimento

### Commits

O projeto usa [Conventional Commits](https://www.conventionalcommits.org/):

```
feat(backend): add Kafka producer for todo events
fix(desktop): resolve offline sync issue
docs: update README with architecture diagram
```

### Arquitetura

- **Backend**: Clean Architecture + CQRS + Domain Events
- **Desktop**: MVVM + Repository + Outbox Pattern
- **Frontend**: Feature-based + Redux Observable

## Roadmap

### Concluido

- [x] Backend com Clean Architecture e CQRS
- [x] Autenticacao JWT com multi-tenancy
- [x] Integracao Kafka para eventos de dominio
- [x] App desktop MAUI com funcionamento offline
- [x] Sincronizacao bidirecional via Kafka
- [x] Outbox pattern para garantia de entrega
- [x] Frontend React com Redux e PrimeReact
- [x] Observabilidade (Serilog, Prometheus, Grafana)
- [x] Testes unitarios e de integracao

### Proximos Passos

- [ ] Notificacoes push no desktop
- [ ] Resolucao de conflitos avancada
- [ ] Compressao de eventos
- [ ] Suporte a anexos

## Licenca

MIT License

## Autor

Mateus Salgueiro
- GitHub: [@psielta](https://github.com/psielta)
- LinkedIn: [Mateus Salgueiro](https://www.linkedin.com/in/mateus-salgueiro-525717205/)

---

*Desenvolvido como demonstracao de arquitetura moderna para sistemas ERP/PDV com suporte offline e sincronizacao em tempo real.*
