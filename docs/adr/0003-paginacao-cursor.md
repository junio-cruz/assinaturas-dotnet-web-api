# ADR 0003 — Paginação cursor-based em vez de OFFSET

- **Status:** Aceito
- **Data:** 2026-12-21

## Contexto

Os endpoints de listagem (`/assinaturas`, `/clientes`, `/planos`, `/cobrancas`) precisam de paginação com filtros. OFFSET (`page`/`pageSize`) degrada linearmente com a profundidade da página (o banco varre e descarta N linhas) e produz resultados inconsistentes quando há inserções/remoções entre páginas.

## Decisão

Paginação **keyset/cursor-based**:

- Ordenação estável por `(chaveNegócio, Id)` — ex.: `DataInicioUtc, Id`.
- Cursor opaco em Base64URL (`"{chave}|{id}"`) gerado pelo `CursorCodec`.
- Query: `WHERE chave >= cursorChave ORDER BY chave, Id LIMIT pageSize + empates + 1`; o desempate por `Id` é resolvido em memória (Guid não é comparável em SQL no SQLite), com `COUNT` prévio dos empates para dimensionar o LIMIT.
- Resposta `{ items, nextCursor }`; `nextCursor = null` indica fim.

## Alternativas consideradas

- **OFFSET:** trivial, mas O(n) por página e instável sob escrita concorrente — descartado para tabelas que crescem.
- **Cursor = rowid/Sequencia:** exigiria coluna extra de ordenação em todas as tabelas; o par `(chave, Id)` já garante unicidade e ordem.
- **Cursor assinado/criptografado:** o cursor não carrega dado sensível; Base64 simples é suficiente (o cliente o trata como opaco).

## Consequências

- **Positivas:** custo por página constante; paginação consistente sob inserções; filtros (`status`, `assinaturaId`, `clienteId`, `nome`, `ativo`) combinam naturalmente com o `WHERE`.
- **Negativas:** não permite "pular para a página N" nem ordenar por colunas arbitrárias (ordem fixa por endpoint); o `TEMP B-TREE` residual do desempate por `Id` (ver LLD §5) — mitigável com índice composto futuro.
