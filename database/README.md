# ShopEase database

Local development uses MySQL 8.4 in Docker Compose. The database name is `Shop`.

## Start MySQL

1. Copy `.env.example` to `.env`.
2. Replace the placeholder passwords with local values.
3. From the repository root:

```powershell
docker compose up -d
```

Compose creates the `Shop` database and the application user from `.env`. Data is stored in the `shopease_mysql_data` volume.

## Connection settings

The API reads credentials from environment variables or .NET user secrets. Do not put real passwords in `appsettings.json`.

Supported settings:

- `ConnectionStrings:ShopEase` or `ConnectionStrings__ShopEase`
- `SHOPEASE_DB_HOST`, `SHOPEASE_DB_PORT`, `SHOPEASE_DB_NAME`, `SHOPEASE_DB_USER`, `SHOPEASE_DB_PASSWORD`

Store the full connection string in user secrets when you prefer that over environment variables:

```powershell
dotnet user-secrets set "ConnectionStrings:ShopEase" "Server=localhost;Port=3306;Database=Shop;User=shopease;Password=<local-password>;SslMode=None;AllowPublicKeyRetrieval=True" --project ShopEase.Api
```

Schema, migrations, and seed data will be added in a later stage. Generated database files stay out of Git.
