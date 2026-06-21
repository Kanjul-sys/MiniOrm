# MiniOrm

A minimal Object-Relational Mapper (ORM) for PostgreSQL, built from scratch in C# using raw **ADO.NET** and **Npgsql** — no Entity Framework Core, no Dapper.

Built as a coursework(CodeCamp by ASTHA IT) project to demonstrate reflection-based entity mapping, generic CRUD operations, and a command-line migration system.

---

## Features

- **Attribute-based entity mapping** — `[Table]`, `[Column]`, `[PrimaryKey]` decorate plain C# classes
- **Reflection-driven metadata** — runtime discovery of table/column names and C# → PostgreSQL type mapping, including correct nullable detection for both value types (`int?`, `decimal?`) and reference types (`string?`)
- **Generic `DbSet<T>`** — parameterised `Insert`, `FindById`, `GetAll`, `Update`, `Delete`
- **Command-line migration tool** — `add`, `apply`, `list`, `rollback`, tracked via a `__migrations` table
- **Automatic `DbSet<T>` wiring** — a `DbContext` base class auto-initializes all `DbSet<T>` properties on a derived context, similar to EF Core

---

## Project Structure

```
MiniOrm.sln
│
├── MiniOrm/                       # ORM library + demo
│   ├── Attributes/
│   │   ├── TableAttribute.cs
│   │   ├── ColumnAttribute.cs
│   │   └── PrimaryKeyAttribute.cs
│   ├── Models/
│   │   ├── Product.cs
│   │   └── Order.cs
│   ├── Data/
│   │   ├── DbContext.cs           # base class — opens connection, wires DbSets
│   │   ├── DbSet.cs               # generic CRUD engine
│   │   ├── TypeMapper.cs          # reflection → metadata
│   │   └── EntityMetadata.cs      # metadata data classes
│   ├── AppDbContext.cs
│   └── Program.cs                 # demo
│
└── MiniOrm.Migrations/             # migration CLI
    ├── Commands/
    │   └── MigrationRunner.cs     # add / apply / list / rollback
    └── Program.cs                  # CLI entry point
```

