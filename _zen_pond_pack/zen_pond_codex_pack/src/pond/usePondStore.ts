import { useCallback, useEffect, useMemo, useState } from "react";
import { createDefaultSlot } from "./pondDefaults";
import { getActiveSlot, loadPondState, savePondState, updateActiveSlot } from "./pondPersistence";
import type { PondSaveSlot, PondSaveState, PondThemeId } from "./pondTypes";

const themeOrder: PondThemeId[] = ["morning", "noon", "dusk", "night", "rain"];

export function usePondStore() {
  const [state, setState] = useState<PondSaveState>(() => loadPondState());

  useEffect(() => {
    savePondState(state);
  }, [state]);

  const activeSlot = useMemo(() => getActiveSlot(state), [state]);

  const setActiveSlotId = useCallback((slotId: string) => {
    setState((current) => ({ ...current, activeSlotId: slotId }));
  }, []);

  const updateSlot = useCallback((updater: (slot: PondSaveSlot) => PondSaveSlot) => {
    setState((current) => updateActiveSlot(current, (slot) => ({
      ...updater(slot),
      updatedAt: Date.now()
    })));
  }, []);

  const cycleTheme = useCallback(() => {
    updateSlot((slot) => {
      const index = themeOrder.indexOf(slot.themeId);
      const nextTheme = themeOrder[(index + 1) % themeOrder.length];
      return { ...slot, themeId: nextTheme };
    });
  }, [updateSlot]);

  const togglePauseSetting = useCallback(() => {
    // This is intentionally a UI-level placeholder.
    // Actual paused runtime is held by PondTab local state to avoid saving on every pause frame.
  }, []);

  const renameSlot = useCallback((slotId: string, name: string) => {
    setState((current) => ({
      ...current,
      slots: current.slots.map((slot) =>
        slot.slotId === slotId ? { ...slot, name, updatedAt: Date.now() } : slot
      )
    }));
  }, []);

  const resetSlot = useCallback((slotId: string) => {
    setState((current) => ({
      ...current,
      slots: current.slots.map((slot, index) =>
        slot.slotId === slotId ? { ...createDefaultSlot(index), slotId } : slot
      )
    }));
  }, []);

  const duplicateActiveSlot = useCallback(() => {
    setState((current) => {
      const active = getActiveSlot(current);
      if (current.slots.length >= 6) return current;

      const copy: PondSaveSlot = {
        ...JSON.parse(JSON.stringify(active)),
        slotId: `pond-slot-${Date.now()}`,
        name: `${active.name} Copy`,
        createdAt: Date.now(),
        updatedAt: Date.now(),
        lastOpenedAt: Date.now()
      };

      return {
        ...current,
        activeSlotId: copy.slotId,
        slots: [...current.slots, copy]
      };
    });
  }, []);

  const addSlot = useCallback(() => {
    setState((current) => {
      if (current.slots.length >= 6) return current;
      const slot = createDefaultSlot(current.slots.length);
      return {
        ...current,
        activeSlotId: slot.slotId,
        slots: [...current.slots, slot]
      };
    });
  }, []);

  const deleteSlot = useCallback((slotId: string) => {
    setState((current) => {
      if (current.slots.length <= 1) return current;
      const slots = current.slots.filter((slot) => slot.slotId !== slotId);
      return {
        ...current,
        activeSlotId: current.activeSlotId === slotId ? slots[0].slotId : current.activeSlotId,
        slots
      };
    });
  }, []);

  return {
    state,
    activeSlot,
    setState,
    setActiveSlotId,
    updateSlot,
    cycleTheme,
    togglePauseSetting,
    renameSlot,
    resetSlot,
    duplicateActiveSlot,
    addSlot,
    deleteSlot
  };
}
