# ShopEase architecture

ShopEase is split into a Blazor WebAssembly client, an ASP.NET Core API, a domain library, shared contracts, and a MySQL database named `Shop`. The API also hosts the compiled Blazor files so authentication cookies stay same-origin.

```mermaid
flowchart TB
    subgraph Client["ShopEase.Client"]
        Pages[Razor pages and ProductCard]
        State[CartStateService]
        Cache[LocalStorageCartCache]
        Http[Typed API services]
    end

    subgraph Api["ShopEase.Api"]
        Controllers[Controllers]
        Services[Catalog, cart, and checkout services]
        Repos[Repositories]
        Ef[ShopEaseDbContext]
        Identity[ASP.NET Core Identity]
    end

    Db[(MySQL Shop)]

    Pages --> State
    State --> Cache
    State --> Http
    Http --> Controllers
    Controllers --> Services
    Controllers --> Identity
    Services --> Repos
    Repos --> Ef
    Identity --> Ef
    Ef --> Db
```

## Blazor components

The client pages are:

- `Home.razor` for the storefront introduction
- `Products.razor` for catalogue search, category filtering, and product cards
- `ProductCard.razor` for one product, a `Product` parameter, and `EventCallback<Product> OnAddToCart`
- `Cart.razor` for quantities, line totals, remove actions, and a link to demonstration checkout
- `Checkout.razor` for cart review and order confirmation start
- `OrderConfirmation.razor` for a saved demonstration order
- `Login.razor` and `Register.razor` for Identity forms
- `NavMenu.razor` for Home, Products, cart count, login, register, and logout

`ProductCard` does not call HTTP or the database. The parent catalogue page handles Add to Cart. Anonymous shoppers are sent to login. Signed-in shoppers call `CartStateService`.

`MainLayout` provides the skip link, main landmark, footer, and a polite live region for cart announcements. Components that subscribe to `CartStateService.Changed` or authentication-state changes unsubscribe in `Dispose`.

## API controllers

Controllers stay thin. They read the authenticated user id, call a service, and return DTOs.

| Controller | Responsibility |
| --- | --- |
| `HealthController` | Anonymous liveness payload |
| `ProductsController` | Catalogue reads |
| `AuthController` | Antiforgery token, register, login, logout, current user |
| `CartController` | Authenticated cart reads and writes |
| `CheckoutController` | Demonstration checkout and order reads |

Unmatched `/api/*` routes return 404 instead of the Blazor fallback page. Client routes fall back to `index.html`.

## Service layer

`ShopEase.Core` holds catalogue and cart rules that do not depend on ASP.NET Core or MySQL.

- `CatalogService` returns catalogue products through `ICatalogRepository`
- `CartService` validates product ids and quantities, loads the domain `Cart`, applies add and remove rules, and writes through `ICartRepository`
- `CheckoutService` lives in the API because it needs the EF Core transaction that creates an order and clears cart rows together

`CartService` loads persisted cart rows into `ShopEase.Core.Models.Cart`, which stores `List<Product>` and implements `AddProduct`, `RemoveProduct`, `DisplayCartItems`, and `CalculateTotal`.

## Repository layer

Repositories are the only API types that query `ShopEaseDbContext` for catalogue and cart data.

- `CatalogRepository` uses `AsNoTracking` and projects `ProductID`, `Name`, `Price`, and `Category`
- `CartRepository` reads cart rows with catalogue joins, uses current catalogue prices, and updates quantity on add or remove

Checkout reads cart rows and catalogue prices inside one transaction, then inserts `Orders` and `OrderItems`.

## Domain models

`ShopEase.Core.Models.Product` stores `ProductID`, `Name`, `Price`, and `Category`. `FormatDetails()` returns:

```text
Product: Laptop | Price: $999.99 | Category: Electronics
```

`Cart` keeps products in a private `List<Product>`. Adding the same product twice stores two entries in the domain cart. Persistence maps those adds onto one `Products` row with a quantity.

`CartLine` and `CartOperationResult` carry persistence and validation results between the service and repository layers. The Blazor client has its own `Product` model with an optional `ImageUrl` for local catalogue images.

## DTOs

