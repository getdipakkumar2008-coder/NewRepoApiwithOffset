# HTTP Contract

| Method | Route | Success | Errors |
|--------|-------|---------|--------|
| GET | /api/posts?offset=0&limit=10&category=&isPublished= | 200 page | 400 |
| GET | /api/posts/{id} | 200 post | 404 |
| POST | /api/posts | 201 post + Location | 400 |
| PUT | /api/posts/{id} | 200 post | 400, 404, 409 |
| DELETE | /api/posts/{id} | 204 | 404, 409 |

Write body: `{"title","body","author","category","isPublished"}`
Post: `{"id","title","body","author","category","isPublished","createdAt","updatedAt"}`
Page: see FR-04. Errors: `application/problem+json`; validation errors add `errors:{field:[messages]}`.
