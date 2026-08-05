import { POND_THEMES } from "./pondDefaults";
import type { PondSaveSlot } from "./pondTypes";

type PondOverlayProps = {
  slot: PondSaveSlot;
  slots: PondSaveSlot[];
  paused: boolean;
  saveDrawerOpen: boolean;
  settingsOpen: boolean;
  onFeed: () => void;
  onCycleTheme: () => void;
  onTogglePause: () => void;
  onToggleSaveDrawer: () => void;
  onToggleSettings: () => void;
  onLoadSlot: (slotId: string) => void;
  onAddSlot: () => void;
  onDuplicateSlot: () => void;
  onRenameSlot: (slotId: string, name: string) => void;
  onResetSlot: (slotId: string) => void;
  onDeleteSlot: (slotId: string) => void;
  onToggleLowPower: () => void;
  onToggleReducedMotion: () => void;
};

export function PondOverlay({
  slot,
  slots,
  paused,
  saveDrawerOpen,
  settingsOpen,
  onFeed,
  onCycleTheme,
  onTogglePause,
  onToggleSaveDrawer,
  onToggleSettings,
  onLoadSlot,
  onAddSlot,
  onDuplicateSlot,
  onRenameSlot,
  onResetSlot,
  onDeleteSlot,
  onToggleLowPower,
  onToggleReducedMotion
}: PondOverlayProps) {
  const theme = POND_THEMES[slot.themeId];

  return (
    <div className="pond-overlay">
      <div className="pond-title-pill" aria-label="Current pond">
        <span className="pond-title-icon">〰</span>
        <span>Zen Pond</span>
        <small>{theme.name}</small>
      </div>

      <div className="pond-left-controls">
        <button className="pond-round-button" type="button" onClick={onFeed} aria-label="Feed fish">
          <span className="pond-button-icon">🐟</span>
          <span>Feed</span>
        </button>

        <button className="pond-round-button" type="button" onClick={onCycleTheme} aria-label="Change ambience">
          <span className="pond-button-icon">🪷</span>
          <span>Ambience</span>
        </button>
      </div>

      <div className="pond-right-controls">
        <button className="pond-round-button" type="button" onClick={onToggleSettings} aria-label="Open pond settings">
          <span className="pond-button-icon">⚙</span>
          <span>Settings</span>
        </button>

        <button className="pond-round-button" type="button" onClick={onToggleSaveDrawer} aria-label="Open pond save slots">
          <span className="pond-button-icon">▣</span>
          <span>Saves</span>
        </button>

        <button className="pond-round-button pond-pause-button" type="button" onClick={onTogglePause} aria-label="Pause pond">
          <span className="pond-button-icon">{paused ? "▶" : "Ⅱ"}</span>
          <span>{paused ? "Resume" : "Pause"}</span>
        </button>
      </div>

      <div className="pond-bottom-status" aria-live="polite">
        <span>Clarity {Math.round(slot.pond.clarity * 100)}%</span>
        <span>Mood {Math.round(slot.pond.mood * 100)}%</span>
        <span>Bloom {Math.round(slot.pond.bloom * 100)}%</span>
      </div>

      {saveDrawerOpen && (
        <section className="pond-drawer pond-save-drawer" aria-label="Pond save slots">
          <header>
            <h3>Save Ponds</h3>
            <button type="button" onClick={onAddSlot} disabled={slots.length >= 6}>+ New</button>
          </header>

          <div className="pond-slot-list">
            {slots.map((saveSlot) => (
              <article
                className={`pond-slot-card ${saveSlot.slotId === slot.slotId ? "is-active" : ""}`}
                key={saveSlot.slotId}
              >
                <button type="button" className="pond-slot-main" onClick={() => onLoadSlot(saveSlot.slotId)}>
                  <strong>{saveSlot.name}</strong>
                  <span>{POND_THEMES[saveSlot.themeId].name} · {saveSlot.fish.length} koi</span>
                </button>
                <div className="pond-slot-actions">
                  <button type="button" onClick={() => {
                    const name = window.prompt("Rename pond", saveSlot.name);
                    if (name?.trim()) onRenameSlot(saveSlot.slotId, name.trim());
                  }}>Rename</button>
                  <button type="button" onClick={() => onResetSlot(saveSlot.slotId)}>Reset</button>
                  <button type="button" onClick={() => onDeleteSlot(saveSlot.slotId)} disabled={slots.length <= 1}>Delete</button>
                </div>
              </article>
            ))}
          </div>

          <button type="button" className="pond-wide-button" onClick={onDuplicateSlot} disabled={slots.length >= 6}>
            Duplicate Current Pond
          </button>
        </section>
      )}

      {settingsOpen && (
        <section className="pond-drawer pond-settings-drawer" aria-label="Pond settings">
          <header>
            <h3>Pond Settings</h3>
          </header>

          <label className="pond-setting-row">
            <span>
              <strong>Low Power Mode</strong>
              <small>12 FPS, fewer particles, lighter rendering.</small>
            </span>
            <input type="checkbox" checked={slot.settings.lowPowerMode} onChange={onToggleLowPower} />
          </label>

          <label className="pond-setting-row">
            <span>
              <strong>Reduced Motion</strong>
              <small>Calmer water, fewer drifting particles.</small>
            </span>
            <input type="checkbox" checked={slot.settings.reducedMotion} onChange={onToggleReducedMotion} />
          </label>
        </section>
      )}
    </div>
  );
}
