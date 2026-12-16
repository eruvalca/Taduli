---
applyTo: "src/Taduli/Components/**,src/Taduli/Features/**,src/Taduli.Client/**,src/Taduli.UI/**"
---

# Blazor UI

- Keep the host composition root under `src/Taduli/Components`; server-only surfaces such as Identity and `HttpContext`-dependent features belong under `src/Taduli/Features`.
- Put browser-safe pages, layouts, and components in feature folders under `src/Taduli.UI/Features`. `src/Taduli.Client` is the WebAssembly host and is reserved for capabilities that cannot be shared.
- Pages and components are static SSR by default. Add `@rendermode InteractiveAuto` only when a component needs client-side interactivity.
- Preserve the server's `AddInteractiveServerComponents()`, `AddInteractiveWebAssemblyComponents()`, and additional assembly routing wiring for both `Taduli.Client` and `Taduli.UI`.
- Interactive components in `Taduli.UI` must remain browser-safe: do not access EF Core, `HttpContext`, or other server-only services.
- Register services injected by Auto components in both the server and client dependency-injection containers. Put shared contracts in `Taduli.SharedKernel`.
- Prefer Fluent UI Blazor layout, styling utilities, design tokens, and components over custom markup or CSS. Use custom CSS only when Fluent UI cannot express the required layout or styling.
- Fluent UI Blazor v5 removed `FluentDesignTheme` and `FluentDesignSystemProvider`.
- To support explicit and system themes, keep semantic palette variables with `prefers-color-scheme` defaults in `src/Taduli/wwwroot/app.css`, load `theme.js` at the start of `<body>` before Blazor, and use `TaduliTheme.setPreference` to update saved preferences and Fluent tokens.
- Use the built-in Fluent UI Blazor icons instead of custom or external icons when possible; use the closest equivalent when no exact icon exists.
- Use `rem` for typography, spacing, dimensions, breakpoints, and accessibility-sensitive sizing. Keep `px` for hairline borders, precise stroke widths, and geometry that should not scale.
- Use the Fluent UI components and the namespaces already supplied by the relevant `_Imports.razor`. Use the Fluent UI Blazor project MCP server for component API details instead of introducing a second component library.
- Protected pages participate in the router's `AuthorizeRouteView` flow. Preserve `[Authorize]` and the shared redirect/login behavior when adding authenticated routes. Identity pages remain static SSR and server-owned.
- To style Fluent component roots, put required custom rules in `src/Taduli/wwwroot/app.css`; keep component-specific CSS and JavaScript colocated with the Razor component when scope/lifecycle requires it.
- Keep Razor component markup and directives in `Example.razor`; put component state, parameters, lifecycle methods, handlers, and C# members in `Example.razor.cs`.
- Do not use `@code`, `@functions`, inline `@{ ... }` blocks, or `@inject` in component markup. Markup-only components may omit code-behind; behavior-bearing components require it.
- Use a public partial primary constructor in component code-behind for dependency injection. Do not use `[Inject]` on component properties.
