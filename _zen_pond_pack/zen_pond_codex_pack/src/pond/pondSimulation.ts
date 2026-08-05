import { POND_THEMES } from "./pondDefaults";
import type { PondFish, PondRuntimeParticle, PondRuntimeState, PondSaveSlot, PondThemeId, PondVec2 } from "./pondTypes";

const TWO_PI = Math.PI * 2;

function clamp(value: number, min: number, max: number): number {
  return Math.max(min, Math.min(max, value));
}

function rand(min: number, max: number): number {
  return min + Math.random() * (max - min);
}

function dist(a: PondVec2, b: PondVec2): number {
  return Math.hypot(a.x - b.x, a.y - b.y);
}

export function makeParticle(
  kind: PondRuntimeParticle["kind"],
  x: number,
  y: number,
  options: Partial<PondRuntimeParticle> = {}
): PondRuntimeParticle {
  const ttlByKind = {
    ripple: rand(1.2, 2.0),
    bubble: rand(2.0, 4.0),
    petal: rand(8.0, 14.0),
    food: rand(8.0, 12.0)
  };

  return {
    id: `${kind}-${Date.now()}-${Math.random().toString(36).slice(2, 8)}`,
    kind,
    x,
    y,
    vx: options.vx ?? rand(-4, 4),
    vy: options.vy ?? rand(-4, 4),
    age: 0,
    ttl: options.ttl ?? ttlByKind[kind],
    size: options.size ?? rand(2, 8),
    alpha: options.alpha ?? 1
  };
}

export function addRipple(state: PondRuntimeState, x: number, y: number): void {
  const maxRipples = state.slot.settings.lowPowerMode ? 8 : 18;
  state.particles.push(makeParticle("ripple", x, y, { size: 6, ttl: 1.4 }));
  trimParticles(state, "ripple", maxRipples);
}

export function addFood(state: PondRuntimeState, x = state.width * 0.5, y = state.height * 0.5): void {
  const count = state.slot.settings.lowPowerMode ? 6 : 10;
  for (let i = 0; i < count; i++) {
    state.particles.push(makeParticle("food", x + rand(-35, 35), y + rand(-18, 18), {
      size: rand(2, 4),
      ttl: rand(7, 11),
      vx: rand(-8, 8),
      vy: rand(-5, 5)
    }));
  }
  trimParticles(state, "food", state.slot.settings.lowPowerMode ? 10 : 20);
}

function trimParticles(
  state: PondRuntimeState,
  kind: PondRuntimeParticle["kind"],
  max: number
): void {
  const matching = state.particles.filter((p) => p.kind === kind);
  const overflow = matching.length - max;
  if (overflow <= 0) return;

  let removed = 0;
  state.particles = state.particles.filter((p) => {
    if (p.kind !== kind) return true;
    if (removed < overflow) {
      removed += 1;
      return false;
    }
    return true;
  });
}

export function updatePond(state: PondRuntimeState, dt: number): void {
  if (state.paused) return;

  const lowPower = state.slot.settings.lowPowerMode || state.slot.settings.reducedMotion;

  // Occasionally spawn small bubbles/petals, capped.
  if (!lowPower && Math.random() < dt * 0.8) {
    state.particles.push(makeParticle("bubble", rand(0, state.width), state.height + 10, {
      vx: rand(-3, 3),
      vy: rand(-18, -8),
      size: rand(1.5, 4)
    }));
    trimParticles(state, "bubble", 28);
  }

  if (!lowPower && Math.random() < dt * 0.35) {
    state.particles.push(makeParticle("petal", rand(0, state.width), rand(-15, 20), {
      vx: rand(-8, 8),
      vy: rand(3, 10),
      size: rand(3, 7),
      ttl: rand(10, 18)
    }));
    trimParticles(state, "petal", 32);
  }

  updateFish(state, dt);
  updateParticles(state, dt);
}

