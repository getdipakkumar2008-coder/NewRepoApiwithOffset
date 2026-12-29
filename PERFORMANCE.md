# Performance and production notes

## What is implemented
| Practice | Where |
|----------|-------|
| `AsNoTracking()` on reads | `PostRepository` |
| Async + `CancellationToken` end to end | controller -> handler -> repository |
| Indexes matching the sort, a category filter and a published feed | `PostConfiguration` |
| Deterministic order (`CreatedAt`, `Id`) | repository, tests |
| Page size capped at 100 | `GetPostsQueryValidator` |
| No N+1: one table, one `SELECT` per page | repository |
| No second query when `offset >= total` | `GetPostsQueryHandler` |

## Why COUNT and SELECT are two operations
`COUNT(*)` answers "how many rows exist", ignoring `LIMIT`/`OFFSET`; the page query returns one slice and can stop early on the index. They answer different questions with different plans, so EF sends two commands. (`count(*) OVER()` would merge them, but forces every matching row to be read and returns no total for an empty page.)

Consequence: under concurrent writes the total and the page can differ by a few rows, because each statement takes its own snapshot. If that matters, run both in a `REPEATABLE READ` transaction.

## Inspecting SQL and plans
In Development the SQL is logged (`Microsoft.EntityFrameworkCore.Database.Command`). Then:
```sql
EXPLAIN (ANALYZE, BUFFERS)
SELECT * FROM "Posts" ORDER BY "CreatedAt" DESC, "Id" DESC LIMIT 10 OFFSET 0;
```

## Measured (PostgreSQL 16, local Docker, warm cache, single run)
| Rows | Query | Plan | Time |
|------|-------|------|------|
| 500 | offset 0 | index scan | 0.24 ms |
| 500 | offset 490 | seq scan + sort (cheaper on a tiny table) | 1.7 ms |
| 500 | count | seq scan | 0.28 ms |
| 1,000,000 | offset 0 | index scan | 0.21 ms |
| 1,000,000 | offset 10,000 | index scan, reads 10,010 rows | 2.6 ms |
| 1,000,000 | offset 500,000 | reads 500,010 rows | 166 ms |
| 1,000,000 | offset 999,990 | reads 1,000,000 rows | 297 ms |
| 1,000,000 | count | parallel seq scan | 89 ms |
| 1,000,000 | keyset equivalent, deep page | index condition | 0.19 ms |

The 1M test used narrow synthetic rows, so real posts will be slower. With 500 rows the planner also prefers the sort index over the category index; the latter pays off when a category is rare in a large table.

## Filters (1,000,000 rows, 80% published, one category holding 0.1%)
| Filter | Page of 10 | Count |
|--------|-----------|-------|
| rare category | category index, 0.15 ms | index-only scan, 0.48 ms |
| isPublished=true | partial index, 0.21 ms | parallel seq scan, 149 ms |
| isPublished=false | sort index + filter, 0.13 ms | parallel seq scan, 98 ms |

Counting a large share of the table is the expensive part; an extra index would not help much. A very rare `isPublished=false` set would justify a second partial index.

## Limits of OFFSET/LIMIT
- Cost grows linearly with the offset: skipped rows are still read.
- Inserts and deletes between requests shift rows, so a client can see a duplicate or miss one.
- `COUNT(*)` on every request grows with the table.

Switch to keyset (cursor) pagination for infinite scroll, exports or very deep pages:
`WHERE ("CreatedAt","Id") < (@lastCreatedAt,@lastId) ORDER BY "CreatedAt" DESC,"Id" DESC LIMIT @limit`.
It cannot jump to an arbitrary page. OFFSET/LIMIT stays the model here (constitution 4). Cheaper steps first: cache the total, or cap the maximum offset.

## Before production
1. Authentication and authorization: every write endpoint is currently open.
2. Rate limiting, and a maximum offset (deep offsets are a cheap way to load the database).
3. ETag / `If-Match` on PUT and DELETE. `xmin` only catches changes made *during* a request, not since the client last read.
4. Health checks, metrics and tracing.
5. Apply migrations as a deployment step, with a database user limited to DML for the API.
6. TLS termination and `AllowedHosts` for the real host name.
