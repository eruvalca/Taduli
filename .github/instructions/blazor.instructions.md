---
applyTo: "src/Taduli/Components/**,src/Taduli.Client/**"
---

# Blazor UI

- Keep server-owned shell, Identity, and SSR surfaces under `src/Taduli/Components`; put pages that need client interactivity in `src/Taduli.Client`.
- Interactive client pages currently use `@rendermode InteractiveAuto`. Preserve the server's `AddInteractiveServerComponents()`, `AddInteractiveWebAssemblyComponents()`, and additional client-assembly routing wiring when changing render boundaries.
- Use Fluent UI components and the namespaces already supplied by the relevant `_Imports.razor`. Use the Fluent UI Blazor project MCP server for component API details instead of introducing a second component library.
- Protected pages participate in the router's `AuthorizeRouteView` flow. Preserve `[Authorize]` and the shared redirect/login behavior when adding authenticated routes.
- Keep component-specific CSS and JavaScript colocated with the Razor component when scope/lifecycle requires it, as the layout and account components already do.
