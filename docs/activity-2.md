# Activity 2: Blazor Frontend Components

Activity 2 adds the ShopEase storefront UI on top of the Activity 1 API. The Blazor WebAssembly client displays catalogue products, raises cart events from reusable components, and keeps the ASP.NET Core backend as the source of prices, quantities, and totals.

## Activity 1 review

The existing backend already provided the pieces this UI needs:

- `ShopEase.Core` `Product` and `Cart` hold catalogue and cart rules. Prices use `decimal`.
- MySQL `Shop` stores `CatalogProducts` and cart rows in `Products`.
- `GET /api/products` returns the seeded catalogue.
- Development cart endpoints `GET /api/cart`, `POST /api/cart/items`, and `DELETE /api/cart/items/{productId}` isolate carts with `X-ShopEase-Cart-Key`.
- The API ignores client-supplied prices and recalculates totals from catalogue unit prices.

The Blazor client never opens a MySQL connection. Product cards display API data. Cart writes send only a product ID.

## Blazor component parameters

`ShopEase.Client/Pages/ProductCard.razor` is a presentational child component. It accepts:

- `[Parameter, EditorRequired] Product Product` — name, price, category, and optional image URL
- `[Parameter] EventCallback<Product> OnAddToCart` — parent callback for the Add to Cart button
- `[Parameter] bool Disabled` — disables the button while a cart request is in flight

The card renders the product image when `ImageUrl` is present, then the name, formatted price, and category. It does not call `HttpClient`, repositories, or cart services.

The parent catalogue page passes each loaded product into a `ProductCard`:

```razor
<ProductCard Product="product" Disabled="CartState.IsBusy" OnAddToCart="AddToCartAsync" />
```

## EventCallback

Clicking **Add to Cart** invokes `OnAddToCart` with the same `Product` instance the card received:

```csharp
private async Task AddToCartAsync()
{
    if (OnAddToCart.HasDelegate)
    {
        await OnAddToCart.InvokeAsync(Product);
    }
}
```

`EventCallback<Product>` keeps the child reusable. The card does not know how the cart is stored. The parent decides what happens after the click.

## Parent and child component communication

Communication is one-way data down, events up:

1. `Products.razor` loads products from the API and renders one `ProductCard` per product.
2. The card displays that product and raises `OnAddToCart`.
3. `Products.AddToCartAsync` calls `CartStateService.AddProductAsync`.
4. `CartStateService` posts the product ID to the API, replaces its local cart snapshot with the API response, and raises `Changed`.
5. `NavMenu`, `Products`, and `Cart` subscribe to `Changed` and call `StateHasChanged`, so the navigation count, disabled buttons, cart lines, and totals refresh together.

Removing an item follows the same path from `Cart.razor` through `CartStateService.RemoveProductAsync`. Quantity and total values always come from the API cart payload.

## HttpClient

`Program.cs` registers a scoped `HttpClient` whose base address comes from `ApiBaseUrl` (`https://localhost:7201` for the standalone client). Typed services wrap the API:

- `ProductApiService` calls `GET api/products` and maps `ProductDto` values to the client `Product` model, including a category image path.
- `CartApiService` calls the cart endpoints and attaches `X-ShopEase-Cart-Key`.
- `CartKeyService` stores that development cart key in `localStorage`.

All service methods are asynchronous. Catalogue and cart pages show loading text until the first response arrives.

## Dependency injection

`ShopEase.Client/Program.cs` registers:

- `HttpClient`
- `CartKeyService`
- `ProductApiService`
- `CartApiService`
- `CartStateService`

Pages inject the typed services they need. `ProductCard` receives data only through parameters, which keeps database access and cart rules out of the card.

## Frontend and backend communication

The standalone client on `https://localhost:7202` calls the API on `https://localhost:7201`. CORS allows that origin. The same Blazor files can also be hosted from the API origin.

Cart updates send `{ "productID": n }`. The API loads the catalogue price, updates MySQL, and returns the cart items and total. The UI displays those returned values. Duplicate Add to Cart or Remove clicks are ignored while `CartStateService` is busy. Cart refresh waits for an in-flight update so a page load does not drop the latest cart.

## Navigation

`NavMenu` includes Home, Products, and Shopping Cart. The cart link shows the current item count. Login and Register appear as layout placeholders for a later authentication activity.

## Testing and debugging results

Command:

```powershell
dotnet test ShopEase.slnx
```

Result:

| Result | Count |
| --- | --- |
| Passed | 35 |
| Failed | 0 |
| Skipped | 0 |
| Total | 35 |

Automated coverage added for this activity:

- `ProductApiService` mapping and API failure
- Live `GET /api/products` against MySQL through the API
- `ProductCard` rendering and `EventCallback<Product>`
- Multiple catalogue cards, loading, empty catalogue, and catalogue API errors
- Cart add, remove, totals, duplicate-request protection, and refresh after an in-flight add
- Cart page empty state, quantities, totals, remove, and load errors

Live browser checks:

- Standalone client `https://localhost:7202/products` rendered 14 ProductCard components from MySQL through the API.
- Hosted client `https://localhost:7201/products` rendered the same 14 products.
- Adding Laptop and Wireless Mouse updated the navigation count to 2 and the cart total to `$1024.49`.
- Adding Wireless Mouse twice showed quantity 2, line total `$49.00`, and cart total `$49.00`. Removing one occurrence left quantity 1 and total `$24.50`.
- Removing the remaining item showed `Your cart is empty. Add products from the catalogue to get started.`
- Stopping the API produced the catalogue loading text, then `Products could not be loaded from the API. Confirm ShopEase.Api is running.`
- Reloading the cart with the API stopped showed `Loading cart...`, then `The cart could not be loaded from the API.`
- Desktop, tablet, and mobile layouts kept the product grid, headings, and navigation readable.

### Cart page showed an empty message when the API was down

Cause: `CartStateService` ignored a cart refresh if another cart call was already running. The cart page then copied a null error and rendered the empty-cart message.

Solution: cart refresh now waits for the in-flight request, and the cart page displays the load error when the cart has no items.

### Catalogue stayed on the loading message in a delayed bUnit test

Cause: after the delayed product response arrived, the page waited for the cart refresh before Blazor re-rendered the catalogue.

Solution: the products page re-renders as soon as the catalogue request finishes, then refreshes the cart count.
