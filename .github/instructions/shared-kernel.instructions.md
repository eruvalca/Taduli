---
applyTo: "src/Taduli.SharedKernel/**"
---

# Shared Kernel

- Keep `Taduli.SharedKernel` as the lowest layer in the solution.
- Place foundational shared models, enums, interfaces, and contracts here.
- Do not add project references from `Taduli.SharedKernel` to any other solution project.
- Do not add UI-framework, persistence, hosting, or implementation-specific dependencies.