`ShopEase.Shared` contains the contracts used by both the API and the client:

- `ProductDto`
- `CartDto`, `CartItemDto`, `CartTotalDto`
- `AddCartItemRequest`
- `RegisterRequest`, `LoginRequest`, `UserDto`, `AntiforgeryTokenDto`
- `OrderDto`, `OrderItemDto`
- `ApiErrorDto`

The client maps `ProductDto` to its UI model and attaches local image paths. Cart and order pages display DTO prices and totals returned by the API.

## Entity Framework Core

`ShopEaseDbContext` inherits `IdentityDbContext<IdentityUser>` and maps:

- `CatalogProducts`
- `Products` cart rows, with `UserId` and a unique index on (`UserId`, `ProductID`)
- `Orders` and `OrderItems`

Read queries for catalogue, cart, and order confirmation use `AsNoTracking` where the API only needs to return data. Migrations create the schema. On startup the API calls `MigrateAsync` and seeds 14 catalogue products when the catalogue is empty.

The design-time factory and the running API both load `.env` when present, then resolve the connection string from user secrets, environment variables, or configuration. `appsettings.json` does not contain a password.

## MySQL

Docker Compose starts MySQL 8.4 and creates the `Shop` database. Catalogue seed data covers Electronics, Books, Home, Clothing, and Sports. Cart rows and demonstration orders belong to Identity user ids. The Blazor client never opens a MySQL connection.

## ASP.NET Core Identity

Identity stores users in `AspNetUsers` and related tables. `UserManager<IdentityUser>` creates accounts and hashes passwords. `SignInManager<IdentityUser>` issues and clears the `ShopEase.Auth` cookie.

Cookie settings:

- HTTP-only
- `SameSite=Lax`
- `Secure=SameAsRequest` in Development, `Always` otherwise
- Sliding expiration of 8 hours

Login failures use a generic error. Five failed attempts lock the account for 5 minutes.

## Dependency injection

API registrations include:

- `ShopEaseDbContext`
- Identity and cookie authentication
- `ICatalogRepository` / `CatalogRepository`
- `ICartRepository` / `CartRepository`
- `ICatalogService` / `CatalogService`
- `ICartService` / `CartService`
- `CheckoutService`
- Controllers, antiforgery, rate limiting, and OpenAPI

Client registrations include:

- `HttpClient` with the API or same-origin base address
- `AntiforgeryService`, `AuthApiService`, `CookieAuthenticationStateProvider`
- `ProductApiService`, `CartApiService`, `CheckoutApiService`
- `ICartCache` / `LocalStorageCartCache`
- `CartStateService`

In Blazor WebAssembly, scoped services live for the lifetime of the app in the browser tab.

## Authentication and authorization

Catalogue endpoints stay anonymous. Cart, checkout, and order endpoints require authentication. Ownership comes from `ClaimTypes.NameIdentifier`. The client cannot choose another user's cart by sending a user id.

State-changing requests require the `X-XSRF-TOKEN` header. The client fetches that token from `GET /api/auth/antiforgery`. Cookie events return 401 or 403 instead of redirecting API callers to a login page.

The hosted client at `https://localhost:7201` is the authentication path. The standalone client at `https://localhost:7202` can browse the catalogue, but it cannot complete cookie-authenticated cart requests.

## Local storage and state synchronization

`CartStateService` is the in-memory source for the current cart display. After a successful API response it stores a snapshot in `localStorage` under `ShopEase.Cart.{normalized-email}`. The snapshot contains item ids, names, prices, quantities, line totals, and the cart total. It does not contain passwords, cookies, or antiforgery tokens.

Synchronization order:

1. Identify the current user
2. Restore that user's cached snapshot if present and valid
3. Load the server cart
4. Replace displayed prices and totals with the server values
5. Write the server cart back to the cache

Invalid JSON, a mismatched user key, or a snapshot older than seven days is discarded. Logout clears the current user's cache entry. A second account uses a different key and receives its own server cart.

Demonstration checkout posts to `/api/checkout`. The server recalculates the total, saves the order, and clears the cart in one transaction. The client then applies an empty cart and opens the confirmation page.

Checkout is a demonstration only. ShopEase does not process payment.
