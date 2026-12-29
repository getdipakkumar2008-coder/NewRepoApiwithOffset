# Architecture

```
            HTTP
             |
   +---------v----------+        +--------------------------+
   | PostsManagement.API|------->| PostsManagement          |
   | controllers, errors|  wires |   .Infrastructure        |
   | Swagger, DI root   |        | DbContext, repository,   |
   +---------+----------+        | migrations (Npgsql)      |
             |                   +------+------------+------+
             v                          |            |
   +--------------------+  implements   |            v
   | .Application       |<--------------+       PostgreSQL
   | handlers, DTOs,    |                       PostsManagementDb
   | interfaces, rules  |
   +---------+----------+
             v
   +--------------------+
   | .Domain  (Post)    |
   +--------------------+
```

| Layer | Owns | Must not |
|-------|------|----------|
| Domain | `Post` entity and its invariants | reference any project or package |
| Application | use cases, DTOs, validation, repository interface | know EF, SQL or HTTP |
| Infrastructure | persistence, EF mapping, migrations | contain HTTP concerns |
| API | routing, status codes, ProblemDetails, logging, wiring | hold business logic |

## Request flow (list)
`PostsController` -> `GetPostsQueryHandler` (validate) -> `IPostRepository` -> `COUNT(*)`, then `SELECT ... ORDER BY "CreatedAt" DESC, "Id" DESC LIMIT @limit OFFSET @offset` -> `PagedResponse<T>`.

Decisions: [plan.md](specs/001-posts-api/plan.md). Performance and limits: [PERFORMANCE.md](PERFORMANCE.md).
