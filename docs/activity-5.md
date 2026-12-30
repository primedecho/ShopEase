# Activity 5: State Management, Persistence and Performance Optimization

Activity 5 keeps the authenticated cart in a Blazor state service, caches a non-sensitive cart snapshot in browser local storage, adds a demonstration checkout, and records the performance changes that were actually measured. MySQL remains the authoritative store for cart rows and demonstration orders. Server catalogue prices and totals always replace cached values after a successful API response.

## Activity 4 review

The storefront already required cookie authentication for cart APIs and stored cart rows against the Identity user id. Cart state in the client was held by `CartStateService`, but the service did not yet cache a per-user snapshot, and there was no checkout. This stage adds persistence of that client snapshot, demonstration order storage, and the performance work below.

## Blazor state management

`CartStateService` is registered as a scoped service in the Blazor WebAssembly client. In this hosting model, scoped means one instance for the lifetime of the app in the browser tab. The service:

- Holds the current cart items
- Exposes `ItemCount` and `Total`
- Raises `Changed` when state updates
- Refreshes from the API after successful cart reads and after login
- Applies the cart returned by add, remove, and checkout operations so those pages do not immediately request the cart again

`NavMenu`, `Products`, `Cart`, and `Checkout` subscribe to `Changed` and unsubscribe in `Dispose`. `Products`, `Cart`, `Checkout`, and `OrderConfirmation` also unsubscribe from authentication-state changes.

Concurrent `RefreshAsync` calls share one in-flight task. That avoids duplicate cart loads when navigation and a page both refresh at the same time. Add and remove still ignore overlapping writes while the service is busy.

## CartStateService

Refresh does the following:

1. Load the current user from `GET /api/auth/me`
2. If the user changed, restore that user's cached snapshot for display
3. Load `GET /api/cart`
4. Replace in-memory state with the server cart
5. Write the server cart back to the cache

If the user is not authenticated, the service clears in-memory state. Logout also clears the current user's cache entry.

## JavaScript interop and browser local storage

`wwwroot/js/cart-storage.js` exposes `shopEaseCartStorage.get`, `set`, and `remove`. `LocalStorageCartCache` calls those functions through `IJSRuntime`.

The cache key is `ShopEase.Cart.{normalized-email}`. The stored JSON contains:

- The normalized user key
- A UTC save timestamp
- Cart item id, name, price, category, quantity, and line total
- The cart total

It does not store passwords, authentication cookies, or antiforgery tokens. `document.cookie` stayed empty in the browser because the authentication cookie is HTTP-only.

Invalid JSON, a mismatched user key, or a snapshot older than seven days is discarded. Storage failures are ignored because the API cart remains authoritative.

## MySQL persistence

Cart contents stay in the `Products` table, keyed by Identity `UserId`. Demonstration checkout writes:

- `Orders` with `UserId`, `CreatedUtc`, `Total`, and `IsDemonstration`
- `OrderItems` with product id, name, quantity, unit price, and line total

`CheckoutService` starts a database transaction, loads the user's cart, prices each line from the current catalogue, inserts the order, deletes the cart rows, and commits. If checkout fails, the transaction is not committed. The client never sends a price or a card number.

`GET /api/orders/{orderId}` returns an order only when it belongs to the signed-in user. Another user receives HTTP 404.

## State synchronization

The browser may show a cached cart immediately after login or refresh. The subsequent API response overwrites item prices and totals. In tests, a cached total of `1.00` was replaced by the server total `999.99`.

After a successful checkout, the client applies an empty cart and navigates to the confirmation page. Logging out clears that user's local snapshot. A second account uses a different cache key and receives its own empty server cart.

Cart reads now use current catalogue prices rather than a previously stored unit price, so the API cart and demonstration checkout agree when catalogue prices change.

## Component lifecycle management

Pages that display cart state subscribe on initialization and unsubscribe when disposed. Search input is debounced by 200 milliseconds so each keystroke does not immediately rebuild the product grid. Product cards and cart images use `loading="lazy"` and `decoding="async"`. Catalogue images also set width and height to reduce layout shift.

## Performance optimizations

The review kept changes that fit the existing API and client. No extra cache server or background worker was added.

Implemented:

