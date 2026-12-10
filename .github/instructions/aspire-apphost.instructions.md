---
applyTo: "src/Taduli.AppHost/**"
---

# Aspire AppHost

- Keep resource names stable because dependent projects and lifecycle/diagnostic commands refer to them.
- The `sql` resource uses session lifetime so an exact-target stop releases its ports. Keep the volume for normal development, but omit it for the `AutomatedTesting` environment.
- Aspire derives the SQL volume name from the AppHost identity, so it stays scoped to the AppHost path. Keep the generated default name; never replace it with a fixed volume name shared by every worktree.
- Preserve the startup chain: database readiness, EF migration completion, then web application readiness. If the topology changes, update references and readiness dependencies together.
- Use `aspire add` for new Aspire integrations rather than adding hosting packages ad hoc. Consult Aspire docs/API reference before using unfamiliar hosting APIs.
- Do not use `dotnet run` on the AppHost as the normal lifecycle.
- Agent-owned runs must use a dedicated worktree, `aspire start --isolated --non-interactive --apphost src/Taduli.AppHost/Taduli.AppHost.csproj`, and an exact-target stop before the session finishes. Keep worktree isolation in the lifecycle command rather than duplicating branch/path logic in the AppHost.
- Wait for a resource with `aspire wait <resource> --non-interactive --apphost src/Taduli.AppHost/Taduli.AppHost.csproj` and inspect it with `aspire describe --non-interactive --apphost src/Taduli.AppHost/Taduli.AppHost.csproj` before interacting with it. Stop the exact AppHost with `aspire stop --non-interactive --apphost src/Taduli.AppHost/Taduli.AppHost.csproj`; never use `--force` or `--volumes` for routine development.
- If an AppHost change is made, restart the AppHost. For a change confined to the `taduli` project, prefer its rebuild/resource or framework hot-reload workflow instead of restarting unrelated resources.
