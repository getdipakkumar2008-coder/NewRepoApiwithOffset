# PostsManagement Constitution

## Core Principles
1. **Spec first.** `specs/001-posts-api/spec.md` is the source of truth; code and tests cite its IDs (FR-, AC-).
2. **Clean Architecture.** Domain -> nothing. Application -> Domain. Infrastructure -> Application. API -> Application + Infrastructure (composition root only). No EF/Npgsql in Domain or Application.
3. **Thin controllers.** No business rules or data access in controllers.
4. **OFFSET/LIMIT is the pagination model.** Always ordered `CreatedAt DESC, Id DESC`. Never replaced by cursors.
5. **Real database tests.** Integration tests run on PostgreSQL (Testcontainers), never EF InMemory.
6. **No secrets in source.** Connection strings and passwords come from environment variables.
7. **Verified, not claimed.** A task is ticked only after its check has run.

## Governance
Changes to these rules require updating this file and `spec.md` first. Guard hooks (`HOOKS.md`) enforce rules 2 and 6.

**Version**: 1.0.0 | **Ratified**: 2026-12-29
