-- Only needed without docker-compose (compose creates the database itself).
-- psql -h localhost -U postgres -d postgres -f database/001_create_database.sql
CREATE DATABASE "PostsManagementDb" ENCODING 'UTF8';
