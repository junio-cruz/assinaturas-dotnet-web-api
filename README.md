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
| POST | `/auth/login-code` | Solicita código de acesso passwordless (evento `auth.login_code_requested`) |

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

> O código de login é emitido apenas no evento — não há endpoint de verificação/auth ainda. O `DELETE /cancelar` aceita `?motivo=` opcional e o acesso é considerado encerrado na data do cancelamento.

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