function updateFish(state: PondRuntimeState, dt: number): void {
  const food = state.particles.filter((p) => p.kind === "food");
  const slot = state.slot;

  for (const fish of slot.fish) {
    const nearestFood = food
      .map((p) => ({ p, d: dist(fish, p) }))
      .sort((a, b) => a.d - b.d)[0];

    if (nearestFood && nearestFood.d < 280) {
      fish.target = nearestFood.p;
    } else if (!fish.target || dist(fish, fish.target) < 30 || Math.random() < dt * 0.12) {
      fish.target = {
        x: rand(state.width * 0.1, state.width * 0.9),
        y: rand(state.height * 0.16, state.height * 0.86)
      };
    }

    const targetAngle = Math.atan2(fish.target.y - fish.y, fish.target.x - fish.x);
    let delta = targetAngle - fish.angle;
    while (delta > Math.PI) delta -= TWO_PI;
    while (delta < -Math.PI) delta += TWO_PI;

    fish.angle += clamp(delta, -dt * 1.6, dt * 1.6);
    const speed = fish.speed * (nearestFood ? 1.55 : 1);
    fish.vx = Math.cos(fish.angle) * speed;
    fish.vy = Math.sin(fish.angle) * speed;

    fish.x += fish.vx * dt;
    fish.y += fish.vy * dt;

    const margin = fish.size * 1.6;
    if (fish.x < margin || fish.x > state.width - margin) {
      fish.angle = Math.PI - fish.angle;
      fish.x = clamp(fish.x, margin, state.width - margin);
    }
    if (fish.y < margin || fish.y > state.height - margin) {
      fish.angle = -fish.angle;
      fish.y = clamp(fish.y, margin, state.height - margin);
    }

    // Eat close food particles.
    state.particles = state.particles.filter((p) => {
      if (p.kind !== "food") return true;
      return dist(fish, p) > fish.size * 0.9;
    });
  }
}

function updateParticles(state: PondRuntimeState, dt: number): void {
  for (const p of state.particles) {
    p.age += dt;
    p.x += p.vx * dt;
    p.y += p.vy * dt;

    if (p.kind === "petal") {
      p.x += Math.sin((state.time + p.age) * 1.4) * dt * 5;
    }

    p.alpha = clamp(1 - p.age / p.ttl, 0, 1);
  }

  state.particles = state.particles.filter((p) => {
    if (p.age >= p.ttl) return false;
    if (p.kind === "bubble" && p.y < -20) return false;
    if (p.kind === "petal" && p.y > state.height + 30) return false;
    return true;
  });
}

export function drawPond(ctx: CanvasRenderingContext2D, state: PondRuntimeState): void {
  const { width, height, slot } = state;
  const theme = POND_THEMES[slot.themeId];

  ctx.clearRect(0, 0, width, height);

  drawWater(ctx, width, height, slot.themeId);
  drawPebbles(ctx, width, height, theme.shadow);
  drawPlants(ctx, state);
  drawParticlesBehindFish(ctx, state);
  drawFish(ctx, state);
  drawParticlesAboveFish(ctx, state);
  drawVignette(ctx, width, height);
}

function drawWater(ctx: CanvasRenderingContext2D, width: number, height: number, themeId: PondThemeId): void {
  const theme = POND_THEMES[themeId];
  const gradient = ctx.createLinearGradient(0, 0, width, height);
  gradient.addColorStop(0, theme.waterTop);
  gradient.addColorStop(1, theme.waterBottom);
  ctx.fillStyle = gradient;
  ctx.fillRect(0, 0, width, height);

  // Cheap caustic threads.
  ctx.save();
  ctx.globalAlpha = themeId === "night" ? 0.08 : 0.13;
  ctx.strokeStyle = theme.accent;
  ctx.lineWidth = 1;
  const spacing = 46;
  for (let y = -spacing; y < height + spacing; y += spacing) {
    ctx.beginPath();
    for (let x = 0; x <= width; x += 20) {
      const wave = Math.sin(x * 0.018 + y * 0.01 + performance.now() * 0.00035) * 8;
      if (x === 0) ctx.moveTo(x, y + wave);
      else ctx.lineTo(x, y + wave);
    }
    ctx.stroke();
  }
  ctx.restore();
}

function drawPebbles(ctx: CanvasRenderingContext2D, width: number, height: number, shadow: string): void {
  // Deterministic pseudo-random pebbles based on index, not frame-random.
  ctx.save();
  ctx.globalAlpha = 0.18;
  for (let i = 0; i < 80; i++) {
    const x = ((Math.sin(i * 91.7) + 1) * 0.5) * width;
    const y = ((Math.sin(i * 37.3 + 4) + 1) * 0.5) * height;
    const r = 5 + ((Math.sin(i * 17.1) + 1) * 0.5) * 18;
    ctx.fillStyle = i % 3 === 0 ? "rgba(255,255,255,0.18)" : shadow;
    ctx.beginPath();
    ctx.ellipse(x, y, r * 1.25, r * 0.78, i, 0, TWO_PI);
    ctx.fill();
  }
  ctx.restore();
}

