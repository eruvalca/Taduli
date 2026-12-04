---
applyTo: "src/Taduli/Components/**,src/Taduli.Client/**"
---

# Blazor UI

- Keep server-owned shell, Identity, and SSR surfaces under `src/Taduli/Components`; put pages that need client interactivity in `src/Taduli.Client`.
- Interactive client pages currently use `@rendermode InteractiveAuto`. Preserve the server's `AddInteractiveServerComponents()`, `AddInteractiveWebAssemblyComponents()`, and additional client-assembly routing wiring when changing render boundaries.
- Use Fluent UI components and the namespaces already supplied by the relevant `_Imports.razor`. Use the Fluent UI Blazor project MCP server for component API details instead of introducing a second component library.
- Protected pages participate in the router's `AuthorizeRouteView` flow. Preserve `[Authorize]` and the shared redirect/login behavior when adding authenticated routes.
- Keep component-specific CSS and JavaScript colocated with the Razor component when scope/lifecycle requires it, as the layout and account components already do.
- Keep Razor component markup and directives in `Example.razor`; put component state, parameters, lifecycle methods, handlers, and C# members in `Example.razor.cs`.
- Do not use `@code`, `@functions`, inline `@{ ... }` blocks, or `@inject` in component markup. Markup-only components may omit code-behind; behavior-bearing components require it.
- Use a public partial primary constructor in component code-behind for dependency injection. Do not use `[Inject]` on component properties.
