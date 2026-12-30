# Planned development activities

ShopEase is being built in stages. Each later activity will be committed and pushed separately.

1. **E-commerce business logic** — complete  
   Product and cart domain classes, catalogue and cart persistence in `Shop`, development-only cart APIs, and NUnit coverage. See [activity-1.md](activity-1.md).

2. **REST API endpoints and backend business logic**  
   Continue API work for remaining store operations, with validation and a clear dependency on `ShopEase.Core`.

3. **Blazor storefront and API integration**  
   Build the standalone Blazor WebAssembly pages and components that call the API for browsing products and managing a shopping flow.

4. **Authentication, authorization, and same-origin hosting**  
   Add account sign-in and protected operations, then serve the Blazor client from `ShopEase.Api` so the browser can use same-origin authentication.

5. **Automated tests, verification, and submission**  
   Expand the NUnit suite, verify the full local workflow, capture screenshots, and complete the `submission/` materials.
