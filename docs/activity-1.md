# Activity 1: E-commerce Business Logic

Activity 1 adds the ShopEase product catalogue, shopping cart domain logic, MySQL persistence, development-only cart APIs, and NUnit coverage. Authentication is not part of this stage. Cart writes stay isolated to local development carts until Activity 4.

## Product and Cart classes

`ShopEase.Core.Models.Product` stores:

- `int ProductID`
- `string Name`
- `decimal Price`
- `string Category`

`FormatDetails()` returns the required layout:

```text
Product: Laptop | Price: $999.99 | Category: Electronics
```

`PrintDetails()` writes that line to the console. Prices use `decimal`. Display formatting uses invariant culture so the amount always appears with two decimal places.

`ShopEase.Core.Models.Cart` stores products in `List<Product>` and implements:

- `AddProduct(Product product)`
- `RemoveProduct(int productId)`
- `DisplayCartItems()`
- `CalculateTotal()`

## Business logic

- Adding a product appends it to the cart list.
- Removing a product deletes one matching `ProductID`.
- `CalculateTotal()` sums `decimal` prices. An empty cart returns `0`.
- `DisplayCartItems()` prints `Cart is empty.` when the list has no products. Otherwise it prints each product and the total.
- Invalid product IDs are rejected. IDs must be positive integers. Removing an ID that is not in the cart leaves the cart unchanged.
- Adding a product with a missing name, a non-positive ID, or a negative price is rejected.

### Duplicate products

If the same product is added more than once, the domain cart keeps a separate list entry for each add. The total includes every entry. `RemoveProduct` removes one occurrence, so a product added twice remains once after a single remove.

Database persistence maps those repeated adds onto one `Products` row per development cart and catalogue product. The row stores `Quantity`. Adding the same product again increments quantity. Removing it decrements quantity, and the row is deleted when quantity reaches zero.

## Database structure

The local MySQL database is `Shop`.

| Table | Purpose | Keys and indexes |
| --- | --- | --- |
| `CatalogProducts` | Available catalogue products | Primary key `ProductID`. Indexes on `Name` and `Category`. `Price` is `decimal(18,2)`. |
| `Products` | Persisted cart items required by the assignment | Primary key `CartItemId`. Foreign key `ProductID` to `CatalogProducts.ProductID`. Unique index on (`CartKey`, `ProductID`). Index on `CartKey`. `UnitPrice` is `decimal(18,2)`. |

`CartKey` isolates development carts. Catalogue seed data inserts 14 products across Electronics, Books, Home, Clothing, and Sports.

Blazor WebAssembly never connects to MySQL. All database access goes through ShopEase.Api.

## Dependency injection

`Program.cs` registers:

- `ShopEaseDbContext` with the MySQL provider
- `ICatalogRepository` → `CatalogRepository`
- `ICartRepository` → `CartRepository`
- `ICatalogService` → `CatalogService`
- `ICartService` → `CartService`

`CartService` loads persisted cart rows into the domain `Cart`, applies the required cart methods, and writes the result back through `ICartRepository`. Product prices are read from `CatalogProducts`. Client requests send only a product ID.

On startup the API applies EF Core migrations and seeds the catalogue when it is empty.

## API endpoints

| Method | Route | Result |
| --- | --- | --- |
| `GET` | `/api/products` | Catalogue products |
| `GET` | `/api/products/{id}` | One product, `400` for a non-positive ID, `404` when missing |
| `GET` | `/api/cart` | Development cart contents and total |
| `POST` | `/api/cart/items` | Adds a catalogue product, `201` with the updated cart |
| `DELETE` | `/api/cart/items/{productId}` | Removes one cart occurrence |
| `GET` | `/api/cart/total` | Calculated cart total |

Cart endpoints run only in the Development environment. Outside Development they return `404`, so a shared writable cart is not published.

Each development cart is identified by the `X-ShopEase-Cart-Key` header or the `ShopEase.DevelopmentCart` cookie. A missing key creates a new isolated cart. Shared DTOs live in `ShopEase.Shared`.

## Demonstration

The NUnit demonstration adds a laptop and a wireless mouse, removes the laptop, then prints the remaining item and total:

```text
ShopEase cart demonstration
Product: Wireless Mouse | Price: $24.50 | Category: Electronics
Total: $24.50
```

The same flow was repeated against the running API with an isolated cart key. After adding products 1 and 2 and removing product 1, `GET /api/cart/total` returned `24.50`.

## Testing results

Command:

```powershell
dotnet test ShopEase.slnx
```

Result after the Swagger routing fix:

| Result | Count |
| --- | --- |
| Passed | 20 |
| Failed | 0 |
| Skipped | 0 |
| Total | 20 |

Covered cases:

- Product detail formatting and printing
- Adding two products
- Removing one product
- Calculating the total
- Empty cart behaviour
- Invalid product IDs
- Decimal price calculations
- Duplicate products
- Database persistence and removal against the local MySQL `Shop` database
- API catalogue, cart, and Production cart lock-down

Live API checks against `https://localhost:7201`:

- `GET /api/products` returned 14 seeded products
- `GET /api/products/1` returned Laptop at `999.99`
- Invalid and missing IDs returned `400` and `404`
- Two isolated cart keys did not share items
- A client-supplied price was ignored; USB-C Hub used the catalogue price `39.95`

## AI-assisted debugging and optimization

These issues were reproduced locally, then corrected.

### Stale MySQL volume credentials

Cause: a Docker volume from the earlier Compose check still held the original MySQL user password. A new `.env` password was applied to the container environment, but MySQL does not reset existing users from environment variables after first initialisation. EF Core then failed with access denied for `shopease`.

Solution: recreate the local volume with `docker compose down -v`, start Compose again, and reapply migrations. Local credentials stay in `.env` and user secrets.

### Swagger route conflict with the Blazor fallback

Cause: `MapFallbackToFile("index.html")` and Swagger UI both matched `/swagger` and `/swagger/`. The API returned `500` with `AmbiguousMatchException`. `/swagger/index.html` still worked.

Solution: restrict the SPA fallback to paths outside `api`, `swagger`, `openapi`, and `_framework`. `/swagger` now returns `301` to the Swagger UI page.

### Design-time database name during the failed connection

Cause: the first `dotnet ef database update` ran while MySQL authentication was failing. The provider reported the target database as empty because the connection never opened.

Solution: after the volume and credentials matched, the same migration applied cleanly to `Shop`.

No catalogue prices are accepted from clients. Totals are recalculated from persisted `decimal` unit prices and quantities.
