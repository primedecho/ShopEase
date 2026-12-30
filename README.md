# ShopEase

ShopEase is a full-stack e-commerce storefront built with Blazor WebAssembly, ASP.NET Core, Entity Framework Core, and MySQL. Shoppers can browse a catalogue, register, manage a personal cart, and confirm a **demonstration checkout**. Checkout records an order in MySQL. It does **not** take payment, collect card details, or talk to a payment processor.

Public repository: [https://github.com/primedecho/ShopEase](https://github.com/primedecho/ShopEase)

## Key functionalities

- Catalogue of 14 seeded products with search and category filters
- Product cards with images, prices, categories, and Add to Cart
- Registration, login, and logout with ASP.NET Core Identity
- Per-user shopping cart stored in MySQL
- Cart totals calculated from current catalogue prices
- Browser local storage of a non-sensitive cart snapshot, reconciled with the server
- Demonstration checkout, order confirmation, and cart clearing
- Responsive layouts for mobile, tablet, and desktop
- Automated NUnit and bUnit tests

## Screenshots

Desktop home:

![ShopEase home page on desktop](docs/screenshots/final-desktop-home.png)

Desktop catalogue:

![ShopEase product catalogue on desktop](docs/screenshots/final-desktop-products.png)

Desktop cart:

![ShopEase shopping cart on desktop](docs/screenshots/final-desktop-cart.png)

Desktop demonstration checkout:

![ShopEase demonstration checkout on desktop](docs/screenshots/final-desktop-checkout.png)

Desktop order confirmation:

![ShopEase demonstration order confirmation on desktop](docs/screenshots/final-desktop-confirmation.png)

Tablet catalogue:

![ShopEase product catalogue on tablet](docs/screenshots/final-tablet-products.png)

Mobile home and catalogue:

![ShopEase home page on mobile](docs/screenshots/final-mobile-home.png)

![ShopEase product catalogue on mobile](docs/screenshots/final-mobile-products.png)

## Architecture diagram

```mermaid
flowchart LR
    Browser[Blazor WebAssembly client]
    Api[ASP.NET Core API]
    Identity[ASP.NET Core Identity]
    Cache[Browser local storage]
    Db[(MySQL Shop)]

    Browser -->|HTTPS JSON and cookies| Api
    Browser --> Cache
    Api --> Identity
    Api --> Db
```

The Blazor client never connects to MySQL. Catalogue, cart, authentication, and demonstration checkout all go through the API. More detail is in [docs/architecture.md](docs/architecture.md).

## Project structure

```text
ShopEase/
├── ShopEase.slnx
├── ShopEase.Client/          Blazor WebAssembly storefront
├── ShopEase.Api/             ASP.NET Core Web API and same-origin host
├── ShopEase.Core/            Product, Cart, and service logic
├── ShopEase.Shared/          DTOs shared by client and API
├── ShopEase.Tests/           NUnit and bUnit tests
├── database/                 Local MySQL notes
├── docs/                     Activity notes, architecture, screenshots
├── submission/               Peer-review PDFs and answers
├── docker-compose.yml        Local MySQL 8.4 for the Shop database
├── .env.example              Placeholder environment configuration
└── README.md
```

## Technology stack

| Area | Choice |
| --- | --- |
| SDK | .NET 11 (`global.json` pins 11.0.101) |
| Client | Standalone Blazor WebAssembly |
| API | ASP.NET Core Web API with controllers |
| Authentication | ASP.NET Core Identity with HTTP-only cookies |
| Persistence | Entity Framework Core 11 with `Microting.EntityFrameworkCore.MySql` 11.0.1 |
| Database | MySQL 8.4, database name `Shop` |
| Tests | NUnit, bUnit, and `WebApplicationFactory` |
| Local secrets | `.env`, environment variables, and .NET user secrets |

Pomelo's MySQL provider currently stops at EF Core 9, and Oracle's `MySql.EntityFrameworkCore` 11 package is still a preview. Microting's provider is the EF Core 11-compatible MySQL package used here.

## Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) for local MySQL
- Git

## Database configuration

Keep real credentials out of Git. Copy the example file and replace the placeholders:

```powershell
Copy-Item .env.example .env
```

`.env.example` contains placeholder values only. After you copy it, set unique local passwords for `MYSQL_ROOT_PASSWORD`, `MYSQL_PASSWORD`, and `SHOPEASE_DB_PASSWORD`.

The API loads `.env` from the repository root on startup. It also accepts:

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

The `Shop` database contains:

- `CatalogProducts` for catalogue items
- `Products` for persisted cart items owned by Identity users
- `Orders` and `OrderItems` for demonstration checkout
- ASP.NET Core Identity tables, including `AspNetUsers`

## Local installation instructions

Restore, build, and test:

```powershell
dotnet restore ShopEase.slnx
dotnet build ShopEase.slnx
```

Start MySQL, then run tests. Tests need the `Shop` database:

```powershell
docker compose up -d
dotnet test ShopEase.slnx
```

Start the API. It applies migrations, seeds the catalogue, and hosts the Blazor client:

```powershell
dotnet run --project ShopEase.Api --launch-profile https
```

Open [https://localhost:7201](https://localhost:7201). That is the supported path for login, cart, and demonstration checkout.

Optional standalone client, useful for anonymous catalogue work:

```powershell
dotnet run --project ShopEase.Client --launch-profile https
```

The standalone client runs at [https://localhost:7202](https://localhost:7202). Cookie authentication is same-origin, so authenticated cart requests need the hosted origin on port 7201.

| App | HTTPS | HTTP |
| --- | --- | --- |
| API, Swagger, and hosted client | https://localhost:7201 | http://localhost:5201 |
| Standalone Blazor client | https://localhost:7202 | http://localhost:5202 |
| MySQL | localhost:3306 | |

If Compose reports an access denied error after the `.env` password changes, the existing Docker volume still holds the original MySQL user password. Recreate the local volume with `docker compose down -v` and start MySQL again.

## Authentication implementation

Registration and login use custom controllers and ASP.NET Core Identity:

- `POST /api/auth/register`
- `POST /api/auth/login`
- `POST /api/auth/logout`
- `GET /api/auth/me`
- `GET /api/auth/antiforgery`

A successful register or login sets the HTTP-only `ShopEase.Auth` cookie. The Blazor client asks `GET /api/auth/me` and never stores the cookie, password, or antiforgery token in `localStorage`.

Passwords must be at least 8 characters and include uppercase, lowercase, a number, and a symbol. Identity hashes passwords before writing `AspNetUsers`.

## API documentation

Development OpenAPI and Swagger:

- OpenAPI: [https://localhost:7201/openapi/v1.json](https://localhost:7201/openapi/v1.json)
- Swagger UI: [https://localhost:7201/swagger](https://localhost:7201/swagger)
- Health: [https://localhost:7201/api/health](https://localhost:7201/api/health)

| Method | Route | Auth | Purpose |
| --- | --- | --- | --- |
| `GET` | `/api/health` | Anonymous | Liveness check |
| `GET` | `/api/products` | Anonymous | Catalogue |
| `GET` | `/api/products/{id}` | Anonymous | One product |
| `GET` | `/api/auth/antiforgery` | Anonymous | Antiforgery request token |
| `POST` | `/api/auth/register` | Anonymous | Create an account and sign in |
| `POST` | `/api/auth/login` | Anonymous | Sign in |
| `POST` | `/api/auth/logout` | Cookie | Sign out |
| `GET` | `/api/auth/me` | Cookie | Current user email |
| `GET` | `/api/cart` | Required | Current user's cart |
| `GET` | `/api/cart/total` | Required | Current user's cart total |
| `POST` | `/api/cart/items` | Required | Add a product by id |
| `DELETE` | `/api/cart/items/{productId}` | Required | Remove one quantity |
| `POST` | `/api/checkout` | Required | Create a demonstration order and clear the cart |
| `GET` | `/api/orders/{orderId}` | Required | Read the signed-in user's order |

Cart writes send a product id and quantity. The API ignores client prices and recalculates totals from `CatalogProducts`.

## State management

`CartStateService` holds the current cart, item count, and total, and notifies subscribed components when state changes. `LocalStorageCartCache` stores a per-user snapshot in `localStorage` through JavaScript interop. After login or refresh, the client may show the cached snapshot, then replaces it with the authenticated server cart. Server prices and totals always win. Logout clears that user's cache entry. MySQL remains the authoritative store.

## Security measures

- ASP.NET Core Identity password hashing
- HTTP-only authentication cookies
- Antiforgery tokens on state-changing requests
- Server-side validation of registration, login, product ids, and quantities
- EF Core parameterized queries
- Blazor encoding of product, cart, and search text
- Cart and order access limited to the signed-in Identity user
- Security headers, including a same-origin Content Security Policy
- Rate limiting on authentication endpoints
- Secrets kept out of Git

These controls reduce common risks. They do not make the application production-ready.

## Performance optimizations

- Asynchronous API and database calls
- EF Core `AsNoTracking` and projections on read queries
- Indexes on catalogue, cart, and order lookup columns
- Coalesced cart refresh requests
- Debounced catalogue search
- Compressed product JPEGs
- Lazy-loaded product and cart images

Measured locally during Activity 5: product images fell from 2,544,416 bytes to 280,641 bytes. See [docs/activity-5.md](docs/activity-5.md).

## Testing instructions

Start MySQL first, then:

```powershell
dotnet test ShopEase.slnx
```

The suite covers domain cart rules, persistence, API authorization, validation, checkout, cart state, and Blazor components. The final audit recorded **58 passed, 0 failed**.

Manual checks should use [https://localhost:7201](https://localhost:7201): browse anonymously, confirm Add to Cart redirects to login, register, add products, refresh the cart, complete demonstration checkout, log out, and confirm another account cannot see the previous cart.

## Known limitations

- Checkout is a demonstration. It does not process payment or collect card details.
- There is no inventory, tax, shipping, or order fulfilment workflow.
- Authenticated cart and checkout require the hosted same-origin client.
- The standalone client on port 7202 cannot send the Lax authentication cookie to the API.
- Local HTTPS uses the development certificate.
- This capstone is not a production deployment.

## Activity notes

- [Activity 1](docs/activity-1.md): domain models, MySQL persistence, and cart APIs
- [Activity 2](docs/activity-2.md): Blazor components and cart events
- [Activity 3](docs/activity-3.md): responsive design and accessibility
- [Activity 4](docs/activity-4.md): Identity, validation, and security
- [Activity 5](docs/activity-5.md): state, persistence, checkout, and performance
- [Architecture](docs/architecture.md)

## Git

`.gitignore` excludes build output, user secrets, `.env`, generated database files, and other local artifacts.
