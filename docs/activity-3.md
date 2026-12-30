# Activity 3: UI/UX Design, Responsive Styling and Accessibility

Activity 3 gives the ShopEase storefront a cohesive visual identity, a responsive catalogue and cart, and accessibility improvements on top of the Activity 2 Blazor components. Prices, quantities, and totals still come from the ASP.NET Core API.

## Activity 2 review

The existing client already provided:

- `ProductCard` with a `Product` parameter, Add to Cart button, and `EventCallback<Product>`
- Catalogue and cart pages that call typed API services
- Navigation with a live cart count
- Development cart isolation through `X-ShopEase-Cart-Key`

The Activity 2 layout used the default Blazor template styles. Product cards showed a category image path, but the storefront did not yet have a shared stylesheet, search, category filtering, or explicit responsive and accessibility rules.

## CSS architecture

`ShopEase.Client/wwwroot/index.html` now loads:

- `css/app.css` for Blazor loading and error chrome
- `css/site.css` for the storefront design system
- `ShopEase.Client.styles.css` for remaining scoped component CSS

`site.css` holds the shared tokens and layout:

- Colour, type, spacing, and content-width custom properties
- Header, navigation, page shell, and footer
- Catalogue toolbar, product grid, and product cards
- Cart list, order summary, and empty states
- Buttons, form fields, status messages, skip link, and focus styles
- Explicit mobile, tablet, and desktop media queries
- Reduced-motion rules

`ProductCard.razor.css` and `NavMenu.razor.css` no longer duplicate presentation. Those components use the shared classes from `site.css`.

## Visual design decisions

The storefront uses a paper background (`#f6f1e8`), warm ink text (`#1f1b16`), and a forest accent (`#234036`). Headings use a serif stack. Body text, prices, and controls use a sans-serif stack. Cards and panels use a 4px radius, a single border colour, and no decorative gradients.

Product information follows a fixed hierarchy: image, category, name, price, then Add to Cart. Primary actions use the filled accent button. Remove and supporting links use quieter secondary treatments.

Sample product images are stored locally in `ShopEase.Client/wwwroot/images/products/{id}.jpg`. They share one studio canvas so the catalogue stays consistent. `ProductImages.ForProduct` maps each catalogue ID to that local file. Mixed third-party photographs were not used because lighting, branding, and backgrounds would have broken the catalogue grid.

## Product catalogue

`Products.razor` now includes:

- A labelled search field and category select
- A live result count
- `No products match your search.` when filters return nothing
- A CSS Grid of `ProductCard` components

Each card keeps a 4:3 image area with `object-fit: cover`, the product name, price, category, and a full-width Add to Cart button. Search matches product name or category. Category filtering is case-insensitive.

## Shopping cart

`Cart.razor` shows product image, name, category, price, quantity, line total, and a labelled Remove button. The order summary lists item count, subtotal, and total price. An empty cart shows a status message and a Browse products link.

On tablet and desktop the cart uses a two-column layout: items on the left, order summary on the right. On mobile the summary stacks below the items and Remove buttons span the card width.

## CSS Grid and Flexbox

CSS Grid is used for:

- The product catalogue
- The catalogue search and category toolbar
- Cart line layout
- The cart and order-summary layout

Flexbox is used for:

- The page shell and sticky-height footer
- Header and wrapping navigation
- Product card internals, so the Add to Cart button stays at the bottom of each card
- Order summary rows and cart item actions

## Responsive media queries

The required breakpoints are implemented explicitly:

```css
@media (max-width: 768px) { /* mobile */ }
@media (min-width: 769px) and (max-width: 1024px) { /* tablet */ }
@media (min-width: 1025px) { /* desktop */ }
```

Additional rules refine the mobile catalogue and wide desktop grid:

- `max-width: 768px`: wrapping header, stacked search and category fields, single-column products below 480px, stacked cart
- `480px` to `768px`: two-column product grid
- `769px` to `1024px`: two-column products, side-by-side filters, two-column cart
- `min-width: 1025px`: three-column products and two-column cart
- `min-width: 1440px`: four-column products

`html` and `body` hide horizontal overflow. Images use `max-width: 100%`. Heading sizes step down on smaller screens. The content column is `min(100% - 2rem, 72rem)`.

## Accessibility improvements

The implementation uses WCAG 2.2 AA as a design and testing target. Full compliance is not claimed.

