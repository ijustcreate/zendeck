# Zen Pond Tab Design Document

## 1. Overview

The Zen Pond tab is a low-impact touch simulation for a secondary ASUS touchscreen. It displays a minimal pond viewed directly from above. The tab should be calm, readable, procedural, and persistent.

The system should work even if the main app is closed for hours or days. It does **not** run in the background. Instead, it stores a `lastUpdatedAt` timestamp and calculates lightweight offline progress the next time the pond opens.

## 2. Visual design

### Camera

- Orthographic top-down view.
- No perspective distortion.
- The lower ASUS display should feel like a shallow pond surface lying flat.

### Composition

- Water fills 100% of tab area.
- UI floats around the edges.
- Center remains mostly clear for fish and touch interaction.
- Use generous spacing and large buttons.

### Visual elements

| Element | Implementation | Notes |
|---|---|---|
| Water | Canvas gradient + subtle caustic lines | No video. |
| Koi | Procedural vector drawing on canvas | 3–7 fish max. |
| Lily pads | Canvas circles/leaf shapes | 1–5 depending on slot progress. |
| Lotus | Canvas layered petals or SVG icon | Rare focal object. |
| Pebbles | Static seeded dots/ovals | Draw to offscreen canvas once if possible. |
| Ripples | Expanding transparent rings | Pool objects, max 18. |
| Bubbles | Small circles rising/fading | Max 28. |
| Petals | Tiny drifting particles | Max 32. |
| Food | Small dots that attract koi | Max 20. |

### Suggested palette

- Water: deep teal, cyan, blue-green.
- Koi: white, orange, red, black accents.
- UI glass: translucent charcoal/teal.
- Accent: soft lotus pink or warm ivory.

## 3. Touch UX

### Main gestures

| Gesture | Result |
|---|---|
| Tap pond | Add ripple at finger position. |
| Drag pond | Add small ripple trail with throttling. |
| Tap koi | Koi briefly glows / name appears. |
| Tap Feed | Add 8–12 food particles near center or recent touch point. |
| Long press pond | Optional: place lily pad/decoration mode later. |

### Button layout

Recommended:

- Top-left: `Zen Pond` title pill.
- Left-middle: `Feed`.
- Left-bottom: `Ambience`.
- Right-top: `Settings`.
- Right-middle/bottom: `Save Slots`.
- Right-bottom: `Pause`.

Buttons should be at least `72px x 72px` on touch hardware.

## 4. State model

Each pond save slot contains:

```ts
type PondSaveSlot = {
  slotId: string;
  name: string;
  createdAt: number;
  updatedAt: number;
  lastOpenedAt: number;
  themeId: PondThemeId;
  pond: {
    clarity: number;       // 0..1
    mood: number;          // 0..1
    bloom: number;         // 0..1
    food: number;          // 0..1
    visits: number;
    totalOpenSeconds: number;
  };
  fish: PondFish[];
  plants: PondPlant[];
  settings: PondSettings;
};
```

### Offline progress

When the user reopens a pond:

1. Calculate elapsed time since `lastOpenedAt`.
2. Clamp elapsed time to a safe cap, such as 72 hours.
3. Apply slow changes:
   - `bloom += elapsedHours * 0.003`
   - `clarity += elapsedHours * 0.001` if not overfed
   - `food -= elapsedHours * 0.02`
   - `mood` moves gently toward neutral if abandoned
4. Do **not** punish the user aggressively.
5. Save the updated slot immediately.

This creates “the pond kept living” without background CPU use.

## 5. Performance budget

### Default runtime

| Setting | Target |
|---|---|
| FPS | 24 default |
| Hidden/inactive FPS | 0 |
| Save interval | 15–30 seconds |
| Max fish | 7 |
| Max ripples | 18 |
| Max particles | 80 total |
| Device pixel ratio | Cap at 1.5 |
| Renderer | 2D Canvas |
| WebGL | Not needed |

### Low Power Mode

A toggle in settings should reduce:

- FPS to 12.
- Fish max to 4.
- Particle caps by 50%.
- Disable caustic line animation.
- Disable blur/glow.
- Reduce save interval to 30 seconds.

### Pause behavior

When paused:

- Stop animation loop.
- Render one static frame.
- Persist state.
- Still allow settings/save UI.

## 6. Accessibility

- Respect `prefers-reduced-motion`.
- Include reduced motion toggle.
- Keep contrast readable.
- Allow sound off.
- No flashing.
- No rapid pulse effects.
- Minimum 44px hit targets; recommended 72px for this app.

## 7. Save-slot UI

### Save drawer

A bottom or right-side drawer with cards:

```txt
[ Pond 1 ] Morning Koi    Last opened: Today
[ Pond 2 ] Rain Garden    Last opened: Yesterday
[ Pond 3 ] Night Lotus    Last opened: 3 days ago
[ + New Pond ]
```

Each card:

- Load
- Rename
- Duplicate
- Reset
- Delete, with confirmation

Minimum: 3 slots. Recommended: 6 slots.

## 8. Settings

| Setting | Type | Default |
|---|---|---|
| Low Power Mode | toggle | true on battery, false plugged in |
| FPS Cap | 12 / 24 / 30 | 24 |
| Particles | Low / Normal / High | Normal |
| Koi Count | 1–7 | 3 |
| Ambience | Morning / Noon / Dusk / Night / Rain | Morning |
| Sound | toggle | Off initially |
| Ripple Sensitivity | Low / Normal / High | Normal |
| Reduced Motion | toggle | auto from OS |
| Show Labels | toggle | true |
| Save Slot Count | 3–6 | 6 |

## 9. Sound design, optional

Do not block implementation on audio.

Potential future audio:

- Soft water tickle.
- Tiny feed plink.
- Rain ambience.
- Button soft tap.

Audio must be optional and default off unless existing app already has sound enabled.

## 10. Integration checklist

- Add `PondTab` to app tab registry.
- Import `pondTab.css`.
- Ensure tab receives full available bottom-screen dimensions.
- Ensure canvas resizes when tab or display size changes.
- Persist state through app close/reopen.
- Pause animation when tab inactive.
- Use existing app theme variables if available.
- Do not interfere with mouse/touchpad tab.

## 11. Acceptance criteria

- Pond tab renders at full width/height of the ASUS lower screen.
- Touching water creates visible ripples.
- Feed button creates food particles and koi move toward them.
- Ambience button cycles visual themes.
- Pause stops animation and lowers CPU.
- Closing/reopening app keeps pond state.
- Reopening after time away applies gentle offline progress.
- At least 3 save slots work.
- CPU/GPU usage remains low compared to other tabs.
- The tab remains usable with reduced motion enabled.

## 12. Edge cases

| Case | Expected behavior |
|---|---|
| localStorage unavailable | Use in-memory state and show small warning. |
| Corrupt save data | Back up corrupt string, create fresh default. |
| Tiny viewport | Collapse labels, keep icons. |
| Huge viewport | Cap DPR and object count. |
| Tab hidden | Stop rAF loop. |
| Battery saver | Enable Low Power Mode if detectable. |
