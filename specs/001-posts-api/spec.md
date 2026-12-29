# Feature Specification: Posts API with Offset/Limit Pagination

**Feature**: 001-posts-api | **Status**: Approved | **Source**: `Rec.txt`

## User Stories
- **US1 (P1)** Page through posts with `offset` and `limit`.
- **US4 (P2)** Narrow the list by category and publication status.
- **US2 (P2)** Read one post.
- **US3 (P3)** Create, update and delete posts.

## Functional Requirements
| ID | Requirement |
|----|-------------|
| FR-01 | `GET /api/posts?offset&limit`; defaults 0 and 10 |
| FR-02 | 400 if `offset < 0`, `limit < 1`, `limit > 100`, or either is not a 32-bit integer |
| FR-03 | Order `CreatedAt DESC, Id DESC` |
| FR-04 | Body `{data:[{id,title,author,category,isPublished,createdAt}], pagination:{offset,limit,totalRecords,hasNextPage,hasPreviousPage}}` |
| FR-05 | `hasNextPage = offset + data.count < totalRecords`; `hasPreviousPage = offset > 0 && totalRecords > 0` |
| FR-06 | `GET /api/posts/{id}`: 200 full post, 404 if absent |
| FR-07 | `POST /api/posts`: 201 + `Location`; server sets id, createdAt, updatedAt |
| FR-08 | `PUT /api/posts/{id}`: full replacement, 200; 404 if absent |
| FR-09 | `DELETE /api/posts/{id}`: 204; 404 if absent |
| FR-10 | Database seeded with exactly 500 posts; re-running the seed never lets a deleted id be reused |
| FR-11 | Errors are RFC 7807 ProblemDetails; 500s leak no internals |
| FR-12 | Optional `category`: exact, case-sensitive match after trimming; blank means no filter; > 100 characters or NUL is 400 |
| FR-13 | Optional `isPublished`: `true` or `false` in any letter case; absent or empty means both; any other value is 400; if repeated, the first value counts |
| FR-14 | Filters combine with AND; `totalRecords`, `hasNextPage` and `hasPreviousPage` describe the filtered set; FR-03 order unchanged |

## Field Rules (POST/PUT)
| Field | Rule |
|-------|------|
| title | required, not blank, <= 250 |
| body | required, not blank, <= 100000 |
| author | required, not blank, <= 150 |
| category | required, not blank, <= 100 |
| isPublished | optional, default false (PUT: omitted means false) |
All text rejects the NUL character (PostgreSQL cannot store it). Values are trimmed, except body.

## Edge Cases
| ID | Case | Result |
|----|------|--------|
| EC-01 | `offset >= total` | 200, empty data, `hasNextPage=false` |
| EC-02 | Empty table | 200, total 0, both flags false |
| EC-03 | Equal `CreatedAt` values | stable order by `Id DESC` |
| EC-04 | `offset = 2147483647` | 200 empty, no overflow |
| EC-05 | `offset=abc`, `limit=1.5`, out of int range | 400 |
| EC-06 | `limit = 100` | 200; `101` is 400 |
| EC-07 | Non-numeric id | 404 |
| EC-08 | Malformed JSON or missing body | 400 |
| EC-10 | Filter matches nothing (unknown category, wrong case) | 200, empty, total 0, both flags false |
| EC-09 | Row changed/deleted between read and write | 404 if already gone, else 409 |

## Acceptance Criteria (500-row seed)
| ID | Request | Expected |
|----|---------|----------|
| AC-1 | offset=0 limit=10 | 10 rows, next=true, previous=false, total=500 |
| AC-2 | offset=10 limit=10 | 10 rows, next=true, previous=true |
| AC-3 | offset=490 limit=10 | 10 rows, next=false, previous=true |
| AC-4 | offset=500 limit=10 | 0 rows, total=500, next=false |
| AC-5 | offset=-1 | 400 |
| AC-6 | limit=0 | 400 |
| AC-7 | limit=500 | 400 |
| AC-8 | first three pages | 10 each, no duplicate ids, same order as one `limit=30` call |

| AC-9 | category=Science | total=59 |
| AC-10 | isPublished=true | total=397 |
| AC-11 | category=Science&isPublished=false | total=5 |

## Out of Scope / Assumptions
Authentication, rate limiting, text search, multi-value filters, soft delete. Timestamps are UTC stored in `timestamp without time zone`.