---

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- [PostgreSQL](https://www.postgresql.org/download/) (locally installed or remote)
- `psql` command-line tool (ships with PostgreSQL)

---

## Setup

### 1. Install and start PostgreSQL

Confirm PostgreSQL is running and you know your `postgres` user password. To reset it if needed:

```powershell
psql -U postgres
```

```sql
ALTER USER postgres WITH PASSWORD 'your_password';
```

### 2. Create the database

```sql
CREATE DATABASE miniorm_db;
```

### 3. Set the connection string environment variable

**PowerShell (Windows):**
```powershell
$env:MINIORM_CONN = "Host=localhost;Database=miniorm_db;Username=postgres;Password=your_password"
```

**bash / zsh (Linux/macOS):**
```bash
export MINIORM_CONN="Host=localhost;Database=miniorm_db;Username=postgres;Password=your_password"
```

> This variable is required by both `MiniOrm` and `MiniOrm.Migrations`. It is never hardcoded anywhere in the codebase. Note that `$env:` (PowerShell) only persists for the current terminal session — reset it each time you open a new window, or set it permanently via System Environment Variables.

### 4. Restore dependencies

```powershell
dotnet restore
```

---

## Running Migrations

All migration commands are run from the `MiniOrm.Migrations` project.

```powershell
cd MiniOrm.Migrations
```

| Command | Description |
|---|---|
| `dotnet run -- migrations add <Name>` | Generates a new timestamped `.sql` migration file with `-- up` (CREATE TABLE) and `-- down` (DROP TABLE) sections, based on the current entity models |
| `dotnet run -- migrations apply` | Runs all pending migrations in order and records them in the `__migrations` table |
| `dotnet run -- migrations list` | Shows every migration file with its status: `[applied]` or `[pending]` |
| `dotnet run -- migrations rollback` | Reverts the most recently applied migration using its `-- down` section |

**Typical first-time sequence:**

```powershell
dotnet run -- migrations add InitialCreate
dotnet run -- migrations apply
dotnet run -- migrations list
```

---

## Running the Demo

```powershell
cd ../MiniOrm
dotnet run
```

The demo walks through all CRUD operations against a real PostgreSQL database:

1. Connects via `AppDbContext`, which auto-wires `Products` and `Orders` DbSets
2. Inserts a `Product` with a `null` nullable field (`Discount`)
3. Retrieves it by ID and confirms the null round-trips correctly
4. Updates the record
5. Lists all records
6. Deletes the record and confirms the table is empty

**Expected output:**

```
Connected to database.
Inserted product Id=1, Discount=NULL
Found - Keyboard, Price = 89.99, Discount = NULL
Updated - Price = 79.99, Discount = 5.00
All products: 1 found
Deleted Id=1 — 0 products remaining
```

---

## Type Mapping

`TypeMapper` converts C# property types to PostgreSQL column types at runtime via reflection:

| C# Type | PostgreSQL Type | Nullability |
|---|---|---|
| `int` (with `[PrimaryKey]`) | `SERIAL` | `PRIMARY KEY` |
| `int` | `INTEGER` | `NOT NULL` |
| `long` | `BIGINT` | `NOT NULL` |
| `float` | `REAL` | `NOT NULL` |
| `double` | `DOUBLE PRECISION` | `NOT NULL` |
| `decimal` | `NUMERIC` | `NOT NULL` |
| `bool` | `BOOLEAN` | `NOT NULL` |
| `DateTime` | `TIMESTAMP` | `NOT NULL` |
| `Guid` | `UUID` | `NOT NULL` |
| `string` | `TEXT` | `NOT NULL` |
| `int?`, `decimal?`, `bool?`, etc. | (same as base type) | `NULL` |
| `string?` | `TEXT` | `NULL` |

**Nullable value types** (`int?`, `decimal?`, ...) are detected using `Nullable.GetUnderlyingType(type)` — if it returns non-null, the property is nullable.

**Nullable reference types** (`string?` vs `string`) are detected using `NullabilityInfoContext`, which reads the compiler-emitted nullable annotation metadata. This distinguishes `string` (NOT NULL) from `string?` (NULL) — something `Nullable.GetUnderlyingType` cannot do on its own, since both compile to the same runtime `System.String` type.

> Requires `<Nullable>enable</Nullable>` in the `.csproj` for nullable reference type annotations to be embedded in the compiled assembly.

---

## Attribute-Only Property Mapping

`TypeMapper.GetMetadata<T>()` only maps properties that carry a `[Column]` or `[PrimaryKey]` attribute. Any property without one — for example, a navigation property like `public List<Order> Orders { get; set; }` — is silently skipped and never generates a column or appears in generated SQL. This keeps the mapper focused purely on persisted scalar data and avoids accidentally trying to map relationships the ORM doesn't support.

---

## Design Notes

- **Parameterised queries everywhere** — no string concatenation of values into SQL, preventing SQL injection.
- **`DBNull.Value` handling** — C# `null` is converted to `DBNull.Value` when writing to the database (required by Npgsql), and `DBNull.Value` is converted back to `null` when reading, so nullable properties round-trip correctly.
- **Single shared connection per `DbContext`** — all `DbSet<T>` instances reuse the same `NpgsqlConnection`. Every command and reader is wrapped in `using` to ensure it's disposed before the next command runs on that connection.
- **`__migrations` tracking table** — created automatically on first `apply`/`list`/`rollback` call; records which migration files have already run so `apply` is always safe to re-run.

---

## Tech Stack

- C# / .NET 8
- [Npgsql](https://www.npgsql.org/) — PostgreSQL driver for .NET
- PostgreSQL
- ADO.NET (raw, no ORM dependency)

---
