import type { PondFish, PondPlant, PondSaveSlot, PondSaveState, PondSettings, PondThemeId } from "./pondTypes";

const now = () => Date.now();

export const POND_STORAGE_KEY = "felix.asus.zenPond.v1";

export const DEFAULT_POND_SETTINGS: PondSettings = {
  lowPowerMode: false,
  fpsCap: 24,
  particles: "normal",
  soundEnabled: false,
  reducedMotion: false,
  showLabels: true,
  rippleSensitivity: "normal"
};

const fishNames = ["Momo", "Pixel", "Lotus", "Pebble", "Ghost", "Saffron", "Comet"];

function makeFish(index: number, width = 1200, height = 420): PondFish {
  const patterns: PondFish["pattern"][] = ["kohaku", "sanke", "showa", "tancho", "ghost"];
  return {
    id: `fish-${index}-${Math.random().toString(36).slice(2, 8)}`,
    name: fishNames[index % fishNames.length],
    x: width * (0.25 + 0.12 * index),
    y: height * (0.35 + 0.12 * ((index + 1) % 3)),
    vx: 0,
    vy: 0,
    angle: Math.random() * Math.PI * 2,
    speed: 12 + Math.random() * 10,
    size: 34 + Math.random() * 10,
    pattern: patterns[index % patterns.length],
    mood: 0.7
  };
}

function makePlant(index: number): PondPlant {
  const presets = [
    { type: "lilyPad" as const, x: 0.16, y: 0.38, size: 62 },
    { type: "lilyPad" as const, x: 0.84, y: 0.68, size: 70 },
    { type: "lotus" as const, x: 0.72, y: 0.62, size: 46 }
  ];
  const p = presets[index % presets.length];
  return {
    id: `plant-${index}-${Math.random().toString(36).slice(2, 8)}`,
    type: p.type,
    x: p.x,
    y: p.y,
    size: p.size,
    rotation: Math.random() * Math.PI * 2,
    growth: 0.65 + Math.random() * 0.25
  };
}

export function createDefaultSlot(slotIndex = 0, themeId: PondThemeId = "morning"): PondSaveSlot {
  const t = now();
  return {
    slotId: `pond-slot-${slotIndex + 1}`,
    name: slotIndex === 0 ? "Morning Koi" : `Pond ${slotIndex + 1}`,
    createdAt: t,
    updatedAt: t,
    lastOpenedAt: t,
    themeId,
    pond: {
      clarity: 0.86,
      mood: 0.72,
      bloom: 0.35,
      food: 0.15,
      visits: 0,
      totalOpenSeconds: 0
    },
    fish: [makeFish(0), makeFish(1), makeFish(2)],
    plants: [makePlant(0), makePlant(1), makePlant(2)],
    settings: { ...DEFAULT_POND_SETTINGS }
  };
}

export function createDefaultPondState(): PondSaveState {
  const slots = [
    createDefaultSlot(0, "morning"),
    createDefaultSlot(1, "rain"),
    createDefaultSlot(2, "night")
  ];
  slots[1].name = "Rain Garden";
  slots[2].name = "Night Lotus";
  return {
    version: 1,
    activeSlotId: slots[0].slotId,
    slots
  };
}

export const POND_THEMES: Record<PondThemeId, {
  name: string;
  waterTop: string;
  waterBottom: string;
  accent: string;
  shadow: string;
}> = {
  morning: {
    name: "Morning",
    waterTop: "#7ed8d8",
    waterBottom: "#0c5264",
    accent: "#f8e7c6",
    shadow: "rgba(4, 24, 32, 0.38)"
  },
  noon: {
    name: "Noon",
    waterTop: "#6dd7e8",
    waterBottom: "#126d7c",
    accent: "#ffffff",
    shadow: "rgba(6, 35, 42, 0.32)"
  },
  dusk: {
    name: "Dusk",
    waterTop: "#586fa2",
    waterBottom: "#162b4d",
    accent: "#ffd1b8",
    shadow: "rgba(4, 10, 24, 0.48)"
  },
  night: {
    name: "Night",
    waterTop: "#172d4a",
    waterBottom: "#071222",
    accent: "#d8ecff",
    shadow: "rgba(0, 0, 0, 0.62)"
  },
  rain: {
    name: "Rain",
    waterTop: "#7aaeb5",
    waterBottom: "#1d4957",
    accent: "#dffaff",
    shadow: "rgba(4, 18, 24, 0.42)"
  }
};
