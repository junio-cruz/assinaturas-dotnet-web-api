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
  Notifications.Worker/        # Worker de notificações (consome eventos → envia e-mail via SMTP/Mailpit)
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
| POST | `/clientes` | Cria um cliente |
| GET | `/clientes?limit=20&cursor=` | Lista clientes (paginação cursor) |
| GET | `/planos?limit=20&cursor=&nome=&ativo=` | Lista planos (somente leitura, filtros) |
| POST | `/assinaturas` | Cria uma assinatura (`Idempotency-Key` opcional) |
| GET | `/assinaturas?limit=20&cursor=&clienteId=` | Lista assinaturas (paginação cursor) |
| DELETE | `/assinaturas/{id}/cancelar?motivo=` | Cancela uma assinatura (motivo opcional) |
| POST | `/cobrancas` | Gera cobrança para assinatura (`Idempotency-Key`) |
| GET | `/cobrancas?limit=20&cursor=&status=&assinaturaId=` | Lista cobranças (paginação cursor + filtros) |
| POST | `/webhooks/pagamentos` | Recebe webhook de pagamento (assíncrono via fila) |
| POST | `/auth/register` | Cria conta de cliente (`role=Customer`) — público (`201`) |
| POST | `/auth/request-code` | Envia código de acesso passwordless por e-mail (`202`) |
| POST | `/auth/verify-code` | Valida código e emite JWT (`200`, inclui `role` e `customerId`) |
| POST | `/auth/logout` | Revoga a sessão (requer `Authorization: Bearer`) (`204`) |
| GET | `/me/assinatura` | Assinatura atual do cliente do token (`CustomerOnly`) |
| POST | `/me/assinatura` | Cria assinatura do cliente do token + 1ª cobrança (`Idempotency-Key`) |
| POST | `/me/assinatura/cancel` | Cancela a assinatura ativa do cliente (`204`) |
| GET | `/me/planos` | Planos ativos (catálogo do cliente) |
| GET | `/me/cobrancas` | Cobranças do cliente do token (cursor + `status`) |
| POST | `/me/cobrancas/{id}/pagar` | Simula pagamento da fatura (emite `payment.succeeded`) |

> `/clientes`, `/planos`, `/assinaturas` e `/cobrancas` exigem `Authorization: Bearer <jwt>` com claim `role=Admin` (**policy `AdminOnly`**). As rotas `/me/*` exigem `role=Customer` (**policy `CustomerOnly`**) e derivam o `customerId` **sempre do token** — nunca de parâmetros do request (proteção contra IDOR/BOLA). Admin seed: `admin@local.dev` (configurável via `Auth:AdminEmail`).

## Autenticação e autorização (RBAC + passwordless)

Dois perfis de usuário (`usuarios.Role`): **Admin** (opera o painel global e o agente) e **Customer** (portal `/me/*`). O `customerId` do JWT vem de `Usuario.ClienteId` — o cliente nunca informa IDs de recursos.

1. `POST /auth/register { "nome", "email" }` — cria `Cliente` + `Usuario(role=Customer)` → `201` (público).
2. `POST /auth/request-code { "email" }` — valida o e-mail, persiste um `DesafioLogin` (código de 6 dígitos armazenado como **hash SHA-256**, validade de 10 min, máx. 5 tentativas) e dispara o evento `auth.login_code_requested` via outbox → `Notifications.Worker` envia o e-mail pelo Mailpit. Desafios anteriores do mesmo e-mail são revogados.
3. `POST /auth/verify-code { "email", "codigo" }` — confere hash, expiração e tentativas; exige `Usuario` cadastrado; cria `SessaoAuth` (7 dias) e retorna um **JWT** com `sub` (= `usuarioId`), `email`, `sid`, `jti`, `role` e `customerId` (quando Customer) → `200`.
4. `POST /auth/logout` — revoga a sessão identificada pelo claim `sid` → `204`.

**Validação do token:** JwtBearer (HMAC-SHA256, chave em `Jwt:Key` — valor de dev commitado, **troque em produção** via user-secrets/env). Além da assinatura/expiração, `OnTokenValidated` consulta `sessoes_auth` e rejeita sessões revogadas/expiradas — ou seja, o logout invalida o JWT na hora.

**CORS:** política `painel` liberada para `http://localhost:3000`/`127.0.0.1:3000` (necessária para o painel chamar a API cross-origin com o header `Authorization`).

## Webhooks de pagamento

`POST /webhooks/pagamentos` recebe `{ idempotencyKey, tipoEvento, cobrancaId, payload }` onde `tipoEvento` é `Aprovado`, `Recusado` ou `Estornado`. O evento é persistido e enfileirado via **Transactional Outbox** → RabbitMQ → worker que atualiza a cobrança. Duplicados retornam `200 { status: "duplicado" }`.

## Mensageria (Fase 2)

- **RabbitMQ** via `docker-compose` (`rabbitmq:3-management`, exchange `assinaturas.events` direct)
- **Outbox**: `outbox_messages` gravada na mesma transação do evento; `OutboxRelayService` publica com retry/backoff
- **Worker de pagamentos**: `PagamentoEventConsumerService` consome `pagamentos.eventos`, processa com retry (3x backoff) e envia falhas permanentes à DLQ
- `Messaging:Enabled=false` desativa relay/consumer (usado nos testes)

### Notifications.Worker (motor de notificações)

Projeto executável separado na mesma solution. Consome a fila `notificacoes.eventos` e dispara e-mails via SMTP (**Mailpit** em dev local — UI em `http://localhost:8025`, SMTP em `localhost:1025`).

Eventos consumidos (publicados pela API via outbox):

| Evento | E-mail |
|--------|--------|
| `auth.login_code_requested` | Código de acesso passwordless (10 min de validade) |
| `subscription.created` | Boas-vindas com plano, valor e próxima cobrança |
| `subscription.canceled` | Confirmação de cancelamento (motivo + acesso até) |
| `payment.succeeded` | Recibo/comprovante de pagamento |
| `payment.failed` | Aviso de pagamento recusado (webhook `Recusado`) |
| `payment.refunded` | Confirmação de estorno (admin `/estornar` ou webhook `Estornado`) |

Confiabilidade do consumo:

- **Idempotência**: tabela `processed_notifications` (SQLite, volume `notificacoes_data`) deduplica por `eventoId`
- **Retry**: 3 tentativas com backoff exponencial por mensagem; SMTP indisponível gera retentativa
- **DLQ**: falhas permanentes e mensagens inválidas vão para `notificacoes.eventos.dlq` (DLX `notificacoes.dlx`)
- **Graceful shutdown**: `CancellationToken` em todo o pipeline

```bash
docker compose up -d        # sobe api + worker + rabbitmq + mailpit
# ou localmente:
dotnet run --project src/Notifications.Worker
```

> O e-mail de login é enviado pelo worker; a verificação do código acontece na API (`/auth/verify-code`). O `DELETE /cancelar` aceita `?motivo=` opcional e o acesso é considerado encerrado na data do cancelamento. Toda assinatura criada — admin ou portal do cliente — já nasce com a **primeira cobrança** (vencimento = início + 1 mês, na mesma transação).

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