function drawPlants(ctx: CanvasRenderingContext2D, state: PondRuntimeState): void {
  const { width, height, slot } = state;
  for (const plant of slot.plants) {
    const x = plant.x * width;
    const y = plant.y * height;
    const size = plant.size * (0.7 + plant.growth * 0.45);

    if (plant.type === "lilyPad") drawLilyPad(ctx, x, y, size, plant.rotation);
    if (plant.type === "lotus") drawLotus(ctx, x, y, size, plant.rotation);
  }
}

function drawLilyPad(ctx: CanvasRenderingContext2D, x: number, y: number, size: number, rot: number): void {
  ctx.save();
  ctx.translate(x, y);
  ctx.rotate(rot);
  ctx.fillStyle = "rgba(94, 150, 76, 0.86)";
  ctx.strokeStyle = "rgba(220, 255, 185, 0.38)";
  ctx.lineWidth = 2;
  ctx.beginPath();
  ctx.moveTo(0, 0);
  ctx.arc(0, 0, size, 0.22, TWO_PI - 0.42);
  ctx.closePath();
  ctx.fill();
  ctx.stroke();

  ctx.globalAlpha = 0.22;
  ctx.strokeStyle = "#eaffcf";
  for (let i = 0; i < 9; i++) {
    const a = i * TWO_PI / 9;
    ctx.beginPath();
    ctx.moveTo(0, 0);
    ctx.lineTo(Math.cos(a) * size * 0.82, Math.sin(a) * size * 0.82);
    ctx.stroke();
  }
  ctx.restore();
}

function drawLotus(ctx: CanvasRenderingContext2D, x: number, y: number, size: number, rot: number): void {
  ctx.save();
  ctx.translate(x, y);
  ctx.rotate(rot);
  for (let ring = 0; ring < 3; ring++) {
    const petals = 8 + ring * 2;
    for (let i = 0; i < petals; i++) {
      const a = i * TWO_PI / petals + ring * 0.2;
      ctx.save();
      ctx.rotate(a);
      ctx.fillStyle = ring === 0 ? "rgba(255, 218, 232, 0.95)" : "rgba(255, 246, 250, 0.9)";
      ctx.beginPath();
      ctx.ellipse(size * 0.25, 0, size * 0.28, size * 0.11, 0, 0, TWO_PI);
      ctx.fill();
      ctx.restore();
    }
  }
  ctx.fillStyle = "rgba(255, 196, 74, 0.92)";
  ctx.beginPath();
  ctx.arc(0, 0, size * 0.13, 0, TWO_PI);
  ctx.fill();
  ctx.restore();
}

function drawFish(ctx: CanvasRenderingContext2D, state: PondRuntimeState): void {
  for (const fish of state.slot.fish) {
    drawSingleFish(ctx, fish, state.time);
  }
}

function drawSingleFish(ctx: CanvasRenderingContext2D, fish: PondFish, time: number): void {
  const wiggle = Math.sin(time * 4 + fish.x * 0.02) * 0.12;
  ctx.save();
  ctx.translate(fish.x, fish.y);
  ctx.rotate(fish.angle + wiggle);

  // Shadow
  ctx.fillStyle = "rgba(0,0,0,0.16)";
  ctx.beginPath();
  ctx.ellipse(4, 7, fish.size * 0.62, fish.size * 0.25, 0, 0, TWO_PI);
  ctx.fill();

  // Tail
  ctx.fillStyle = "rgba(245, 250, 255, 0.62)";
  ctx.beginPath();
  ctx.moveTo(-fish.size * 0.72, 0);
  ctx.lineTo(-fish.size * 1.06, -fish.size * 0.25);
  ctx.lineTo(-fish.size * 0.96, 0);
  ctx.lineTo(-fish.size * 1.06, fish.size * 0.25);
  ctx.closePath();
  ctx.fill();

  // Body
  ctx.fillStyle = fish.pattern === "ghost" ? "rgba(230,235,226,0.82)" : "rgba(255,255,250,0.92)";
  ctx.beginPath();
  ctx.ellipse(0, 0, fish.size * 0.7, fish.size * 0.28, 0, 0, TWO_PI);
  ctx.fill();

  // Pattern patches
  const patches = getFishPatchColors(fish.pattern);
  for (let i = 0; i < patches.length; i++) {
    ctx.fillStyle = patches[i];
    ctx.beginPath();
    ctx.ellipse(
      -fish.size * 0.24 + i * fish.size * 0.25,
      Math.sin(i * 1.7) * fish.size * 0.06,
      fish.size * 0.18,
      fish.size * 0.16,
      0.4,
      0,
      TWO_PI
    );
    ctx.fill();
  }

  // Fins
  ctx.fillStyle = "rgba(245, 250, 255, 0.55)";
  ctx.beginPath();
  ctx.ellipse(-fish.size * 0.05, -fish.size * 0.3, fish.size * 0.18, fish.size * 0.06, -0.5, 0, TWO_PI);
  ctx.fill();
  ctx.beginPath();
  ctx.ellipse(-fish.size * 0.05, fish.size * 0.3, fish.size * 0.18, fish.size * 0.06, 0.5, 0, TWO_PI);
  ctx.fill();

  // Nose highlight
  ctx.fillStyle = "rgba(255,255,255,0.55)";
  ctx.beginPath();
  ctx.arc(fish.size * 0.54, -fish.size * 0.04, fish.size * 0.045, 0, TWO_PI);
  ctx.fill();

  ctx.restore();
}

