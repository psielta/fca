# FCA Frontend

Frontend React com TypeScript e Vite.

## Tech Stack

### Core

| Biblioteca | Versão | Descrição |
|------------|--------|-----------|
| [React](https://react.dev/) | ^19.2.0 | Biblioteca para construção de interfaces de usuário |
| [TypeScript](https://www.typescriptlang.org/) | ~5.9.3 | Superset JavaScript com tipagem estática |
| [Vite](https://vite.dev/) | ^7.2.4 | Build tool e dev server ultra-rápido |

### UI Components

| Biblioteca | Versão | Descrição |
|------------|--------|-----------|
| [PrimeReact](https://primereact.org/) | ^10.8.5 | Biblioteca de componentes UI rica e customizável |
| [PrimeIcons](https://primereact.org/icons/) | ^7.0.0 | Conjunto de ícones do PrimeReact |
| [PrimeFlex](https://primeflex.org/) | ^3.3.1 | Utilitários CSS para layout (flexbox, grid, spacing) |

### State Management

| Biblioteca | Versão | Descrição |
|------------|--------|-----------|
| [Redux Toolkit](https://redux-toolkit.js.org/) | ^2.5.0 | Toolkit oficial do Redux para gerenciamento de estado |
| [React Redux](https://react-redux.js.org/) | ^9.2.0 | Bindings oficiais do Redux para React |
| [Redux Observable](https://redux-observable.js.org/) | ^3.0.0-rc.2 | Middleware RxJS para side effects no Redux |
| [Redux Saga](https://redux-saga.js.org/) | ^1.3.0 | Middleware para side effects usando generators |
| [RxJS](https://rxjs.dev/) | ^7.8.1 | Biblioteca para programação reativa com Observables |
| [Typesafe Actions](https://github.com/piotrwitek/typesafe-actions) | ^5.1.0 | Helpers para criar actions Redux type-safe |

### Routing

| Biblioteca | Versão | Descrição |
|------------|--------|-----------|
| [React Router DOM](https://reactrouter.com/) | ^7.1.1 | Roteamento declarativo para aplicações React SPA |

### Forms & Validation

| Biblioteca | Versão | Descrição |
|------------|--------|-----------|
| [React Hook Form](https://react-hook-form.com/) | ^7.54.2 | Gerenciamento de formulários performático com hooks |
| [Zod](https://zod.dev/) | ^3.24.1 | Validação de schemas com inferência TypeScript |
| [@hookform/resolvers](https://github.com/react-hook-form/resolvers) | ^3.9.1 | Integração entre React Hook Form e Zod |

### HTTP Client

| Biblioteca | Versão | Descrição |
|------------|--------|-----------|
| [Axios](https://axios-http.com/) | ^1.7.9 | Cliente HTTP baseado em Promises |

### Code Generation

| Biblioteca | Versão | Descrição |
|------------|--------|-----------|
| [NSwag](https://github.com/RicoSuter/NSwag) | ^14.2.0 | Gerador de cliente TypeScript a partir de OpenAPI/Swagger |

## Scripts

```bash
# Desenvolvimento
npm run dev

# Build de produção
npm run build

# Preview do build
npm run preview

# Linting
npm run lint

# Gerar cliente da API (requer backend rodando)
npm run generate-api
```

## Estrutura do Projeto

```
src/
├── features/          # Features da aplicação (slices, epics, componentes)
│   └── example/       # Exemplo de feature
├── hooks/             # Custom hooks
├── routes/            # Configuração de rotas
├── services/          # Serviços e API clients
│   └── api/           # Cliente HTTP e API gerada pelo NSwag
└── store/             # Configuração do Redux store
```

## Configuração da API

Para gerar o cliente TypeScript da API:

1. Inicie o backend em `http://localhost:5000`
2. Execute `npm run generate-api`
3. O cliente será gerado em `src/services/api/generated.ts`
