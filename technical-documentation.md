# Invoice Engine – Technical Documentation

For the business problem and the Strategy-pattern rationale, see [readme.md](readme.md).

## 1. Tech stack

| Area | Technology |
|---|---|
| Runtime | .NET 8, ASP.NET Core Minimal APIs |
| Routing | Carter (`ICarterModule`) |
| CQRS / pipeline | MediatR (with `LoggingBehavior` and `ValidationBehavior`) |
| Validation | FluentValidation |
| Persistence | EF Core 8, SQL Server |
| API docs | Swagger (Swashbuckle), available in the `Development` environment |
| Tests | xUnit, Testcontainers (MsSql), Respawn |
| Containers | Docker, Docker Compose |
| CI | GitHub Actions (`.github/workflows/ci-cd.yml`) |

## 2. Solution structure

```
InvoiceEngine.API/                    Web API (vertical-slice architecture)
  Abstractions/                       Cqrs, Result and Error abstractions
  Behaviors/                          MediatR pipeline behaviors
  Database/                           DbContext, entities, configurations, migrations
  Extensions/                         DI and configuration extensions
  Features/Invoices/
    Create/                           POST api/invoices (command, handler, validator, endpoint)
    GetById/                          GET  api/invoices/{id} (query, handler, endpoint)
    Strategies/                       One strategy per incoterm (EXW, CIF, FOB, Custom)
InvoiceEngine.API.UnitTests/          Unit tests (validators, strategies, ...)
InvoiceEngine.API.IntegrationTests/   End-to-end tests against a real SQL Server container
Dockerfile                            Multi-stage image of the API
docker-compose.yml                    API + SQL Server
```

Each feature lives in its own folder and contains everything it needs (request, command/query, handler, validator, endpoint). Request handling flows as:

`Endpoint → Request.ToCommand() → MediatR (Logging → Validation behaviors) → Handler → Result<T> → HTTP response`

Handlers return a `Result` instead of throwing for expected failures. The endpoints translate a failure to `400 Bad Request` with the error.

## 3. API endpoints

| Method | Route | Description |
|---|---|---|
| `POST` | `/api/invoices` | Creates an invoice and calculates obligations by incoterm |
| `GET` | `/api/invoices/{id}` | Returns an invoice by id |

The interactive documentation, where requests can be tried out, is at `/swagger` (Development only).

## 4. Configuration

| Key | Description |
|---|---|
| `ConnectionStrings:DefaultDb` | SQL Server connection string. The default in `appsettings.json` targets LocalDB. |
| `Database:MigrateOnStartup` | When `true`, applies EF Core migrations at startup. Disabled by default and enabled in Docker Compose. |

In ASP.NET Core, the `:` separator is written as `__` in environment variables (for example `ConnectionStrings__DefaultDb`).

## 5. Running with Docker

Requirements: Docker with Compose v2.

```bash
docker compose up --build
```

| Service | Image | Port | Notes |
|---|---|---|---|
| `db` | `mcr.microsoft.com/mssql/server:2022-latest` | `1433` | Data persisted in the `sqldata` volume. Healthcheck runs `sqlcmd SELECT 1`. |
| `api` | built from `Dockerfile` | `8080` | Starts after `db` is healthy and applies migrations on startup. |

- Swagger: <http://localhost:8080/swagger>
- Example call: `GET http://localhost:8080/api/invoices/1`

### Changing the database password

The password is read from `DB_PASSWORD`. If it is not set, the development default from `docker-compose.yml` is used. Do not use that default outside local development.

```powershell
$env:DB_PASSWORD = "YourStrong!Passw0rd"
docker compose up --build
```

### Useful commands

```bash
docker compose logs -f api      # follow API logs
docker compose down             # stop containers (keeps data)
docker compose down -v          # stop and delete the database volume
```

### Image details

The `Dockerfile` has two stages. The `sdk:8.0` stage restores (cached separately from source) and publishes. The `aspnet:8.0` stage contains only the published output and listens on `http://+:8080`. Only the API project is copied into the build context, so test projects are not part of the image. `.dockerignore` excludes `bin/`, `obj/`, `.vs/`, `.git/`, `.github/` and `*.md`.

## 6. Running locally without Docker

Requirements: .NET 8 SDK and SQL Server (LocalDB works with the default connection string).

```bash
dotnet run --project InvoiceEngine.API
```

Apply migrations manually if needed:

```bash
dotnet ef database update --project InvoiceEngine.API
```

Launch profiles are defined in `Properties/launchSettings.json` (for example `http://localhost:5112`).

## 7. Database migrations

Migrations are in `InvoiceEngine.API/Database/Migrations`.

```bash
dotnet ef migrations add <Name> --project InvoiceEngine.API --output-dir Database/Migrations
dotnet ef database update --project InvoiceEngine.API
```

## 8. Testing

```bash
dotnet test InvoiceEngine.API.UnitTests
dotnet test InvoiceEngine.API.IntegrationTests
```

- **Unit tests** need no external dependencies.
- **Integration tests** need a running Docker daemon. `IntegrationTestWebAppFactory` starts a SQL Server container with Testcontainers, applies migrations, and uses Respawn to reset the data between tests (the `__EFMigrationsHistory` table is kept). The first run pulls `mcr.microsoft.com/mssql/server:2019-latest`.

## 9. CI

`.github/workflows/ci-cd.yml` runs on pushes and pull requests to `main`: restore, build (Release), unit tests, integration tests. Integration tests work on the GitHub-hosted `ubuntu-latest` runner because it includes Docker.

## 10. Extending the system (new incoterm)

1. Add a value to `Enums/IncotermRule.cs`.
2. Implement `IIncotermRuleObligationStrategy` in `Features/Invoices/Strategies/`.
3. Register it in `RegisterInvoiceDependencies` (`Features/Invoices/Shared/DependencyInjection.cs`).
4. Add unit tests for the new strategy.

No existing strategy or `if`/`switch` logic needs to change.

## 11. Troubleshooting

| Problem | Solution |
|---|---|
| `api` cannot connect to the database | Check `docker compose ps`. `db` can take up to about 30s to become healthy. |
| SQL Server container exits immediately | The SA password must meet complexity rules (8+ characters with upper/lower case, digits and symbols). SQL Server also needs about 2 GB of RAM for Docker. |
| Port `1433` or `8080` already in use | Change the left side of the port mapping in `docker-compose.yml`. |
| Integration tests fail on start | Make sure the Docker daemon is running. |
| Reset the database | `docker compose down -v` and start again. |
