# Taduli repository instructions

## Build, test, and run

Run commands from the repository root with the .NET 11 SDK pinned in `global.json`.

```powershell
dotnet restore .\Taduli.slnx
dotnet build .\Taduli.slnx
dotnet test --solution .\Taduli.slnx
```

The test project uses Microsoft Testing Platform with xUnit v3. A test can be selected with the xUnit filter passed after `--`:

```powershell
dotnet test --project .\tests\Taduli.UnitTests\Taduli.UnitTests.csproj -- --filter-method Taduli.UnitTests.ServiceDefaultsTests.AddServiceDefaultsRegistersHealthyLivenessCheck
```

The AppHost requires an available container runtime for its SQL Server resource. For an interactive development session, run the complete topology through the Aspire CLI:

```powershell
aspire run --apphost .\src\Taduli.AppHost\Taduli.AppHost.csproj
```

AI-agent starts should use a dedicated worktree and a detached, isolated, exact-target lifecycle:

```powershell
aspire start --isolated --non-interactive --apphost .\src\Taduli.AppHost\Taduli.AppHost.csproj
aspire wait taduli --non-interactive --apphost .\src\Taduli.AppHost\Taduli.AppHost.csproj
aspire describe --non-interactive --apphost .\src\Taduli.AppHost\Taduli.AppHost.csproj
aspire stop --non-interactive --apphost .\src\Taduli.AppHost\Taduli.AppHost.csproj
```

`--isolated` randomizes ports and user secrets for each worktree path, but it does not permit concurrent instances from the same exact AppHost path. Agents must stop the exact AppHost before finishing the session. Do not build while Aspire owns a running resource: stop the AppHost first to avoid locked `bin`/`obj` outputs. `Directory.Build.props` enables strict analyzer/code-style enforcement and treats all warnings as errors, so `dotnet build` is also the repository-wide analyzer gate.

## Architecture

- `src/Taduli.AppHost` defines the local Aspire resource graph. It starts SQL Server with an AppHost-scoped persistent data volume for normal development and session container lifetime so it cleans up on stop. Automated test hosts omit the volume. It creates the `tadulidb` database, runs EF Core migrations, and waits for both the database and migration resource before starting the web application.
- `src/Taduli` is the ASP.NET Core/Blazor server and the current application composition root. `Program.cs` configures the hybrid server + WebAssembly render modes, Fluent UI, Identity, EF Core, static assets, and Aspire service defaults.
- `src/Taduli.Client` is the WebAssembly client assembly. The server router explicitly includes it as an additional assembly.
- `src/Taduli.ServiceDefaults` contains the shared Aspire host extensions for OpenTelemetry, service discovery, HTTP resilience, and development health endpoints. New server-side services should call `AddServiceDefaults()` and `MapDefaultEndpoints()` consistently.
- `src/Taduli/Data` contains the Identity-backed `ApplicationDbContext`, user type, and checked-in EF migrations. The AppHost connection reference and application connection-string lookup must remain synchronized on the `tadulidb` name.
- `tests/Taduli.UnitTests` currently tests shared infrastructure, using xUnit v3 and Shouldly.
- `.mcp.json` provides the Aspire server for orchestration/diagnostics and the Fluent UI Blazor 5.1 server for component guidance.

## Repository-specific conventions

- Add package references without versions in `.csproj` files. Package versions are managed centrally in `Directory.Packages.props`.
- Preserve the web/server, WebAssembly client, AppHost, and shared-defaults project boundaries. The AppHost models external resources and startup ordering; application dependencies belong in the corresponding service project.
- Register application data access through the existing EF `IDbContextFactory<ApplicationDbContext>` pattern and resolve scoped contexts from it. When the schema changes, generate an EF migration in `src/Taduli/Data/Migrations`; do not hand-edit generated migration metadata or snapshots.
- Follow `.editorconfig` rather than weakening its diagnostics. Notable enforced rules include file-scoped namespaces, 4-space C#/Razor/JS/CSS indentation, `sealed` eligible concrete classes, explicit string comparisons, cancellation propagation, and primary constructors where applicable.
- Use `_camelCase` for private and protected C# fields, including static and readonly fields; use `PascalCase` for constants.
- EF migration files and the two intentional framework-namespace extension files have targeted `.editorconfig` exceptions. Keep their exceptions scoped rather than disabling diagnostics project-wide.
