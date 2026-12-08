---
applyTo: "**"
---

# Instructions maintenance

- At task boundaries, check whether work revealed repository-specific guidance that is missing or showed existing guidance is stale, misplaced, or conflicting.
- Add or update guidance only when it is consequential, difficult to infer, and likely to affect future work. Repeated evidence is preferred; a verified command or hard constraint is sufficient.
- Keep instructions slim. Prefer updating the narrowest existing `.github/instructions/*.instructions.md` file; use repository-wide `.github/copilot-instructions.md` only for genuinely universal guidance. Move reusable detail to path-specific files or linked documentation.
- Do not add generic engineering advice, model-specific prompting, one-off workarounds, old failure diaries, or guidance that tooling and normal repository exploration already provide.
- Search existing guidance before adding it. Remove or revise obsolete, duplicate, vague, discoverable, or conflicting guidance as part of the same change.
- Verify commands and constraints against repository behavior before recording them. Remove temporary guidance when the underlying issue or dependency is fixed.
- Review instruction changes like code: explain why the guidance is necessary and use Keep, Remove, Move, or Verify when maintaining existing instructions.
