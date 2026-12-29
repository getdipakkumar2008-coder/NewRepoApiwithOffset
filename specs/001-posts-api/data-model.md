# Data Model

`"Posts"`
| Column | Type | Constraints |
|--------|------|-------------|
| Id | bigint | PK, identity by default |
| Title | varchar(250) | not null |
| Body | text | not null |
| Author | varchar(150) | not null |
| Category | varchar(100) | not null |
| IsPublished | boolean | not null |
| CreatedAt | timestamp | not null (UTC) |
| UpdatedAt | timestamp | not null (UTC) |

Indexes
- `IX_Posts_CreatedAt_Id` (CreatedAt DESC, Id DESC): default sort.
- `IX_Posts_Category_CreatedAt_Id` (Category, CreatedAt DESC, Id DESC): filter by category, same sort.
- `IX_Posts_Published_CreatedAt_Id` (CreatedAt DESC, Id DESC) WHERE IsPublished: published feed.
