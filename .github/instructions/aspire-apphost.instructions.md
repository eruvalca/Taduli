---
applyTo: "src/Taduli.AppHost/**"
---

# Aspire AppHost

- Treat `AppHost.cs` as the resource topology, not as application service code. Keep resource names stable because dependent projects and lifecycle/diagnostic commands refer to them.
- The `sql` resource has a persistent data volume and persistent lifetime. The `tadulidb` database reference is consumed by the `taduli` application; keep that name synchronized with `Program.cs` connection-string lookup.
- Preserve the startup chain: database readiness, EF migration completion, then web application readiness. If the topology changes, update references and readiness dependencies together.
- Use `aspire add` for new Aspire integrations rather than adding hosting packages ad hoc. Consult Aspire docs/API reference before using unfamiliar hosting APIs.
- Start this AppHost through `aspire run` for interactive development or `aspire start --non-interactive --apphost src/Taduli.AppHost/Taduli.AppHost.csproj` for agent work. Add `--isolated` when starting from a git worktree. Do not use `dotnet run` on the AppHost as the normal lifecycle.
- Wait for a resource with `aspire wait <resource> --non-interactive --apphost src/Taduli.AppHost/Taduli.AppHost.csproj` and inspect it with `aspire describe --non-interactive --apphost src/Taduli.AppHost/Taduli.AppHost.csproj` before interacting with it. Stop the exact AppHost with `aspire stop --non-interactive --apphost src/Taduli.AppHost/Taduli.AppHost.csproj`; never use `--force` or `--volumes` for routine development.
- If an AppHost change is made, restart the AppHost. For a change confined to the `taduli` project, prefer its rebuild/resource or framework hot-reload workflow instead of restarting unrelated resources.
