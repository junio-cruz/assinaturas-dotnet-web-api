# ADR 0001 — Transactional Outbox em vez de publicar direto na fila

- **Status:** Aceito
- **Data:** 2026-12-21

## Contexto

O webhook de pagamento precisa sobreviver a falhas: se a API gravar o evento no banco e publicar no RabbitMQ em operações separadas, uma queda entre as duas etapas causa **perda de mensagem** (evento gravado, nunca enfileirado) ou **mensagem duplicada/sem lastro** (publicada sem persistência). O requisito pede processamento assíncrono confiável com retry e DLQ.

## Decisão

Adotar o padrão **Transactional Outbox**:

1. O use case `ReceberWebhookPagamento` persiste `PagamentoEvento` + `OutboxMessage` na **mesma transação** do SQLite (`EfOutboxStore.EnfileirarAsync` faz um único `SaveChanges`).
2. `OutboxRelayService` (background) lê mensagens pendentes e publica no RabbitMQ, marcando `PublicadoEmUtc` ou agendando retry com backoff exponencial.
3. Após `MaxPublishRetries`, a mensagem vai para a DLQ.

## Alternativas consideradas

- **Publish direto na fila após commit:** mais simples, mas sem garantia — falha entre commit e publish perde o evento. Exigiria reconcilição posterior.
- **Dual write com transação distribuída (2PC):** desnecessariamente complexo para SQLite + RabbitMQ.
- **CDC (Debezium etc.):** robusto, mas introduz infraestrutura pesada (Kafka Connect) fora do escopo.

## Consequências

- **Positivas:** entrega garantida (evento só "some" do outbox após publish confirmado); atomicidade banco+fila; retry/DLQ naturais no relay.
- **Negativas:** latência extra de até ~2s (polling do relay); tabela `outbox_messages` cresce — requer política de limpeza/purge de mensagens publicadas (futuro job de retenção).
- **Trade-off aceito:** consistência eventual entre gravação do evento e disponibilidade na fila (segundos), em troca de zero perda de mensagens.
