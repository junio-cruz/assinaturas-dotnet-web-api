# HLD — Plataforma de Assinaturas & Cobrança

## 1. Visão geral

API REST em **.NET 10** para gerenciamento de clientes, planos, assinaturas e cobranças, com recebimento assíncrono de webhooks de pagamento. Arquitetura em camadas inspirada em Clean Architecture / Monólito Modular:

```
┌─────────────┐     ┌──────────────┐     ┌───────────────────┐     ┌────────────┐
│   Cliente   │────▶│  Assinaturas │────▶│  Application      │────▶│  Domain    │
│  (HTTP)     │     │  .Api        │     │  (Use Cases)      │     │ (Entidades │
└─────────────┘     └──────────────┘     └───────────────────┘     │  + Ports)  │
        │                                    │                     └────────────┘
        │ webhooks                            ▼                            ▲
        │                              ┌──────────────┐          ┌──────────────┐
        └─────────────────────────────▶│Infrastructure│◀─────────│ Repositórios │
                                       │ EF Core/Sqlite│          │ (EF + InMem) │
                                       └──────┬───────┘          └──────────────┘
                                              │
                                       Outbox (mesma transação)
                                              │
                                       ┌──────▼───────┐      ┌──────────────┐
                                       │ OutboxRelay  │─────▶│  RabbitMQ    │
                                       │ (Background) │      │  fila DLQ    │
                                       └──────────────┘      └──────┬───────┘
                                                                    │
                                       ┌──────────────┐             ▼
                                       │   Worker     │◀──── PagamentoEventConsumer
                                       │ (consumidor) │
                                       └──────────────┘
```

## 2. Componentes

| Camada | Projeto | Responsabilidade |
|--------|---------|------------------|
| Api | `Assinaturas.Api` | Endpoints HTTP (minimal APIs), contratos, exception handler |
| Application | `Assinaturas.Application` | Use cases, DTOs, paginação por cursor, abstrações de mensageria (`IEventPublisher`, `IOutboxStore`) |
| Domain | `Assinaturas.Domain` | Entidades, enums, interfaces de repositório, `CursorCodec` |
| Infrastructure | `Assinaturas.Infrastructure` | EF Core + SQLite, repositórios, Outbox, RabbitMQ, hosted services |

## 3. Decisões de alto nível

### 3.1 Monólito modular
Um único deployável com módulos bem separados por camada. O worker de consumo da fila roda como `BackgroundService` no mesmo processo — adequado ao estágio atual; a fronteira `IEventPublisher`/`IOutboxStore` permite extrair para um serviço separado sem mudar o domínio.

### 3.2 Transactional Outbox
Webhooks e eventos de domínio são persistidos **na mesma transação** do banco (tabela `outbox_messages`). Um relay em background publica no RabbitMQ e marca como enviado. Elimina o problema de "dual write" (banco + fila fora de transação). Ver `docs/adr/0001-transactional-outbox.md`.

### 3.3 Fila: RabbitMQ
Broker via Docker (`rabbitmq:3-management`), exchange `assinaturas.events` (direct), fila `pagamentos.eventos`, dead-letter exchange `assinaturas.dlx` e DLQ `pagamentos.eventos.dlq`. A interface `IEventPublisher` isola o broker — trocar por SQS exigiria apenas uma nova implementação.

### 3.4 Idempotência ponta a ponta
- **API**: header `Idempotency-Key` em `POST /assinaturas` e `POST /cobrancas`; chave persistida com índice único — reenvio retorna o recurso existente.
- **Webhook**: `idempotencyKey` obrigatória, índice único em `pagamento_eventos`; duplicado retorna `200 { status: "duplicado" }`.
- **Worker**: evento já `Processado` é ignorado; transições de `Cobranca` são tolerantes a reprocessamento.

### 3.5 Concorrência otimista
Coluna `Versao` (int) nas entidades mutáveis (`Assinatura`, `Cobranca`), configurada como concurrency token do EF Core — updates concorrentes geram `DbUpdateConcurrencyException`.

### 3.6 Paginação cursor-based
Listagens (`/assinaturas`, `/clientes`, `/planos`, `/cobrancas`) usam cursor opaco (Base64 de `chave|id`), ordenação `(chave, Id)` e `LIMIT pageSize+1` — sem OFFSET, estável sob inserções. Ver `docs/adr/0003-paginacao-cursor.md`.

## 4. Fluxos principais

### 4.1 Criação de assinatura
`POST /assinaturas` → `CriarAssinaturaUseCase` (valida plano ativo, idempotência) → `EfAssinaturaRepository` → SQLite.

### 4.2 Webhook de pagamento (assíncrono)
1. `POST /webhooks/pagamentos` → `ReceberWebhookPagamentoUseCase`
2. Dedupe por `idempotencyKey`; cria `PagamentoEvento` + `OutboxMessage` **na mesma transação** → `202 Accepted`
3. `OutboxRelayService` publica `{ eventoId }` na fila
4. `PagamentoEventConsumerService` consome, executa `ProcessarEventoPagamentoUseCase`
5. Use case aplica a transição na `Cobranca` (Paga/Recusada/Estornada) e marca o evento como processado
6. Falhas transitórias: retry com backoff exponencial (até 3 tentativas); esgotadas → `nack` → DLQ

## 5. Persistência

SQLite via EF Core. Migrations automáticas na subida (`ApplyMigrationsAsync`). Índices criados para os padrões de acesso reais (ver `docs/lld.md` para `EXPLAIN QUERY PLAN`).

## 6. Operação

- `dotnet run` — API em `http://localhost:5080`
- `docker compose up --build -d` — API em `:8081` + RabbitMQ (`:5672`, management `:15672`)
- `Messaging:Enabled=false` desativa relay/consumidor (testes, ambientes sem broker)
- Graceful shutdown: `CancellationToken` em todos os loops e handlers; `BackgroundService` para o consumo de forma limpa
