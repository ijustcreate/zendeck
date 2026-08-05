# Zen Pond Tab — Codex Implementation Pack

This package is for implementing a low-impact, top-down pond tab inside Felix's ASUS touch display app.

## What is included

- `docs/pond-tab-proposal.md` — product proposal and experience goals.
- `docs/pond-tab-design-doc.md` — detailed UX, systems, state, persistence, and performance design.
- `docs/codex-implementation-prompt.md` — paste-ready prompt for Codex.
- `docs/performance-budget.md` — strict low-impact constraints.
- `src/pond/` — React + TypeScript reference implementation.
- `assets/pond/icons/` — simple SVG icons.
- `assets/pond/textures/` — tiny procedural-style SVG texture references.
- `assets/pond/presets/pondPresets.json` — default pond personalities.
- `assets/pond/saves/examplePondSlots.json` — example save-slot schema.
- `reference/` — generated visual reference screenshot, if available.

## Integration target

Add `PondTab` as a new tab in the existing ASUS touch display app.

```tsx
import { PondTab } from "./pond";

<Tab id="pond" label="Pond">
  <PondTab />
</Tab>
```

## Philosophy

Use one `<canvas>` for water, fish, ripples, bubbles, petals, and low-cost particle effects.
Use regular HTML buttons only for touch controls.

Do **not** use video backgrounds, heavy WebGL, large sprite atlases, or continuous high-FPS rendering.
