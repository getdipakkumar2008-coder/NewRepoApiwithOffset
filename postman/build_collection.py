"""Writes PostsManagement.postman_collection.json. Run: python postman/build_collection.py"""
import json
import pathlib


def request(name, method, path, tests, body=None):
    req = {"method": method, "url": "{{baseUrl}}" + path, "header": []}
    if body is not None:
        req["header"] = [{"key": "Content-Type", "value": "application/json"}]
        req["body"] = {"mode": "raw", "raw": json.dumps(body, indent=2)}
    return {"name": name, "request": req,
            "event": [{"listen": "test", "script": {"type": "text/javascript", "exec": tests}}]}


def status(code):
    return f"pm.test('status {code}', () => pm.response.to.have.status({code}));"


def page(name, offset, limit, count, has_next, has_previous, extra=()):
    return request(name, "GET", f"/api/posts?offset={offset}&limit={limit}", [
        status(200),
        "const b = pm.response.json();",
        "pm.test('page', () => {",
        f"  pm.expect(b.data.length).to.eql({count});",
        f"  pm.expect(b.pagination.offset).to.eql({offset});",
        f"  pm.expect(b.pagination.limit).to.eql({limit});",
        "  pm.expect(b.pagination.totalRecords).to.eql(500);",
        f"  pm.expect(b.pagination.hasNextPage).to.eql({str(has_next).lower()});",
        f"  pm.expect(b.pagination.hasPreviousPage).to.eql({str(has_previous).lower()});",
        "});", *extra])


def remember(n):
    return [f"pm.collectionVariables.set('page{n}', JSON.stringify(b.data.map(p => p.id)));"]


post = {"title": "Postman post", "body": "Created by the collection.", "author": "Tester",
        "category": "Technology", "isPublished": True}

pagination = [
    page("AC-1 first page", 0, 10, 10, True, False, remember(1)),
    page("AC-2 second page", 10, 10, 10, True, True, remember(2)),
    page("third page", 20, 10, 10, True, True, remember(3) + [
        "const ids = [1, 2, 3].flatMap(n => JSON.parse(pm.collectionVariables.get('page' + n)));",
        "pm.test('AC-8 no duplicates', () => pm.expect(new Set(ids).size).to.eql(30));"]),
    page("limit 50", 0, 50, 50, True, False),
    page("AC-3 last page", 490, 10, 10, False, True),
    page("AC-4 beyond the end", 500, 10, 0, False, True),
    request("AC-5 negative offset", "GET", "/api/posts?offset=-1&limit=10", [status(400)]),
    request("AC-6 zero limit", "GET", "/api/posts?offset=0&limit=0", [status(400)]),
    request("AC-7 limit too large", "GET", "/api/posts?offset=0&limit=500", [status(400)]),
    request("EC-05 non-numeric offset", "GET", "/api/posts?offset=abc", [status(400)]),
]
def filtered(name, query, total):
    return request(name, "GET", "/api/posts?" + query, [
        status(200),
        f"pm.test('total', () => pm.expect(pm.response.json().pagination.totalRecords).to.eql({total}));"])


pagination += [
    filtered("AC-9 category", "category=Science", 59),
    filtered("AC-10 published", "isPublished=true", 397),
    filtered("AC-11 combined", "category=Science&isPublished=false", 5),
    request("invalid isPublished", "GET", "/api/posts?isPublished=yes", [status(400)]),
]
crud = [
    request("create", "POST", "/api/posts", [
        status(201), "pm.collectionVariables.set('postId', pm.response.json().id);",
        "pm.test('location', () => pm.response.to.have.header('Location'));"], post),
    request("get one", "GET", "/api/posts/{{postId}}", [status(200)]),
    request("update", "PUT", "/api/posts/{{postId}}", [
        status(200), "pm.test('title', () => pm.expect(pm.response.json().title).to.eql('Updated'));"],
        {**post, "title": "Updated"}),
    request("invalid create", "POST", "/api/posts", [status(400)], {**post, "title": ""}),
    request("delete", "DELETE", "/api/posts/{{postId}}", [status(204)]),
    request("get deleted", "GET", "/api/posts/{{postId}}", [status(404)]),
]
collection = {
    "info": {"name": "Posts Management API",
             "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json"},
    "variable": [{"key": "baseUrl", "value": "http://localhost:5175"}],
    "item": [{"name": "Pagination", "item": pagination}, {"name": "CRUD", "item": crud}],
}
pathlib.Path(__file__).with_name("PostsManagement.postman_collection.json").write_text(
    json.dumps(collection, indent=2) + "\n", encoding="utf-8")
