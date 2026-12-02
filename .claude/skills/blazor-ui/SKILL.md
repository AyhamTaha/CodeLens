---
name: blazor-ui
description: Conventions for CodeLens Blazor components, styling and accessibility.
---

1. Follow `docs/UI_UX_GUIDELINES.md`; use CSS variables from `wwwroot/css/app.css`, no literal colours in components.
2. Components render state from parameters and raise `EventCallback`s. No parsing or execution logic in `.razor` files.
3. Component-specific styles go in `Component.razor.css`.
4. Use semantic elements; every control has an accessible name and visible focus.
5. Never signal with colour alone. Respect `prefers-reduced-motion`.
6. Never use `MarkupString` with student data.
7. Keep JavaScript interop in `Services/`, and dispose JS module references.
8. Verify in the browser pane at desktop and mobile widths, and check the console for errors.
