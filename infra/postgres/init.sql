-- One Postgres server for development, but a separate database per service.
-- Services must never query each other's database.
CREATE DATABASE identity_db;
CREATE DATABASE catalog_db;
