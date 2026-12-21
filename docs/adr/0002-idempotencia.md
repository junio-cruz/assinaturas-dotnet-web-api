# ADR 0002 — Idempotência ponta a ponta

- **Status:** Aceito
- **Data:** 2026-12-21

## Contexto

Redes não são confiáveis: clientes repetem `POST` (timeout, retry automático) e provedores de pagamento reenviam webhooks. Sem idempotência, `POST /assinaturas` duplicaria assinaturas e webhooks duplicados creditaria/cancelaria cobranças duas vezes.

## Decisão

Idempotência em três camadas:

1. **API (comandos):** `POST /assinaturas` e `POST /cobrancas` aceitam `Idempotency-Key` (header ou body). A chave é persistida em coluna com **índice único**; se já existe, retorna o recurso original.
2. **Webhook:** `idempotencyKey` obrigatória em `pagamento_eventos` (unique). Reenvio → `200 { status: "duplicado" }` sem novo processamento.
3. **Consumer:** `ProcessarEventoPagamentoUseCase` sai cedo se `StatusProcessamento == Processado`; métodos de `Cobranca` (`MarcarComoPaga`, `Estornar`, `MarcarComoRecusada`) são no-op quando já no estado alvo — reprocessamento é seguro.

A corrida "check-then-insert" é coberta pelo **índice único no banco**: `EfOutboxStore` converte `DbUpdateException` de unique em `IdempotencyConflictException` → HTTP 409.

## Alternativas consideradas

- **Idempotência só no Redis/cache:** volátil — perde a garantia após restart; o banco é a fonte da verdade.
- **Deduplicar apenas no consumer:** resolve webhook, mas não protege os endpoints de criação.
- **Chave natural (ex.: cobrancaId+tipo) como idempotência:** tentador, mas não cobre "mesma operação lógica com payloads diferentes"; a chave explícita do cliente é o padrão.

## Consequências

- **Positivas:** reenvios seguros em toda a cadeia; rollback/retentativa não causa efeito duplicado.
- **Negativas:** cliente precisa gerar e reenviar a mesma chave; chaves muito longas são truncadas em 128 chars (documentado).