- Asynchronous controller, repository, and checkout database calls
- EF Core `AsNoTracking` on catalogue, cart, and order reads
- Catalogue and cart projections that select only the fields the API returns
- Order confirmation projected without tracking the entity graph
- Existing catalogue and cart indexes, plus `Orders.UserId`, `OrderItems.OrderId`, and `OrderItems.ProductID`
- Cart responses that calculate the total from the loaded lines instead of querying the cart twice
- In-flight cart refresh coalescing
- Debounced catalogue search
- JPEG recompression of the 14 product images
- Lazy loading of product images

An in-memory catalogue cache was tried and then removed because it leaked product data across bUnit tests. Local catalogue filtering of 14 products did not need that cache.

### Measured results

These numbers were recorded on the local machine. They are not a production benchmark.

Product JPEG files:

| Measurement | Bytes |
| --- | ---: |
| Before compression, 14 files | 2,544,416 |
| After compression, 14 files | 280,641 |

`GET https://localhost:7201/api/products`:

| Run | Samples (ms) | Average (ms) |
| --- | --- | ---: |
| Before Activity 5 optimizations | 137.3, 12.5, 10.2, 11.7, 10.4 | 36.4 |
| After optimizations, first five requests after API start | 620.6, 74.8, 13.3, 10.6, 6.1 | 145.1 |
| After optimizations, five requests after one warmup request | 16.5, 10.7, 6.2, 6.7, 10.0 | 10.0 |

`GET https://localhost:7201/api/health`:

| Run | Average (ms) |
| --- | ---: |
| Before Activity 5 | 8.1 |
| After Activity 5, warmed | 7.5 |

The catalogue request average is sensitive to startup and first-query cost. The warmed after-run is close to the warmed samples from the earlier run. The clear measured reduction is image payload size. `1.jpg` is now 18,482 bytes and was still acceptable in the browser.

## Integration testing results

`dotnet test ShopEase.slnx` passed 58 of 58 tests after Activity 5.

Automated coverage added or updated in this stage includes:

- Demonstration checkout creating an order, clearing the cart, and persisting MySQL rows
- Anonymous and empty-cart checkout rejection
- Another user being unable to read the first user's order
- Cached cart restore followed by server totals
- Logout or `ClearAsync` removing the current user's cache entry
- Catalogue search, including encoded untrusted input, after the 200 ms debounce

Browser checks on `https://localhost:7201` followed this journey:

1. Logged out any leftover session and browsed 14 products anonymously
2. Adding a laptop while logged out redirected to `/login`
3. Registered `activity5.user1@example.com`
4. Logged out and logged in again
5. Added a laptop and a wireless mouse
6. Cart showed quantity 2 and total `$1024.49`
7. Refreshing `/cart` kept both items and the same total
8. Closing the tab and reopening `/cart` restored the same authenticated cart
9. Removing the mouse left the laptop at `$999.99`
10. Demonstration checkout showed the review banner and created order 9
11. Confirmation showed total `$999.99`; MySQL contained the order and order item; the cart table had 0 rows for that user
12. Adding a laptop again, then logging out, cleared `localStorage`
13. Registering `activity5.user2@example.com` showed an empty cart, a different cache key, and "The order was not found." for `/orders/9`
14. Logging back in as the first user restored the laptop from the server cart

Desktop checkout, tablet products, and mobile products, checkout, and confirmation layouts were checked in the browser. The catalogue used a two-column grid on tablet and a single column on mobile. Checkout and confirmation remained readable on a 375-pixel-wide viewport.

The close-and-reopen step closed the browser tab and opened a new tab in the same browser profile. It did not restart the browser process.

## AI-assisted debugging and refinement

The first Activity 5 test run failed 7 of 58 tests. The failures came from three causes:

- A two-second refresh skip dropped a cart reload that tests expected
- A singleton catalogue cache leaked a one-product response into later component tests
- Debounced search completed after bUnit's wait helper had already stopped checking, because the helper rechecks on renders

The refresh skip was replaced with in-flight coalescing. The catalogue cache was removed. Search tests now wait 400 milliseconds for the debounce, then assert. `dotnet test ShopEase.slnx` then passed 58 of 58.

This stage does not claim production readiness. A real shop would still need payment handling, inventory, tax, shipping, and a fuller operational review.
