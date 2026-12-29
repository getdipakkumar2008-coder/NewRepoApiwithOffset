"""Read-only architecture and safety checks. Exit 2 reports violations (see HOOKS.md)."""
import pathlib
import re
import sys

root = pathlib.Path(__file__).resolve().parents[2]
src = root / "src"
errors = []


def files(pattern, base=src):
    return [p for p in base.rglob(pattern) if not {"bin", "obj"} & set(p.parts)]


def text(p):
    return p.read_text(encoding="utf-8-sig", errors="replace")


for p in files("*.csproj", src / "PostsManagement.Domain"):
    if re.search(r"<(Project|Package|Framework)Reference", text(p)):
        errors.append(f"{p.name}: Domain must have no references")

for p in files("*.csproj", src / "PostsManagement.Application"):
    for ref in re.findall(r'<ProjectReference Include="([^"]+)"', text(p)):
        if not ref.endswith("PostsManagement.Domain.csproj"):
            errors.append(f"{p.name}: Application may reference only Domain, found {ref}")

for layer in ("PostsManagement.Domain", "PostsManagement.Application"):
    for p in files("*.cs", src / layer):
        if re.search(r"using (Microsoft\.EntityFrameworkCore|Npgsql|Microsoft\.AspNetCore)", text(p)):
            errors.append(f"{p.relative_to(root)}: persistence/web dependency in inner layer")

for p in files("*Controller.cs"):
    if re.search(r"AppDbContext|Microsoft\.EntityFrameworkCore", text(p)):
        errors.append(f"{p.relative_to(root)}: controller must not access the database")

for p in files("*.cs") + files("*.json"):
    body = text(p)
    if re.search(r"Password\s*=\s*[^;\"\s{$<]", body, re.I):
        errors.append(f"{p.relative_to(root)}: hardcoded database password")
    if p.suffix == ".cs" and ".Skip(" in body and not re.search(r"ThenBy(Descending)?\(\w+ => \w+\.Id\)", body):
        errors.append(f"{p.relative_to(root)}: Skip() without an Id tie-breaker")

if errors:
    print("\n".join(errors), file=sys.stderr)
    sys.exit(2)
