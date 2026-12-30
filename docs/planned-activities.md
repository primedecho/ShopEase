# Planned development activities

ShopEase is being built in stages. Each later activity will be committed and pushed separately.

1. **E-commerce business logic** — complete  
   Product and cart domain classes, catalogue and cart persistence in `Shop`, development-only cart APIs, and NUnit coverage. See [activity-1.md](activity-1.md).

2. **Blazor frontend components** — complete  
   Product cards, catalogue and cart pages, typed API services, navigation, and event-driven cart updates. See [activity-2.md](activity-2.md).

3. **UI/UX design, responsive styling, and accessibility** — complete  
   Storefront visual identity, responsive catalogue and cart layouts, search and category filtering, and accessibility improvements. See [activity-3.md](activity-3.md).

4. **Authentication, authorization, and same-origin hosting**  
   Add account sign-in and protected operations, then serve the Blazor client from `ShopEase.Api` so the browser can use same-origin authentication.

5. **Automated tests, verification, and submission**  
   Expand the NUnit suite, verify the full local workflow, capture screenshots, and complete the `submission/` materials.