function getFishPatchColors(pattern: PondFish["pattern"]): string[] {
  switch (pattern) {
    case "kohaku":
      return ["#ec6b3d", "#f04e2f", "#de7a45"];
    case "sanke":
      return ["#e85735", "#1f2933", "#f06d3f"];
    case "showa":
      return ["#1d2730", "#e95635", "#111827"];
    case "tancho":
      return ["#e74831"];
    case "ghost":
      return ["rgba(195,210,192,0.38)", "rgba(255,255,255,0.35)"];
  }
}

function drawParticlesBehindFish(ctx: CanvasRenderingContext2D, state: PondRuntimeState): void {
  for (const p of state.particles) {
    if (p.kind === "ripple") drawRipple(ctx, p);
  }
}

function drawParticlesAboveFish(ctx: CanvasRenderingContext2D, state: PondRuntimeState): void {
  for (const p of state.particles) {
    if (p.kind === "bubble") drawBubble(ctx, p);
    if (p.kind === "petal") drawPetal(ctx, p);
    if (p.kind === "food") drawFood(ctx, p);
  }
}

function drawRipple(ctx: CanvasRenderingContext2D, p: PondRuntimeParticle): void {
  const r = p.size + p.age * 52;
  ctx.save();
  ctx.globalAlpha = p.alpha * 0.34;
  ctx.strokeStyle = "rgba(255,255,255,0.85)";
  ctx.lineWidth = 2;
  ctx.beginPath();
  ctx.arc(p.x, p.y, r, 0, TWO_PI);
  ctx.stroke();
  ctx.globalAlpha *= 0.4;
  ctx.beginPath();
  ctx.arc(p.x, p.y, r * 0.68, 0, TWO_PI);
  ctx.stroke();
  ctx.restore();
}

function drawBubble(ctx: CanvasRenderingContext2D, p: PondRuntimeParticle): void {
  ctx.save();
  ctx.globalAlpha = p.alpha * 0.45;
  ctx.strokeStyle = "rgba(255,255,255,0.75)";
  ctx.beginPath();
  ctx.arc(p.x, p.y, p.size, 0, TWO_PI);
  ctx.stroke();
  ctx.restore();
}

function drawPetal(ctx: CanvasRenderingContext2D, p: PondRuntimeParticle): void {
  ctx.save();
  ctx.translate(p.x, p.y);
  ctx.rotate(p.age * 0.7);
  ctx.globalAlpha = p.alpha * 0.82;
  ctx.fillStyle = "rgba(255, 222, 232, 0.92)";
  ctx.beginPath();
  ctx.ellipse(0, 0, p.size * 1.4, p.size * 0.55, 0, 0, TWO_PI);
  ctx.fill();
  ctx.restore();
}

function drawFood(ctx: CanvasRenderingContext2D, p: PondRuntimeParticle): void {
  ctx.save();
  ctx.globalAlpha = p.alpha;
  ctx.fillStyle = "rgba(255, 218, 116, 0.9)";
  ctx.beginPath();
  ctx.arc(p.x, p.y, p.size, 0, TWO_PI);
  ctx.fill();
  ctx.restore();
}

function drawVignette(ctx: CanvasRenderingContext2D, width: number, height: number): void {
  const gradient = ctx.createRadialGradient(
    width * 0.5,
    height * 0.46,
    Math.min(width, height) * 0.18,
    width * 0.5,
    height * 0.5,
    Math.max(width, height) * 0.72
  );
  gradient.addColorStop(0, "rgba(255,255,255,0.04)");
  gradient.addColorStop(1, "rgba(0,10,18,0.32)");
  ctx.fillStyle = gradient;
  ctx.fillRect(0, 0, width, height);
}
