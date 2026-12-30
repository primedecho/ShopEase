# Planned development activities

ShopEase is being built in stages. This repository currently contains the solution foundation only. Each later activity will be committed and pushed separately.

1. **Domain models, shared contracts, and MySQL persistence**  
   Add catalog and order domain models in `ShopEase.Core`, shared DTOs in `ShopEase.Shared`, Entity Framework Core mappings, and the first migrations against the local `Shop` database.

2. **REST API endpoints and backend business logic**  
   Implement controller-based API endpoints for catalog, cart, and order operations, with validation and a clear dependency on `ShopEase.Core`.

3. **Blazor storefront and API integration**  
   Build the standalone Blazor WebAssembly pages and components that call the API for browsing products and managing a shopping flow.

4. **Authentication, authorization, and same-origin hosting**  
   Add account sign-in and protected operations, then serve the Blazor client from `ShopEase.Api` so the browser can use same-origin authentication.

5. **Automated tests, verification, and submission**  
   Expand the NUnit suite, verify the full local workflow, capture screenshots, and complete the `submission/` materials.
