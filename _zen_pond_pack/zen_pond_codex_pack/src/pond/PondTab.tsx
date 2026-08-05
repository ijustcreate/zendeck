import { useEffect, useRef, useState } from "react";
import { PondCanvas } from "./PondCanvas";
import { PondOverlay } from "./PondOverlay";
import { savePondState } from "./pondPersistence";
import { usePondStore } from "./usePondStore";
import "./pondTab.css";

export function PondTab() {
  const {
    state,
    activeSlot,
    setActiveSlotId,
    updateSlot,
    cycleTheme,
    renameSlot,
    resetSlot,
    duplicateActiveSlot,
    addSlot,
    deleteSlot
  } = usePondStore();

  const [paused, setPaused] = useState(false);
  const [saveDrawerOpen, setSaveDrawerOpen] = useState(false);
  const [settingsOpen, setSettingsOpen] = useState(false);
  const feedRef = useRef<(() => void) | null>(null);
  const openStartedAtRef = useRef(Date.now());

  useEffect(() => {
    const saveNow = () => {
      const now = Date.now();
      updateSlot((slot) => ({
        ...slot,
        updatedAt: now,
        lastOpenedAt: now,
        pond: {
          ...slot.pond,
          totalOpenSeconds: slot.pond.totalOpenSeconds + Math.floor((now - openStartedAtRef.current) / 1000)
        }
      }));
      openStartedAtRef.current = now;
      savePondState(state);
    };

    const interval = window.setInterval(saveNow, activeSlot.settings.lowPowerMode ? 30000 : 15000);

    const handleVisibility = () => {
      if (document.visibilityState === "hidden") saveNow();
    };

    document.addEventListener("visibilitychange", handleVisibility);
    window.addEventListener("beforeunload", saveNow);

    return () => {
      window.clearInterval(interval);
      document.removeEventListener("visibilitychange", handleVisibility);
      window.removeEventListener("beforeunload", saveNow);
      saveNow();
    };
    // Intentionally not depending on whole state object to avoid interval churn.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [activeSlot.slotId, activeSlot.settings.lowPowerMode, updateSlot]);

  function handleFeed() {
    feedRef.current?.();
    updateSlot((slot) => ({
      ...slot,
      pond: {
        ...slot.pond,
        food: Math.min(1, slot.pond.food + 0.12),
        mood: Math.min(1, slot.pond.mood + 0.025)
      }
    }));
  }

  function toggleLowPower() {
    updateSlot((slot) => ({
      ...slot,
      settings: {
        ...slot.settings,
        lowPowerMode: !slot.settings.lowPowerMode,
        fpsCap: !slot.settings.lowPowerMode ? 12 : 24
      }
    }));
  }

  function toggleReducedMotion() {
    updateSlot((slot) => ({
      ...slot,
      settings: {
        ...slot.settings,
        reducedMotion: !slot.settings.reducedMotion
      }
    }));
  }

  return (
    <section className="pond-tab-root" data-paused={paused ? "true" : "false"}>
      <PondCanvas slot={activeSlot} paused={paused} onFeedRequestRef={feedRef} />

      <PondOverlay
        slot={activeSlot}
        slots={state.slots}
        paused={paused}
        saveDrawerOpen={saveDrawerOpen}
        settingsOpen={settingsOpen}
        onFeed={handleFeed}
        onCycleTheme={cycleTheme}
        onTogglePause={() => setPaused((value) => !value)}
        onToggleSaveDrawer={() => setSaveDrawerOpen((value) => !value)}
        onToggleSettings={() => setSettingsOpen((value) => !value)}
        onLoadSlot={setActiveSlotId}
        onAddSlot={addSlot}
        onDuplicateSlot={duplicateActiveSlot}
        onRenameSlot={renameSlot}
        onResetSlot={resetSlot}
        onDeleteSlot={deleteSlot}
        onToggleLowPower={toggleLowPower}
        onToggleReducedMotion={toggleReducedMotion}
      />
    </section>
  );
}
