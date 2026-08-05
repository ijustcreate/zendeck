export type PondThemeId = "morning" | "noon" | "dusk" | "night" | "rain";

export type PondVec2 = {
  x: number;
  y: number;
};

export type PondFish = {
  id: string;
  name: string;
  x: number;
  y: number;
  vx: number;
  vy: number;
  angle: number;
  speed: number;
  size: number;
  pattern: "kohaku" | "sanke" | "showa" | "tancho" | "ghost";
  mood: number;
  target?: PondVec2;
};

export type PondPlant = {
  id: string;
  type: "lilyPad" | "lotus" | "grass";
  x: number;
  y: number;
  size: number;
  rotation: number;
  growth: number;
};

export type PondSettings = {
  lowPowerMode: boolean;
  fpsCap: 12 | 24 | 30;
  particles: "low" | "normal" | "high";
  soundEnabled: boolean;
  reducedMotion: boolean;
  showLabels: boolean;
  rippleSensitivity: "low" | "normal" | "high";
};

export type PondRuntimeParticle = {
  id: string;
  kind: "ripple" | "bubble" | "petal" | "food";
  x: number;
  y: number;
  vx: number;
  vy: number;
  age: number;
  ttl: number;
  size: number;
  alpha: number;
};

export type PondSlotStats = {
  clarity: number;
  mood: number;
  bloom: number;
  food: number;
  visits: number;
  totalOpenSeconds: number;
};

export type PondSaveSlot = {
  slotId: string;
  name: string;
  createdAt: number;
  updatedAt: number;
  lastOpenedAt: number;
  themeId: PondThemeId;
  pond: PondSlotStats;
  fish: PondFish[];
  plants: PondPlant[];
  settings: PondSettings;
};

export type PondSaveState = {
  version: 1;
  activeSlotId: string;
  slots: PondSaveSlot[];
};

export type PondRuntimeState = {
  width: number;
  height: number;
  time: number;
  slot: PondSaveSlot;
  particles: PondRuntimeParticle[];
  lastTouch?: PondVec2;
  paused: boolean;
};
