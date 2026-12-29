# Posts Management API

.NET 10, PostgreSQL 16, EF Core, Clean Architecture, OFFSET/LIMIT pagination, 500 seeded posts.

Docs: [Architecture](Architecture.md) · [Spec](SPEC.md) · [Performance](PERFORMANCE.md) · [Skills](SKILLS.md) · [Hooks](HOOKS.md)

## Prerequisites
.NET 10 SDK, Docker Desktop. Visual Studio users need VS 2026 (VS 2022 cannot target .NET 10).

## Run from scratch (PowerShell, repository root)
```powershell
Copy-Item .env.example .env        # skip if .env exists; then set POSTGRES_PASSWORD
docker compose up -d --wait        # PostgreSQL on localhost:5434

$cfg = @{}; Get-Content .env | Where-Object { $_ -match '^\w+=' } | ForEach-Object { $k, $v = $_ -split '=', 2; $cfg[$k] = $v }
$env:ConnectionStrings__PostsManagementDb = "Host=localhost;Port=$($cfg.POSTGRES_PORT);Database=$($cfg.POSTGRES_DB);Username=$($cfg.POSTGRES_USER);Password=$($cfg.POSTGRES_PASSWORD)"

dotnet tool restore
dotnet ef database update -p src/PostsManagement.Infrastructure -s src/PostsManagement.API
Get-Content database/003_seed_posts.sql -Raw | docker exec -i postsmanagement-postgres psql -U $cfg.POSTGRES_USER -d $cfg.POSTGRES_DB -v ON_ERROR_STOP=1

dotnet run --project src/PostsManagement.API   # http://localhost:5175/swagger
```
Stop the database: `docker compose down` (data is kept). `docker compose down -v` **deletes** the data volume.

The password is applied only when the volume is first created; changing `.env` later does not change it.

## Database without EF tools (pgAdmin or psql)
Port, user and database below are the `.env.example` values; use yours if you changed them.

Run in order: `001_create_database.sql` (not needed with compose), `002_schema.sql`, `003_seed_posts.sql`, all in `database/`.

- **psql**: `psql -h localhost -p 5434 -U postsapp -d PostsManagementDb -v ON_ERROR_STOP=1 -f database/002_schema.sql`, then the same for `003`.
- **pgAdmin**: register server `localhost:5434`, open *Query Tool* on `PostsManagementDb`, open each file and press F5.

Both scripts are safe to run twice. Check: `SELECT count(*) FROM "Posts";` returns 500.

## EF Core migrations
```powershell
dotnet ef migrations add <Name> -p src/PostsManagement.Infrastructure -s src/PostsManagement.API -o Persistence/Migrations
dotnet ef migrations script --idempotent -p src/PostsManagement.Infrastructure -s src/PostsManagement.API -o database/002_schema.sql
```

## API
| Method | Route | Success | Errors |
|--------|-------|---------|--------|
| GET | `/api/posts?offset=0&limit=10&category=Science&isPublished=true` | 200 | 400 |
| GET | `/api/posts/{id}` | 200 | 404 |
| POST | `/api/posts` | 201 | 400 |
| PUT | `/api/posts/{id}` | 200 | 400, 404, 409 |
| DELETE | `/api/posts/{id}` | 204 | 404, 409 |

`category` and `isPublished` are optional and combine with AND. `category` is an exact, case-sensitive match; `totalRecords` counts only matching posts.

`GET /api/posts?offset=0&limit=2`
```json
{"data":[
  {"id":500,"title":"A Field Report on National Parks","author":"David Okafor","category":"Travel","isPublished":false,"createdAt":"2026-03-17T11:01:00Z"},
  {"id":499,"title":"Reading Habits: Lessons Learned","author":"Priya Sharma","category":"Education","isPublished":true,"createdAt":"2026-03-17T11:01:00Z"}],
 "pagination":{"offset":0,"limit":2,"totalRecords":500,"hasNextPage":true,"hasPreviousPage":false}}
```
`GET /api/posts?offset=-1&limit=500` returns 400 `application/problem+json`
```json
{"title":"One or more validation errors occurred.","status":400,
 "errors":{"offset":["'offset' must be greater than or equal to '0'."],"limit":["'limit' must be between 1 and 100. You entered 500."]}}
```
`POST /api/posts` returns 201 with `Location`
```json
{"title":"Hello","body":"World","author":"Me","category":"Technology","isPublished":false}
```

## Manual testing
- **Swagger** (Development only): open `/swagger`, expand `GET /api/posts`, *Try it out*, set offset and limit, *Execute*.
- **Postman**: import `postman/PostsManagement.postman_collection.json`, run the collection (expects the fresh 500-row seed).
  Command line: `npx newman run postman/PostsManagement.postman_collection.json`

## Automated tests
```powershell
dotnet test                                   # Docker must be running
dotnet test tests/PostsManagement.UnitTests   # no Docker needed
```
Integration tests start their own PostgreSQL containers (Testcontainers); your database is not touched.

## Test results (2026-12-29)
| Suite | Result |
|-------|--------|
| Unit | 32 passed |
| Integration | 50 passed |
| Postman via newman | 20 requests, 32 assertions, 0 failed |

| Spec | Request | Result |
|------|---------|--------|
| AC-1 | offset=0 | 10 rows, total 500, next true, previous false |
| AC-2 | offset=10 | 10 rows, next true, previous true |
| AC-3 | offset=490 | 10 rows, next false, previous true |
| AC-4 | offset=500 | 0 rows, total 500, next false |
| AC-5..7 | offset=-1, limit=0, limit=500 | 400 |
| AC-8 | pages 1-3 | 30 distinct ids, same order as limit=30 |
| AC-9 | category=Science | total 59 |
| AC-10 | isPublished=true | total 397 |
| AC-11 | category=Science&isPublished=false | total 5 |

## Where the source lives
| Path | Contents |
|------|----------|
| `src/PostsManagement.Domain` | `Entities/Post.cs`, `Common/Entity.cs` |
| `src/PostsManagement.Application` | `Features/Posts/{Queries,Commands,DTOs}`, `Interfaces/`, `Common/`, `DependencyInjection.cs` |
| `src/PostsManagement.Infrastructure` | `Persistence/` (context, configuration, migrations), `Repositories/`, `DependencyInjection.cs` |
| `src/PostsManagement.API` | `Controllers/`, `Middleware/`, `Extensions/`, `Program.cs`, `appsettings*.json` |
| `tests/` | unit and integration tests |
| `database/`, `postman/` | SQL scripts and their generators |

Project references: API -> Application, Infrastructure; Infrastructure -> Application; Application -> Domain.

## Assumptions and limitations
- No authentication, rate limiting, text search, multi-value filters or soft delete.
- Timestamps are UTC in `timestamp without time zone` columns.
- No MediatR (commercial licence since v13); small handler interfaces replace it.
- No `Domain/Enums` folder: the model has no enumerations.
- Each use case keeps its query or command and handler in one file (`GetPosts.cs` = `GetPostsQuery`, validator, `GetPostsQueryHandler`).
- See [PERFORMANCE.md](PERFORMANCE.md) for OFFSET limits and the production checklist.
