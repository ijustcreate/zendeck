# Paste this into Codex

Implement a new **Zen Pond** tab inside the ASUS touch display Felix app.

## Goal

Create a low-impact, top-down pond simulation tab for a horizontal touch screen. It should feel calm, minimal, beautiful, and tactile. It must persist state, support several pond save slots, and calculate progress when the app/tab was closed using timestamps rather than running background simulation.

## Files to add

Add the following module:

```txt
src/pond/
  PondTab.tsx
  PondCanvas.tsx
  PondOverlay.tsx
  usePondStore.ts
  pondTypes.ts
  pondDefaults.ts
  pondSimulation.ts
  pondPersistence.ts
  pondTab.css
  index.ts
```

Also add SVG assets if the app uses an asset folder:

```txt
assets/pond/icons/
assets/pond/textures/
assets/pond/presets/
assets/pond/saves/
```

## Integration

Add `PondTab` to the existing tab registry/navigation. Label it **Pond** and use a lotus or fish icon.

Example:

```tsx
import { PondTab } from "./pond";

{
  id: "pond",
  label: "Pond",
  icon: "lotus",
  element: <PondTab />
}
```

Adapt this to the existing app's tab system.

## UX requirements

- Full-screen tab surface.
- Orthographic top-down pond.
- One canvas for animated pond content.
- HTML overlay buttons for:
  - Feed
  - Ambience
  - Save Slots
  - Settings
  - Pause
- Touching water creates ripples.
- Dragging creates a throttled ripple trail.
- Feeding creates food particles and attracts fish.
- Ambience cycles Morning, Noon, Dusk, Night, Rain.
- Save drawer supports at least 3 slots, ideally 6.

## Performance requirements

- Use 2D Canvas, not video.
- Cap DPR at 1.5.
- Default FPS cap: 24.
- Low Power Mode: 12 FPS.
- Stop animation loop when tab is inactive or document is hidden.
- Use object caps:
  - fish: max 7
  - ripples: max 18
  - bubbles: max 28
  - petals: max 32
  - food: max 20
- Persist every 15–30 seconds, not every frame.
- Calculate offline progress from `lastOpenedAt`; do not run background tasks.

## Persistence

Use `localStorage` unless the app already has a persistence abstraction.

Key:

```txt
felix.asus.zenPond.v1
```

Save schema:

```ts
type PondSaveState = {
  version: 1;
  activeSlotId: string;
  slots: PondSaveSlot[];
};
```

When loading:

1. Parse saved state.
2. If missing/corrupt, create default state.
3. Apply offline progress to active slot.
4. Save repaired/updated state.

## Acceptance criteria

- Pond tab opens without crashing.
- It fills the lower display tab area.
- Tap water creates ripple.
- Feed button creates food and fish move toward it.
- Pause stops animation.
- Ambience changes palette.
- Save slots can load/save/rename/reset.
- Closing/reopening preserves state.
- Reopening after time away changes bloom/clarity/mood gently.
- CPU impact remains low.
- Reduced motion and low power settings work.

## Notes

Keep the aesthetic minimal and premium. Avoid busy game UI. This is a calm pond panel, not a casino aquarium stapled to a laptop by a venture capitalist.
