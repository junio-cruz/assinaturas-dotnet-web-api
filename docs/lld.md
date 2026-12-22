# LLD — Plataforma de Assinaturas & Cobrança

Documento de baixo nível: modelo de dados, índices, paginação, mensageria e evidências de performance (`EXPLAIN QUERY PLAN`).

## 1. Modelo de dados

### `clientes`
| Coluna | Tipo | Notas |
|--------|------|-------|
| Id | TEXT (PK) | Guid |
| Nome | TEXT(200) | obrigatório |
| Email | TEXT(256) | obrigatório, **UNIQUE** |
| Documento | TEXT(20) | opcional |
| DataCadastroUtc | TEXT | cursor de paginação |

Índices: `IX_clientes_Email` (unique), `IX_clientes_DataCadastroUtc`.

### `planos`
| Coluna | Tipo | Notas |
|--------|------|-------|
| Id | TEXT (PK) | Guid |
| Nome | TEXT(120) | obrigatório |
| PrecoMensal | NUMERIC(10,2) | |
| Ativo | INTEGER | |

Seed: `Pro Mensal` (199,90).

### `assinaturas`
| Coluna | Tipo | Notas |
|--------|------|-------|
| Id | TEXT (PK) | Guid |
| ClienteId | TEXT | FK lógica (sem tabela clientes antes da V2; relação apenas com Plano) |
| PlanoId | TEXT | FK → planos (Restrict) |
| Status | TEXT(20) | `Ativa`/`Cancelada` |
| DataInicioUtc | TEXT | cursor de paginação |
| DataCancelamentoUtc | TEXT | |
| IdempotencyKey | TEXT(128) | **UNIQUE** filtrado `IS NOT NULL` |
| Versao | INTEGER | concurrency token |

Índices: `ClienteId`, `DataInicioUtc`, `IdempotencyKey` (unique).

### `cobrancas`
| Coluna | Tipo | Notas |
|--------|------|-------|
| Id | TEXT (PK) | Guid |
| AssinaturaId | TEXT | FK → assinaturas (Restrict) |
| Valor | NUMERIC(12,2) | copiado de `planos.PrecoMensal` |
| Status | TEXT(20) | `Pendente`/`Paga`/`Recusada`/`Estornada` |
| VencimentoUtc | TEXT | cursor de paginação |
| PagoEmUtc | TEXT | |
| IdempotencyKey | TEXT(128) | **UNIQUE** filtrado |
| Versao | INTEGER | concurrency token |

Índices: `AssinaturaId`, `Status`, `(Status, VencimentoUtc)`, `VencimentoUtc`, `IdempotencyKey` (unique).

### `pagamento_eventos`
| Coluna | Tipo | Notas |
|--------|------|-------|
| Id | TEXT (PK) | Guid |
| IdempotencyKey | TEXT(128) | **UNIQUE** — dedupe do webhook |
| TipoEvento | TEXT(20) | `Aprovado`/`Recusado`/`Estornado` |
| CobrancaId | TEXT | FK → cobrancas (Restrict) |
| PayloadJson | TEXT | payload original |
| StatusProcessamento | TEXT(20) | `Recebido`/`Processado`/`Falhou` |
| RecebidoEmUtc / ProcessadoEmUtc | TEXT | |
| Tentativas | INTEGER | |

Índices: `IdempotencyKey` (unique), `CobrancaId`, `StatusProcessamento`, `RecebidoEmUtc`.

### `outbox_messages`
| Coluna | Tipo | Notas |
|--------|------|-------|
| Id | TEXT (PK) | Guid |
| TipoEvento | TEXT(100) | ex.: `pagamento.evento.recebido` |
| ConteudoJson | TEXT | mensagem publicada |
| CriadoEmUtc | TEXT | |
| PublicadoEmUtc | TEXT | nulo = pendente |
| Tentativas | INTEGER | |
| ProximaTentativaEmUtc | TEXT | backoff exponencial |

Índice composto: `(PublicadoEmUtc, ProximaTentativaEmUtc, CriadoEmUtc)`.

## 2. Paginação cursor-based

Contrato: `GET /recurso?limit=N&cursor=<opaco>`. Resposta `{ items, nextCursor }`.

- Ordenação por `(chave, Id)`: `DataInicioUtc` (assinaturas), `DataCadastroUtc` (clientes), `VencimentoUtc` (cobranças), `Nome` (planos).
- Cursor = Base64URL de `"{chave}|{id:N}"` (`CursorCodec` em `Domain/Common`).
- Implementação (`CursorPagination.Apply` + repositórios EF):
  1. `WHERE chave >= cursorChave` (aproveita índice da coluna de ordenação)
  2. `COUNT` de empates na chave do cursor (`chave == cursorChave`) para dimensionar o `LIMIT`
  3. `ORDER BY chave, Id LIMIT pageSize + empates + 1`
  4. Em memória: descarta empates com `Id <= cursorId`, pega `pageSize`, gera `nextCursor` se houver mais
