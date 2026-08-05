import { createDefaultPondState, POND_STORAGE_KEY } from "./pondDefaults";
import type { PondSaveSlot, PondSaveState } from "./pondTypes";

const MAX_OFFLINE_HOURS = 72;

function clamp01(value: number): number {
  return Math.max(0, Math.min(1, value));
}

export function applyOfflineProgress(slot: PondSaveSlot, now = Date.now()): PondSaveSlot {
  const elapsedMs = Math.max(0, now - (slot.lastOpenedAt || now));
  const elapsedHours = Math.min(elapsedMs / 36e5, MAX_OFFLINE_HOURS);

  if (elapsedHours <= 0.01) {
    return { ...slot, lastOpenedAt: now, updatedAt: now };
  }

  const food = clamp01(slot.pond.food - elapsedHours * 0.02);
  const overfedPenalty = slot.pond.food > 0.8 ? elapsedHours * 0.0015 : 0;

  const clarity = clamp01(slot.pond.clarity + elapsedHours * 0.001 - overfedPenalty);
  const bloom = clamp01(slot.pond.bloom + elapsedHours * 0.003);

  // Mood drifts gently toward neutral, then gets a tiny bump for returning.
  const neutralMood = 0.58;
  const moodDrift = (neutralMood - slot.pond.mood) * Math.min(0.35, elapsedHours / 72);
  const mood = clamp01(slot.pond.mood + moodDrift + 0.015);

  return {
    ...slot,
    lastOpenedAt: now,
    updatedAt: now,
    pond: {
      ...slot.pond,
      food,
      clarity,
      bloom,
      mood,
      visits: slot.pond.visits + 1
    },
    plants: slot.plants.map((plant) => ({
      ...plant,
      growth: clamp01(plant.growth + elapsedHours * 0.002)
    }))
  };
}

function isValidState(value: unknown): value is PondSaveState {
  if (!value || typeof value !== "object") return false;
  const state = value as PondSaveState;
  return state.version === 1 && Array.isArray(state.slots) && typeof state.activeSlotId === "string";
}

export function loadPondState(storage: Storage = window.localStorage): PondSaveState {
  try {
    const raw = storage.getItem(POND_STORAGE_KEY);
    if (!raw) return createDefaultPondState();

    const parsed = JSON.parse(raw);
    if (!isValidState(parsed)) return createDefaultPondState();

    const now = Date.now();
    const repaired: PondSaveState = {
      ...parsed,
      slots: parsed.slots.map((slot) =>
        slot.slotId === parsed.activeSlotId ? applyOfflineProgress(slot, now) : slot
      )
    };

    savePondState(repaired, storage);
    return repaired;
  } catch {
    return createDefaultPondState();
  }
}

export function savePondState(state: PondSaveState, storage: Storage = window.localStorage): void {
  try {
    storage.setItem(POND_STORAGE_KEY, JSON.stringify(state));
  } catch {
    // Storage can fail in private mode or locked-down environments.
    // The UI should still run with in-memory state.
  }
}

export function getActiveSlot(state: PondSaveState): PondSaveSlot {
  return state.slots.find((slot) => slot.slotId === state.activeSlotId) ?? state.slots[0];
}

export function updateActiveSlot(
  state: PondSaveState,
  updater: (slot: PondSaveSlot) => PondSaveSlot
): PondSaveState {
  const slots = state.slots.map((slot) =>
    slot.slotId === state.activeSlotId ? updater(slot) : slot
  );
  return { ...state, slots };
}
