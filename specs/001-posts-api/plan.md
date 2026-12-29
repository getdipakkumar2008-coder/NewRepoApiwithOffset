# Implementation Plan: 001-posts-api

**Stack**: .NET 10 (LTS), ASP.NET Core controllers, EF Core 10 + Npgsql, PostgreSQL 16, FluentValidation, Swashbuckle, xUnit, Testcontainers.

## Decisions
| Decision | Reason |
|----------|--------|
| Own `IQueryHandler`/`ICommandHandler` instead of MediatR | MediatR 13+ needs a commercial licence; 5 use cases do not need a dispatcher |
| FluentValidation, invoked in handlers | Rules hold for any caller, not only HTTP |
| One `IPostRepository`, no extra Unit of Work | One aggregate; `DbContext` already is the unit of work |
| `xmin` as concurrency token | Detects lost updates without an extra column |
| `TimeProvider`, microsecond precision | Testable; POST response equals later GET |
| Migrations applied explicitly, not at startup | Safe with several instances |
| Seed as a SQL script with explicit ids | Reviewable, runnable in pgAdmin/psql, reused by tests |

## Constitution Check
All 7 principles satisfied; no exceptions.

Structure and layer duties: `Architecture.md`. Schema: `data-model.md`. HTTP contract: `contracts/posts-api.md`.