- `AsNoTracking()` em todas as consultas de leitura; escritas usam change tracking normal.
- Vantagem sobre OFFSET: custo constante por página e estabilidade sob inserções/remoções.

## 3. Mensageria e resiliência

### Outbox → Relay
`EfOutboxStore.EnfileirarAsync` faz `Add` + `SaveChanges` — como o `PagamentoEvento` foi apenas adicionado ao change tracker (sem save próprio), **evento + mensagem são persistidos na mesma transação**. Violação de unique (idempotência) é convertida em `IdempotencyConflictException` → HTTP 409.

`OutboxRelayService` (poll 2s, lote 20): publica via `IEventPublisher`; sucesso → `PublicadoEmUtc`; falha → `Tentativas++` e `ProximaTentativaEmUtc = now + 2^tentativas s` (teto 300s). Após `MaxPublishRetries` (8) publica direto na DLQ e marca como publicado.

### Consumidor
`PagamentoEventConsumerService`: conexão dedicada, `prefetchCount=1`, `AsyncEventingBasicConsumer`. Fluxo por mensagem `{ eventoId }`:

1. Resolve `ProcessarEventoPagamentoUseCase` em escopo próprio (DbContext isolado por mensagem)
2. Sucesso → `BasicAck`
3. Falha → retry com backoff 500ms·2ⁿ (máx. `MaxConsumeRetries`=3) → esgotado: marca evento `Falhou`, `BasicNack(requeue:false)` → DLX → `pagamentos.eventos.dlq`
4. Mensagem malformada → `Nack` direto para DLQ

### Topologia RabbitMQ
- Exchange `assinaturas.events` (direct, durável)
- Fila `pagamentos.eventos` com `x-dead-letter-exchange=assinaturas.dlx`
- Binding: routing key `pagamento.evento.recebido`
- DLX `assinaturas.dlx` + fila `pagamentos.eventos.dlq` (mesma routing key — mensagens mortas preservam a chave original)

### Graceful shutdown
`CancellationToken` propagado em delays, queries e processamento; `IConnection`/`IModel` com `AutomaticRecoveryEnabled`; hosted services drenam e encerram limpo no `SIGTERM` (relevante para Docker `stop`).

## 4. Concorrência otimista

`Versao` é `IsConcurrencyToken` no EF Core: o UPDATE inclui `WHERE Versao = <valor original>`; métodos de domínio (`Cancelar`, `TrocarPlano`, `MarcarComoPaga`, `Estornar` etc.) incrementam a versão. Duas requisições concorrentes → a segunda falha com `DbUpdateConcurrencyException` (mapeada como erro 500 genérico hoje; pode ser tratada como 409 futuramente).

## 5. Evidência — EXPLAIN QUERY PLAN (SQLite)

Executado contra `assinaturas.db` migrado:

```
=== assinaturas_por_cliente
SEARCH assinaturas USING INDEX IX_assinaturas_ClienteId (ClienteId=?)
USE TEMP B-TREE FOR ORDER BY

=== cobrancas_filtro_status_venc
SEARCH cobrancas USING INDEX IX_cobrancas_Status_VencimentoUtc (Status=? AND VencimentoUtc>?)
USE TEMP B-TREE FOR RIGHT PART OF ORDER BY

=== cobrancas_lista
SCAN cobrancas USING INDEX IX_cobrancas_VencimentoUtc
USE TEMP B-TREE FOR RIGHT PART OF ORDER BY

=== clientes_paginacao
SEARCH clientes USING INDEX IX_clientes_DataCadastroUtc (DataCadastroUtc>?)
USE TEMP B-TREE FOR RIGHT PART OF ORDER BY

=== outbox_pendentes
SEARCH outbox_messages USING INDEX IX_outbox_messages_PublicadoEmUtc_ProximaTentativaEmUtc_CriadoEmUtc (PublicadoEmUtc=?)
USE TEMP B-TREE FOR ORDER BY

=== evento_por_idempotency   → SEARCH pagamento_eventos USING INDEX IX_pagamento_eventos_IdempotencyKey
=== assinaturas_idempotency  → SEARCH assinaturas USING INDEX IX_assinaturas_IdempotencyKey
```

Leitura: os filtros seletivos usam `SEARCH` via índice (não full scan); o `TEMP B-TREE` residual vem do desempate por `Id` (Guid TEXT) — custo desprezível pois a página é limitada a `pageSize + empates + 1` linhas. Em volumes maiores pode-se adicionar índice composto `(chave, Id)` para eliminar o B-TREE.

## 6. Idempotência — matriz de proteção

