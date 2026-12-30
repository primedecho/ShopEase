# Activity 4: Authentication, Input Validation and Application Security

Activity 4 adds ASP.NET Core Identity, cookie authentication, per-user cart authorization, request validation, and the security controls required for same-origin hosting. The Blazor client and API run together at `https://localhost:7201`. MySQL remains the store for Identity users and cart rows. This stage does not make the application production-ready.

## Activity 3 review

The storefront already provided catalogue browsing, cart pages, and responsive styling. Cart access still used a temporary development cart key in `localStorage` and the `X-ShopEase-Cart-Key` header. That mechanism is removed. Anonymous visitors can browse products. Cart reads and writes now require an authenticated Identity user.

## ASP.NET Core Identity

`ShopEase.Api` uses ASP.NET Core Identity with Entity Framework Core and MySQL:

- `ShopEaseDbContext` inherits `IdentityDbContext<IdentityUser>`
- Identity tables are created by the `IdentityAndUserCarts` migration
- `UserManager<IdentityUser>` creates accounts and hashes passwords
- `SignInManager<IdentityUser>` issues and clears the authentication cookie

The API exposes:

| Method | Route | Purpose |
| --- | --- | --- |
| `GET` | `/api/auth/antiforgery` | Issue an antiforgery request token |
| `POST` | `/api/auth/register` | Create an account and sign in |
| `POST` | `/api/auth/login` | Sign in |
| `POST` | `/api/auth/logout` | Sign out |
| `GET` | `/api/auth/me` | Return the current user email |

Registration and login use custom controllers and shared DTOs rather than `MapIdentityApi`, so validation, antiforgery, and lockout can be applied in one place.

## Authentication versus authorization

Authentication answers who the caller is. After a successful login or registration, the API sets the `ShopEase.Auth` cookie and `GET /api/auth/me` returns the signed-in email.

Authorization answers what that caller may do. Catalogue endpoints stay anonymous. Every `/api/cart` endpoint requires authentication. Cart ownership comes from the authenticated Identity user id in `ClaimTypes.NameIdentifier`. The client cannot choose another user's cart by sending a user id or cart key.

## Cookie-based authentication

Authentication uses an HTTP-only cookie:

- Cookie name: `ShopEase.Auth`
- `HttpOnly`: true
- `SameSite`: Lax
- `Secure`: `SameAsRequest` in Development, `Always` otherwise
- Sliding expiration: 8 hours

The Blazor client never stores the cookie, password, or antiforgery token in `localStorage`. `CookieAuthenticationStateProvider` asks `GET /api/auth/me` and builds the Blazor authentication state from that response. Cookie authentication requires the hosted same-origin client. The standalone client on port 7202 cannot send the Lax authentication cookie to the API.

## Password hashing

Identity hashes passwords with its built-in hasher before writing `AspNetUsers.PasswordHash`. The application never stores plaintext passwords. Configured password rules:

- At least 8 characters
- Uppercase, lowercase, digit, and non-alphanumeric character required

Account lockout is enabled for new users. Five failed sign-in attempts lock the account for 5 minutes.

## Server-side input validation

Shared request DTOs carry data annotations:

- `RegisterRequest`: email, password length, password confirmation
- `LoginRequest`: email and password
- `AddCartItemRequest`: product id at least 1, quantity 1 to 99

`[ApiController]` rejects invalid models before controller logic runs. `CartService` repeats product id and quantity checks. Email values are trimmed and lowercased before Identity lookup. Product ids that are not positive integers are rejected. Client-supplied prices and totals are ignored; the API loads catalogue prices and recalculates totals.

The Blazor login and register pages use `EditForm`, `DataAnnotationsValidator`, `ValidationSummary`, and `ValidationMessage`. Frontend validation improves feedback. The API still validates every request.

## SQL injection prevention

Cart, catalogue, and Identity queries use EF Core LINQ. Those queries are parameterized. The application does not concatenate user input into SQL. Product route values are constrained to integers.

## XSS prevention

Blazor renders product names, categories, emails, and search text as encoded text. The client does not use `MarkupString` or raw HTML for user-controlled values. Catalogue responses are JSON. A restrictive Content Security Policy limits script and frame sources to the same origin.

## Antiforgery protection

State-changing requests require antiforgery protection through a global `AutoValidateAntiforgeryToken` filter. The Blazor client:

1. Calls `GET /api/auth/antiforgery`
2. Sends the request token in the `X-XSRF-TOKEN` header
3. Relies on the HTTP-only `ShopEase.Antiforgery` cookie

Login, registration, logout, and cart writes are covered. Missing or invalid tokens return HTTP 400. Safe `GET` requests do not require the header.

## Per-user cart ownership

Cart rows in `Products` now store `UserId` with a foreign key to `AspNetUsers`. The unique index is (`UserId`, `ProductID`). The migration deletes leftover Activity 1 development cart rows before dropping `CartKey`.

Logged-in users can read and change only the cart that belongs to their Identity id. One user cannot see another user's items.

## Other security controls

- HTTPS redirection is enabled. Production also enables HSTS.
- CORS is unused unless Development configuration lists explicit origins, and credentialed CORS is never opened to arbitrary origins.
- Security headers include `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`, and a Content Security Policy.
- Authentication endpoints use a fixed-window rate limit: 30 requests per minute per IP outside Development.
- Production responses hide exception details and do not publish Swagger by default.
- Connection strings and passwords stay in user secrets or environment variables.

## Security test results

`dotnet test ShopEase.slnx` passed 53 of 53 tests after Activity 4.

Covered cases include:

- Successful and invalid registration
- Successful and failed login
- Logout clearing `/api/auth/me` and cart access
- Anonymous add-to-cart and cart reads returning 401
- Two users receiving isolated carts
- Invalid product ids and quantities
- SQL injection strings on login, registration, and product routes
- XSS strings rejected or kept out of executable markup
- Missing or invalid antiforgery tokens on register, login, cart add, and logout
- Client-supplied prices ignored
- Security headers present on API responses
- Production cart access requiring authentication and Swagger not returning 200

`dotnet list ShopEase.slnx package --vulnerable --include-transitive` reported no vulnerable packages from the configured NuGet sources at the time of the review.

Browser checks on `https://localhost:7201` confirmed anonymous catalogue browsing, redirect to login on add-to-cart, registration, add to cart, cart totals, logout, blocked anonymous cart access, and login restoring the same user's cart. Passwords and authentication cookies were not written to `localStorage`.

## AI-assisted security review

The implementation was reviewed against the official ASP.NET Core Identity, cookie authentication, and antiforgery documentation for the installed SDK. The review found and corrected:

- `AddControllers()` did not register `AutoValidateAntiforgeryTokenAuthorizationFilter`; the API now uses `AddControllersWithViews()`
- Cart `UserId` length was aligned with the MySQL Identity key length
- Unmatched `/api/*` routes now return 404 instead of falling through

These controls reduce common risks. They do not prove that the application is completely secure or ready for production use. A production deployment would still need a threat review, secret rotation, monitoring, HTTPS certificates, and environment-specific hardening.