- Semantic landmarks: `header`, `nav`, `main`, `footer`, `section`, `aside`, `article`, and a search `form`
- Skip link to `#main-content`
- Visible labels for search and category
- Product image `alt` text from the product name
- Cart and Add to Cart buttons with accessible names
- Cart count announced in the Shopping Cart link
- Polite `aria-live` region for cart add, remove, and error messages
- Keyboard access to links, fields, and buttons
- `:focus-visible` outlines in `#1d4e89`
- `prefers-reduced-motion: reduce` disables smooth scrolling and transitions
- Contrast checks for the main text, muted text, buttons, header, and focus colours met AA for the tested pairs

Measured contrast ratios:

| Pair | Ratio |
| --- | --- |
| Ink on paper | 15.22:1 |
| Muted text on paper | 6.73:1 |
| White on accent button | 11.30:1 |
| Header text on header | 15.22:1 |
| Focus outline on paper | 7.46:1 |

## Testing and debugging results

Command:

```powershell
dotnet test ShopEase.slnx
```

Result:

| Result | Count |
| --- | --- |
| Passed | 36 |
| Failed | 0 |
| Skipped | 0 |
| Total | 36 |

The existing Activity 2 suite still passed. `StorefrontPageComponentTests` now also covers catalogue search, empty search results, and the cart total price label. `ProductCardComponentTests` checks the local image path and alternative text.

Browser checks used the standalone client at `https://localhost:7202` with the API on `https://localhost:7201`.

### Viewport results

| Width | Page | Result |
| --- | --- | --- |
| 320px | Home, products, cart | No horizontal overflow. Home heading wrapped as “Everyday goods,” / “clearly priced”. Navigation wrapped Login and Register. Product grid used one column. Cart items and Remove buttons stayed inside the viewport. |
| 375px | Products, cart | No overflow. Product grid used one column. Search, category, and cart controls remained usable. |
| 768px | Home, products, cart | No overflow. Product grid used two columns. Search and category stacked. Cart stayed in one column. |
| 1024px | Products, cart | No overflow or overlap. Product grid used two columns. Filters sat side by side. Cart used a two-column layout with the order summary on the right. |
| 1440px | Products, cart | No overflow or clipped cards. Product grid used four columns. Product images stayed 4:3, about 268×201. Cart used two columns. |
| 1920px | Products, cart | No overflow. Content stayed within the 72rem column. Product grid used four columns. |

No overlapping controls, distorted product images, or inaccessible primary buttons were found at those widths.

### Catalogue, cart, and keyboard results

- Search for `lamp` showed Desk Lamp only.
- Search for `zzzz` showed `No products match your search.`
- Category `Books` showed The Pragmatic Programmer, Clean Architecture, and Notebook Set.
- Adding Ceramic Mug updated the navigation count to 4 and announced `Ceramic Mug added to cart. Cart total $1074.24.`
- A fresh cart key showed `Your cart is empty. Add products from the catalogue to get started.` with a Browse products link.
- Tab from the page body focused the skip link, which became visible and showed the 3px focus outline. The next Tab focused the ShopEase brand link.
- Product images exposed the product name as alternative text.

### Screenshots

Representative captures are in `docs/screenshots/`:

- `activity-3-desktop-products.png` and `activity-3-desktop-cart.png` at 1440px
- `activity-3-tablet-products.png` and `activity-3-tablet-cart.png` at 1024px
- `activity-3-mobile-products.png` at 375px
- `activity-3-mobile-home.png` and `activity-3-mobile-cart.png` at 320px

## AI-assisted design refinements

AI assistance was used to draft the stylesheet, catalogue filters, cart summary, accessibility markup, and documentation. The following refinements were made after reviewing the rendered pages:

- Replaced mixed stock photographs with a single local studio set after inconsistent lighting and backgrounds broke the grid.
- Connected the headphone band to the ear cups and kept keyboard keys inside the card image.
- Removed a duplicated cart total label so the summary shows `Total price` once.
- Used `h3` for cart line names so the order summary remains the second-level heading.
- Kept heading sizes modest and used `text-wrap: balance` so the home heading wraps on a phrase boundary at 320px.
- Stacked the cart on mobile and kept a two-column cart from tablet width upward after checking 768px and 1024px.

The catalogue illustrations remain simplified sample artwork. They are consistent and stored locally, and they are not photographic product shots.