| Ponto | Mecanismo | Resultado em duplicata |
|-------|-----------|------------------------|
| `POST /assinaturas` | `Idempotency-Key` header → coluna unique | Retorna assinatura existente |
| `POST /cobrancas` | header/body `IdempotencyKey` → unique | Retorna cobrança existente |
| `POST /webhooks/pagamentos` | `idempotencyKey` → unique em `pagamento_eventos` | `200 { status: "duplicado" }` |
| Consumer RabbitMQ | `StatusProcessamento == Processado` → skip; transições de `Cobranca` idempotentes | Sem efeito colateral |
| Corrida simultânea | índice unique no banco | `IdempotencyConflictException` → 409 |

## 7. Portal do cliente — RBAC, ownership e endpoints `/me/*`

### Modelo de identidade

- **`usuarios`**: `Id`, `Email` (unique), `Nome`, `Role` (`Admin=1`, `Customer=2`), `ClienteId?`, `DataCadastroUtc`. Customers são vinculados a um `Cliente`; Admins não têm `ClienteId`.
- **Seed**: `ApplyMigrationsAsync` garante um Admin inicial (`Auth:AdminEmail`, default `admin@local.dev`).
- **JWT** (`JwtSessionTokenService`): claims `sub` (= `usuario.Id`), `email`, `sid` (sessão revogável), `jti`, `role` (`Admin`/`Customer`) e `customerId` (só Customer). `MapInboundClaims=false` preserva os nomes literais. Sessões antigas sem `role` perdem acesso a rotas protegidas por policy (re-login necessário).

### Policies

| Policy | Claim exigido | Aplicada em |
|--------|---------------|-------------|
| `AdminOnly` | `role=Admin` | `/clientes`, `/planos`, `/assinaturas`, `/cobrancas` |
| `CustomerOnly` | `role=Customer` | todo o grupo `/me` |
| (autenticado) | Bearer válido + sessão ativa | `/auth/logout` |
| público | — | `/auth/request-code`, `/auth/verify-code`, `/auth/register`, `/webhooks` |

### Contrato — `POST /auth/register`

Cria conta de cliente (`role=Customer`). Se o e-mail já existir como `Cliente`, reutiliza o registro.

Request:
```json
{ "nome": "Maria Silva", "email": "maria@exemplo.com" }
```

Responses:
- `201` → `{ usuarioId, clienteId, email, role: "Customer", status: "conta_criada" }`
- `400` → e-mail/nome inválido · `409/500` → e-mail já cadastrado (`InvalidOperationException`)

Após registrar, o cliente faz login pelo fluxo passwordless (`request-code` → `verify-code`), que devolve `role` e `clienteId` no body.

### Endpoints `/me/*` — ownership pelo token

**Regra de ouro:** o `customerId` vem SEMPRE do claim `customerId` do JWT (`ClienteIdDoToken`), nunca de URL/body. Cobrança de outro cliente responde `404` genérico (não vaza existência — anti-IDOR/BOLA).

| Método | Rota | Descrição |
|--------|------|-----------|
| `GET` | `/me/assinatura` | Assinatura atual (ativa mais recente; senão a mais recente). `200` detalhe completo ou `404` se nunca assinou. |
| `POST` | `/me/assinatura` | Body `{ "planoId": "<uuid>" }` + header `Idempotency-Key`. Cria assinatura do cliente do token **e a primeira cobrança** (vencimento = início + 1 mês) na mesma transação. `201` → `{ assinaturaId, ..., primeiraCobrancaId }`. |
| `POST` | `/me/assinatura/cancel` | `?motivo=` opcional. Cancela a assinatura ativa do cliente; idempotente via `CancelarAssinaturaUseCase` (emite `subscription.canceled` → e-mail no worker). `204` ou `404` se não há ativa. |
| `GET` | `/me/planos?limit=&cursor=` | Somente planos `ativo=true` (catálogo do cliente). |
| `GET` | `/me/cobrancas?limit=&cursor=&status=` | Cobranças paginadas por cursor **apenas das assinaturas do cliente** (filtro `clienteId` → join em `assinaturas`). |
| `POST` | `/me/cobrancas/{id}/pagar` | Simula pagamento da fatura: só `Pendente`; idempotente se já `Paga`; marca paga + emite `payment.succeeded` (recibo por e-mail) na mesma transação. `404` se a cobrança não pertence ao cliente. |

### Eventos novos do portal

- `subscription.created` agora inclui `cobrancaId` e `proximaCobrancaUtc` = vencimento real da 1ª cobrança.
- `payment.failed` — emitido quando webhook `Recusado` é processado (handler `PaymentFailedHandler` no worker, routing key adicionada).
- `payment.refunded` — também emitido pelo caminho de webhook `Estornado` (além do endpoint admin `/cobrancas/{id}/estornar`).

### Correção incluída

`EfCobrancaRepository.AdicionarAsync` e os `AtualizarAsync` de cobrança/evento passaram a deferir `SaveChanges`; use cases sem outbox (`GerarCobranca`) persistem via `IOutboxStore.SalvarAlteracoesAsync`. Isso corrigiu perda silenciosa de atualizações em webhooks `Recusado`/`Estornado`.
