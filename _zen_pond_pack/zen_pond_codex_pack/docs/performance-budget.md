# Zen Pond Performance Budget

## Hard constraints

- Renderer: Canvas 2D.
- No video backgrounds.
- No physics engine.
- No particle library.
- No WebGL required.
- No animation while hidden.
- No per-frame React state updates.

## Main loop

Use `requestAnimationFrame`, but throttle updates manually.

Default:

```ts
fpsCap = 24;
frameInterval = 1000 / fpsCap;
```

Low Power:

```ts
fpsCap = 12;
```

Only React state changes for UI operations. The simulation state should live in refs/plain objects during animation.

## DPR cap

```ts
const dpr = Math.min(window.devicePixelRatio || 1, 1.5);
```

This avoids making the ASUS lower display burn cycles drawing invisible luxury pixels for the gods of benchmark vanity.

## Object caps

```ts
const caps = {
  fish: 7,
  ripples: 18,
  bubbles: 28,
  petals: 32,
  food: 20
};
```

Low Power:

```ts
fish: 4
ripples: 8
bubbles: 12
petals: 12
food: 10
```

## Persistence cadence

Save on:

- Slot change.
- Settings change.
- Pause.
- Tab unmount.
- Document visibility hidden.
- Every 15–30 seconds while open.

Never save every frame.

## Offline progress

Use timestamp math.

```ts
const elapsedMs = Date.now() - slot.lastOpenedAt;
const elapsedHours = Math.min(elapsedMs / 36e5, 72);
```

Do not simulate individual fish movement while closed. Update summary variables only:

- clarity
- mood
- bloom
- food
- totalOpenSeconds
- lastOpenedAt

## Reduced motion

If `prefers-reduced-motion: reduce`:

- Use 12 FPS.
- Disable drifting petals or reduce heavily.
- Disable caustic motion.
- Keep touch ripples but make them slower/subtler.
