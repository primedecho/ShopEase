# ShopEase

ShopEase is a full-stack storefront application. Activity 1 adds catalogue products, cart business logic, and MySQL persistence. Activity 2 adds the Blazor catalogue, product cards, shopping cart pages, and navigation. Activity 3 adds the storefront visual design, responsive layout, and accessibility improvements. Activity 4 adds ASP.NET Core Identity, cookie authentication, per-user carts, and request validation. Activity 5 adds cart state caching, demonstration checkout, and performance improvements.

Public repository: [https://github.com/primedecho/ShopEase](https://github.com/primedecho/ShopEase)

## Solution structure

```text
ShopEase/
├── ShopEase.slnx
├── ShopEase.Client/          Standalone Blazor WebAssembly application
├── ShopEase.Api/             ASP.NET Core Web API with controllers
├── ShopEase.Core/            Business logic and domain models
├── ShopEase.Shared/          Shared DTOs and API contracts
├── ShopEase.Tests/           NUnit tests
├── database/                 Local MySQL notes
├── docs/                     Stage notes and screenshots
├── submission/               Later submission materials
├── docker-compose.yml        Local MySQL for the Shop database
├── .env.example              Placeholder environment configuration
└── README.md
```

## Dependency direction

- `ShopEase.Shared` has no project references.
- `ShopEase.Core` references `ShopEase.Shared`.
- `ShopEase.Api` references `ShopEase.Core` and `ShopEase.Shared`.
- `ShopEase.Client` references `ShopEase.Shared`.
- `ShopEase.Tests` references `ShopEase.Api`, `ShopEase.Client`, `ShopEase.Core`, and `ShopEase.Shared`.
- `ShopEase.Api` also references `ShopEase.Client` so the backend can host the Blazor files from the same origin later.

## Technologies

| Area | Choice |
| --- | --- |
| SDK | .NET 11 (`global.json` pins 11.0.101) |
| Client | Standalone Blazor WebAssembly |
| API | ASP.NET Core Web API with controllers |
| API docs | OpenAPI and Swagger UI |
| Persistence | Entity Framework Core 11 with `Microting.EntityFrameworkCore.MySql` 11.0.1 |
| Database | MySQL 8.4, database name `Shop` |
| Tests | NUnit and bUnit |
| Local secrets | Environment variables and .NET user secrets |

Pomelo's MySQL provider currently stops at EF Core 9, and Oracle's `MySql.EntityFrameworkCore` 11 package is still a preview. Microting's provider is the EF Core 11-compatible MySQL package used here.

## Local URLs

| App | HTTPS | HTTP |
| --- | --- | --- |
| API, Swagger, and same-origin client host | https://localhost:7201 | http://localhost:5201 |
| Standalone Blazor client | https://localhost:7202 | http://localhost:5202 |
| MySQL | localhost:3306 | |

Use the hosted client at `https://localhost:7201` for login, registration, and cart operations. Cookie authentication is same-origin, so the standalone client on port 7202 cannot complete authenticated cart requests.

- OpenAPI: [https://localhost:7201/openapi/v1.json](https://localhost:7201/openapi/v1.json)
- Swagger UI: [https://localhost:7201/swagger](https://localhost:7201/swagger)
- Health: [https://localhost:7201/api/health](https://localhost:7201/api/health)

## Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) for local MySQL

## Database credentials

Keep real credentials out of Git. Copy the example file and replace the placeholders:

```powershell
Copy-Item .env.example .env
```

`.env.example` contains placeholder values only. The API reads:

- `ConnectionStrings:ShopEase` from user secrets or `ConnectionStrings__ShopEase`
- `SHOPEASE_DB_HOST`, `SHOPEASE_DB_PORT`, `SHOPEASE_DB_NAME`, `SHOPEASE_DB_USER`, and `SHOPEASE_DB_PASSWORD`

User secrets example:

```powershell
dotnet user-secrets set "Database:Password" "<local-password>" --project ShopEase.Api
```

or:

```powershell
dotnet user-secrets set "ConnectionStrings:ShopEase" "Server=localhost;Port=3306;Database=Shop;User=shopease;Password=<local-password>;SslMode=None;AllowPublicKeyRetrieval=True" --project ShopEase.Api
```

`appsettings.json` stores the server, port, database name, and user. It does not store a password.

## Run locally

Restore and build:

```powershell
dotnet restore ShopEase.slnx
dotnet build ShopEase.slnx
dotnet test ShopEase.slnx
```

Start MySQL:

```powershell
docker compose up -d
```

Start the API:

```powershell
dotnet run --project ShopEase.Api --launch-profile https
```

Start the standalone client in a second terminal:

```powershell
dotnet run --project ShopEase.Client --launch-profile https
```

Start MySQL and configure database credentials before starting the API. On startup the API applies migrations and seeds the catalogue. Cart endpoints require a signed-in user.

## Same-origin hosting

`ShopEase.Api` is prepared to serve the Blazor client from the same origin. After the API starts, open [https://localhost:7201](https://localhost:7201) to load the hosted client files. `/api`, `/openapi`, and `/swagger` stay on the API routes. Unknown client routes fall back to `index.html`.

Open [https://localhost:7201](https://localhost:7201) to register, log in, and manage a cart. The standalone client remains useful for anonymous catalogue work, but authenticated requests need the hosted origin.

## Activity 1

Activity 1 implements product and cart business logic, the `CatalogProducts` and `Products` tables, repository and service layers, and cart APIs. See [docs/activity-1.md](docs/activity-1.md).

Useful local endpoints:

- Catalogue: [https://localhost:7201/api/products](https://localhost:7201/api/products)
- Cart: [https://localhost:7201/api/cart](https://localhost:7201/api/cart)
- Swagger UI: [https://localhost:7201/swagger](https://localhost:7201/swagger)

## Activity 2

Activity 2 adds the Blazor storefront: `ProductCard`, the product catalogue, the shopping cart page, typed API services, and navigation. See [docs/activity-2.md](docs/activity-2.md).

Open the standalone client at [https://localhost:7202](https://localhost:7202) or the hosted client at [https://localhost:7201](https://localhost:7201). Start the API first so the catalogue and cart can load.

## Activity 3

Activity 3 adds the ShopEase visual identity, responsive catalogue and cart layouts, local product imagery, search and category filtering, and accessibility improvements. See [docs/activity-3.md](docs/activity-3.md).

## Activity 4

Activity 4 adds registration, login, logout, cookie authentication, antiforgery protection, per-user carts, and server-side validation. See [docs/activity-4.md](docs/activity-4.md).

Open the hosted client at [https://localhost:7201](https://localhost:7201). Register with a unique email and a password that has at least 8 characters, including uppercase, lowercase, a number, and a symbol.

## Activity 5

Activity 5 adds `CartStateService` notifications, per-user local storage of a non-sensitive cart snapshot, demonstration checkout, and measured performance work. See [docs/activity-5.md](docs/activity-5.md).

Open the hosted client at [https://localhost:7201](https://localhost:7201). After login, add products, review the cart, and confirm a demonstration order. Checkout does not take payment.

## Planned development activities

1. Domain models, shared contracts, MySQL persistence, and cart APIs
2. Blazor product components, catalogue, cart events, and navigation
3. UI/UX design, responsive styling, and accessibility
4. Authentication, input validation, and application security
5. State management, persistence, and performance optimization

Details are in [docs/planned-activities.md](docs/planned-activities.md).

## Git

`.gitignore` excludes build output, user secrets, `.env`, generated database files, and other local artifacts.
