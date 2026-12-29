# Skills: how to do recurring work in this repo
Run from the repository root.

| Skill | Steps |
|-------|-------|
| Change behaviour | edit `spec.md` -> add/adjust test -> code -> `dotnet test` -> tick `tasks.md` |
| Build / test | `dotnet build` · `dotnet test` (Docker must be running) |
| New migration | `dotnet ef migrations add <Name> -p src/PostsManagement.Infrastructure -s src/PostsManagement.API -o Persistence/Migrations`, then regenerate `database/002_schema.sql` (README) |
| Add an endpoint | DTO -> query/command + handler + validator -> register in Application DI -> controller action -> contract doc -> integration test |
| Add a column | entity -> configuration -> migration -> seed script -> data-model.md |
| Spec Kit | `/speckit-specify`, `/speckit-plan`, `/speckit-tasks`, `/speckit-implement` |
