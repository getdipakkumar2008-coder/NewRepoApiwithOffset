# Hooks
`.claude/hooks/guard.py` runs after every file edit by Claude Code (`.claude/settings.json`, PostToolUse). It only reads; a violation exits 2 and is reported back.

| Check | Rule |
|-------|------|
| Domain has no project/package references; Application references only Domain and no EF/Npgsql/ASP.NET | Constitution 2 |
| Controllers do not use `AppDbContext` or EF | Constitution 3 |
| No literal `Password=` in `.cs` / `.json` under `src` | Constitution 6 |
| `Skip(` only in files that also order by `Id` | FR-03, EC-03 |

Run by hand or in CI: `python .claude/hooks/guard.py`
Edge cases themselves are listed in the spec (EC-01..09) and each has a test.
