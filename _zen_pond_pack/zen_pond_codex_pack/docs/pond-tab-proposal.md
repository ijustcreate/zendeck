# Zen Pond Tab Proposal

## Working name

**Zen Pond**
A calm, top-down, low-resource pond simulation for the ASUS lower touch display.

## Product concept

Zen Pond is a passive, touch-friendly pond tab that turns the lower ASUS screen into a small living surface: koi drift, lily pads float, petals wander, water ripples from touch, and the pond quietly changes over time.

It should feel like a tiny ritual object, not a game demanding rent, blood, or a login. The user can feed fish, tune ambience, save multiple ponds, and return later to see gentle progress.

## Primary goals

1. **Low machine impact**
   - Canvas-based renderer.
   - FPS capped by default.
   - Minimal DOM.
   - Tiny vector assets.
   - Pauses or slows when not visible.
   - No video loops.

2. **Touch-first tabletop design**
   - Large buttons.
   - No precise clicking required.
   - Works flat on a desk/table.
   - No hover-only controls.
   - Avoid UI near palm-rest danger zones where possible.

3. **Persistent soft progression**
   - Ponds remember fish count, plant growth, clarity, mood, and last-opened time.
   - Offline progress is calculated using timestamps, not background simulation.
   - Fish should not die or punish the user harshly. This is a pond, not capitalism in a bowl.

4. **Multiple save slots**
   - Minimum 3.
   - Recommended 6.
   - Each pond has a name, theme, fish, plants, clarity, mood, and timestamp.
   - User can duplicate/reset a slot.

5. **Procedural beauty**
   - Koi paths use simple steering.
   - Water caustics use cheap layered sine/noise effects.
   - Ripples are short-lived rings.
   - Particles are tiny, pooled, and capped.

## Suggested tab placement

Add the tab as:

- `Pond`
- Icon: lotus or fish
- Position: near meditation/focus/ambience tabs, not in hotkeys/macros.

## Core interactions

| Interaction | Behavior |
|---|---|
| Tap water | Create ripple. Nearby koi gently investigate. |
| Drag finger | Draws a soft ripple trail. |
| Feed button | Drops food particles. Koi approach and mood improves. |
| Ambience button | Cycles ambience: Morning, Noon, Dusk, Night, Rain. |
| Pause button | Freezes animation but keeps state. |
| Save button | Opens save-slot drawer. |
| Settings | Opens low-impact controls and accessibility options. |

## Emotional target

A tiny living world with no moralizing, no notifications, no fake productivity shame.
It should feel like the laptop briefly remembered water exists.

## Non-goals

- No complex aquarium management.
- No breeding system for now.
- No network sync.
- No marketplace.
- No heavy shaders.
- No required sound.
- No failure state.

## Implementation summary

Build a standalone `PondTab` module:

```txt
src/pond/
  PondTab.tsx
  PondCanvas.tsx
  PondOverlay.tsx
  pondSimulation.ts
  pondPersistence.ts
  pondDefaults.ts
  pondTypes.ts
  usePondStore.ts
  pondTab.css
```

Use `localStorage` first. If the existing app already has a persistence layer, adapt `pondPersistence.ts` to it.
