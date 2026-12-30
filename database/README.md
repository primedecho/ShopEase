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

The API loads `.env` from the repository root on startup, then reads credentials from environment variables or .NET user secrets. Do not put real passwords in `appsettings.json`.

Supported settings:

- `ConnectionStrings:ShopEase` or `ConnectionStrings__ShopEase`
- `SHOPEASE_DB_HOST`, `SHOPEASE_DB_PORT`, `SHOPEASE_DB_NAME`, `SHOPEASE_DB_USER`, `SHOPEASE_DB_PASSWORD`

Store the full connection string in user secrets when you prefer that over environment variables:

```powershell
dotnet user-secrets set "ConnectionStrings:ShopEase" "Server=localhost;Port=3306;Database=Shop;User=shopease;Password=<local-password>;SslMode=None;AllowPublicKeyRetrieval=True" --project ShopEase.Api
```

The database contains:

- `CatalogProducts` for catalogue items
- `Products` for persisted cart items owned by Identity users
- `Orders` and `OrderItems` for demonstration checkout
- ASP.NET Core Identity tables, including `AspNetUsers`

Apply migrations with:

```powershell
dotnet ef database update --project ShopEase.Api
```

The API also applies migrations and seeds at least twelve catalogue products on startup. Generated database files stay out of Git. If Compose reports an access denied error after the `.env` password changes, recreate the local volume with `docker compose down -v` and start MySQL again.
