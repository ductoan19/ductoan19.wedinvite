# infra/

Local **development** dependencies. Nothing here is used in production —
the deployment compose file lives at the repo root.

## MSSQL

```bash
docker compose -f infra/docker-compose.dev.yml up -d
docker compose -f infra/docker-compose.dev.yml logs -f mssql
docker compose -f infra/docker-compose.dev.yml down      # keeps data
docker compose -f infra/docker-compose.dev.yml down -v   # wipes data
```

Bound to `127.0.0.1:14330` so it can't collide with a local SQL Server
install and isn't reachable from the network. Override the password with
`MSSQL_SA_PASSWORD` in `infra/.env` if you like.

Connection string for `appsettings.Development.json`:

```
Server=127.0.0.1,14330;Database=Wedding;User Id=sa;Password=Local_Dev_P4ssw0rd!;TrustServerCertificate=True;Encrypt=False
```

The database itself is created by `dotnet ef database update` — the
container only needs to be healthy first:

```bash
docker compose -f infra/docker-compose.dev.yml up -d --wait
dotnet ef database update
```
