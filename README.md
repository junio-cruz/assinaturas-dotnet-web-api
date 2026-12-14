# Assinaturas API

API REST em .NET 10 para gerenciamento de assinaturas, desenvolvida em arquitetura em camadas (Domain, Application, Infrastructure, Api).

> **Nota sobre o idioma:** alguns nomes de classes, métodos e variáveis estão em **português** (ex.: `Assinatura`, `ListarAssinaturasUseCase`, `ExecutarAsync`, `AdicionarAsync`) para facilitar o entendimento do domínio. O restante segue as convenções em inglês do ecossistema .NET.

## Status do projeto

O projeto está **funcional**: build compila sem erros, todos os testes passam (unitários e de integração) e a aplicação sobe corretamente via `dotnet run` ou Docker.

## Estrutura da solução

```
src/
  Assinaturas.Domain/          # Entidades e interfaces de repositório (sem dependências)
  Assinaturas.Application/     # Casos de uso (use cases) e DTOs
  Assinaturas.Infrastructure/  # EF Core, repositórios concretos, migrations
  Assinaturas.Api/             # Endpoints HTTP (minimal APIs), Program.cs
tests/
  Assinaturas.UnitTests/
  Assinaturas.IntegrationTests/
```

## Como rodar

### Pré-requisitos

- .NET SDK 10
- (Opcional) Docker para rodar via container

### Com dotnet CLI

```bash
dotnet restore
dotnet run --project src/Assinaturas.Api
```

A API sobe em `http://localhost:5080` (HTTP) / `https://localhost:7151` (HTTPS), conforme `launchSettings.json`. As migrations do EF Core são aplicadas automaticamente na inicialização, e o banco SQLite é criado em `assinaturas.db` na raiz do projeto Api (ou no caminho de `ConnectionStrings:DefaultConnection`).

### Com Docker

```bash
docker compose up --build -d
```

A API fica disponível em `http://localhost:8081`.

### Verificar saúde

```bash
curl http://localhost:8081/health
```

## Endpoints

| Método | Rota | Descrição |
|--------|------|-----------|
| GET | `/health` | Health check |
| POST | `/assinaturas` | Cria uma assinatura |
| GET | `/assinaturas?page=1&pageSize=10&clienteId={guid}` | Lista assinaturas paginadas (filtro opcional por cliente) |
| DELETE | `/assinaturas/{id}/cancelar` | Cancela uma assinatura |

## Fluxo da requisição: Rota → UseCase → Repositório

Exemplo com `GET /assinaturas`:

1. **Rota (Api)** — `AssinaturasEndpoints.MapAssinaturasEndpoints` recebe a requisição, monta a query (`ListarAssinaturasQuery` com `page`, `pageSize`, `clienteId`) e injeta o use case via DI.
   <ref_file file="/home/junio-cruz/Documents/projects/assinaturas-api/src/Assinaturas.Api/Endpoints/AssinaturaEndpoints/AssinaturasEndpoints.cs" />

2. **UseCase (Application)** — `ListarAssinaturasUseCase.ExecutarAsync` valida/padroniza a paginação, chama o repositório e converte as entidades em DTOs (`AssinaturaResumoDto`), retornando `PaginatedResult<T>`.
   <ref_file file="/home/junio-cruz/Documents/projects/assinaturas-api/src/Assinaturas.Application/UseCases/ListarAssinatura/ListarAssinaturaUseCase.cs" />

3. **Repositório (Infrastructure)** — `EfAssinaturaRepository.ListarPaginadoAsync` implementa `IAssinaturaRepository` (definida no Domain) usando EF Core: aplica o filtro por `ClienteId`, conta o total e retorna a página ordenada por `DataInicioUtc`. Existe também `InMemoryAssinaturaRepository` para cenários sem banco.
   <ref_file file="/home/junio-cruz/Documents/projects/assinaturas-api/src/Assinaturas.Infrastructure/Repositories/EfAssinaturaRepository.cs" />

A injeção de dependência é registrada em `AddApplication()` (use cases) e `AddInfrastructure()` (DbContext + repositórios), chamadas no `Program.cs`.

## Testes

```bash
dotnet test
```

- **UnitTests**: testam os use cases com repositórios fake.
- **IntegrationTests**: sobem a API com `WebApplicationFactory` e testam os endpoints HTTP.
