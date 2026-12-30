# Peer-review answers

## Project Title

ShopEase

Public repository: [https://github.com/primedecho/ShopEase](https://github.com/primedecho/ShopEase)

## 1. Describe your e-commerce app and its functionalities.

I built ShopEase as a full-stack storefront with a Blazor WebAssembly client and an ASP.NET Core API. Shoppers can browse 14 seeded products, search by name or category, and open product cards that show an image, category, name, and price. Anonymous visitors can view the catalogue. Adding a product requires an account.

After I register or log in, I can add products to a personal cart, review quantities and totals, remove items, and confirm a demonstration order. The cart belongs to the signed-in Identity user and is stored in the MySQL `Shop` database. Demonstration checkout recalculates the total from catalogue prices, saves `Orders` and `OrderItems`, and clears the cart. Checkout does not take payment or collect card details.

The client also keeps a non-sensitive cart snapshot in browser local storage so the cart can reappear after a refresh, then reconciles that snapshot with the server cart. I used the hosted client at `https://localhost:7201` for authenticated work because the authentication cookie is same-origin.

## 2. What were the major challenges you faced, and how did you overcome them?

One early challenge was keeping catalogue prices authoritative. The Blazor client could have sent prices with cart requests, which would have made totals easy to tamper with. I solved that by sending only a product id and quantity. The API loads the catalogue price from MySQL and returns the recalculated cart.

Authentication created a second challenge. Cookie authentication does not work cleanly when the standalone client on port 7202 calls the API on port 7201, because the cookie is `SameSite=Lax`. I hosted the Blazor files from the API so login, cart, and checkout run on one origin. I also replaced the earlier development cart key with the Identity user id.

A later challenge was cart persistence after refresh without treating local storage as the source of truth. I stored a per-user snapshot for faster display, then always reloaded `GET /api/cart` and overwrote cached prices and totals. Logout clears that user's cache entry so another account cannot reuse it.

The final audit also found a setup problem: the API did not load `.env`, so a fresh clone that followed the earlier README could start MySQL and still fail to connect. I added `.env` loading in the API and design-time EF factory, and I updated the README so database credentials, migrations, and tests are described in one place.

## 3. How did you implement key components like business logic, UI/UX, and security?

I put domain rules in `ShopEase.Core`. `Product` stores `ProductID`, `Name`, `Price`, and `Category`, and `FormatDetails()` returns `Product: Laptop | Price: $999.99 | Category: Electronics`. `Cart` stores products in `List<Product>` and implements `AddProduct`, `RemoveProduct`, `DisplayCartItems`, and `CalculateTotal`. `CartService` validates ids and quantities, loads persisted rows into that domain cart, and writes the result through `CartRepository`.

The UI uses `ProductCard.razor` with a required `Product` parameter and `EventCallback<Product>`. The catalogue page handles the callback, and `CartStateService` updates the navigation count, cart page, and live region. Activity 3 added the shared `site.css` design system, CSS Grid layouts, and media queries for mobile, tablet, and desktop. I also added skip-link, labelled controls, visible focus styles, and accessible button names.

Security is based on ASP.NET Core Identity, HTTP-only cookies, antiforgery tokens, server-side validation, parameterized EF Core queries, and per-user cart authorization. I tested those paths with NUnit, `WebApplicationFactory`, bUnit, and a browser journey on the hosted client.

## 4. What security measures did you implement?

I implemented ASP.NET Core Identity so passwords are hashed and never stored in plaintext. Registration and login use shared DTOs with data annotations, and the API repeats product-id and quantity checks in `CartService`. Email values are trimmed and lowercased before lookup.

The authentication cookie is HTTP-only and `SameSite=Lax`. State-changing requests require an antiforgery token in the `X-XSRF-TOKEN` header. Cart and order endpoints read the user id from the authentication claim, so one account cannot request another account's cart or order. Catalogue, cart, and Identity queries use EF Core LINQ rather than concatenated SQL. Blazor encodes product names, search text, and other user-controlled values instead of rendering raw HTML.

I also added security headers, a same-origin Content Security Policy, authentication rate limiting, lockout after five failed logins, and secret storage outside Git. The final `dotnet test ShopEase.slnx` run passed 58 of 58 tests, including authorization, validation, antiforgery, and checkout isolation cases. These measures reduce common risks. They do not make ShopEase production-ready.

## 5. How did you manage state and optimize performance?

I registered `CartStateService` as a scoped Blazor service. It holds the current cart, exposes item count and total, and raises `Changed` so `NavMenu`, catalogue, cart, and checkout can refresh without each page owning a separate cart copy. Concurrent refresh calls share one in-flight request. Components unsubscribe in `Dispose`.

For persistence I used MySQL as the authoritative cart store and browser local storage as a display cache. `LocalStorageCartCache` writes a snapshot under `ShopEase.Cart.{email}` through JavaScript interop. After login or refresh, the client may restore that snapshot, then replaces it with the server cart. I did not store passwords, cookies, or antiforgery tokens in local storage.

Performance work included asynchronous API and database calls, EF Core `AsNoTracking` and projections, catalogue and order indexes, a single cart query for totals, debounced search, lazy-loaded images, and JPEG compression. Locally, the 14 product images fell from 2,544,416 bytes to 280,641 bytes. I recorded those measurements in `docs/activity-5.md` and did not treat them as a production benchmark.

## AI assistance

The course specifies Microsoft Copilot. I did not use Microsoft Copilot as the development environment for this repository. I used Cursor with Grok / Composer to review code, debug failing tests, draft documentation, and check the storefront in the browser.

That assistance helped find concrete defects, including antiforgery filter registration, cart refresh races, catalogue-cache leakage across bUnit tests, debounced-search test timing, and the missing `.env` load on API startup. I verified the resulting behaviour with `dotnet restore`, `dotnet build`, `dotnet test`, database migration checks, and a hosted-client user journey. I did not treat AI output as a substitute for those checks.
