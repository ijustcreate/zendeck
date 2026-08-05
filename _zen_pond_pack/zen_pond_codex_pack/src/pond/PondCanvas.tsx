import { useEffect, useMemo, useRef } from "react";
import { addFood, addRipple, drawPond, updatePond } from "./pondSimulation";
import type { PondRuntimeState, PondSaveSlot } from "./pondTypes";

type PondCanvasProps = {
  slot: PondSaveSlot;
  paused: boolean;
  onFeedRequestRef?: React.MutableRefObject<(() => void) | null>;
};

export function PondCanvas({ slot, paused, onFeedRequestRef }: PondCanvasProps) {
  const canvasRef = useRef<HTMLCanvasElement | null>(null);
  const runtimeRef = useRef<PondRuntimeState | null>(null);
  const lastFrameRef = useRef<number>(0);
  const accumulatorRef = useRef<number>(0);
  const touchThrottleRef = useRef<number>(0);

  const fpsCap = useMemo(() => {
    if (slot.settings.reducedMotion || slot.settings.lowPowerMode) return 12;
    return slot.settings.fpsCap;
  }, [slot.settings.fpsCap, slot.settings.lowPowerMode, slot.settings.reducedMotion]);

  useEffect(() => {
    const canvas = canvasRef.current;
    if (!canvas) return;

    const resize = () => {
      const parent = canvas.parentElement;
      if (!parent) return;

      const rect = parent.getBoundingClientRect();
      const dpr = Math.min(window.devicePixelRatio || 1, 1.5);

      canvas.width = Math.max(1, Math.floor(rect.width * dpr));
      canvas.height = Math.max(1, Math.floor(rect.height * dpr));
      canvas.style.width = `${rect.width}px`;
      canvas.style.height = `${rect.height}px`;

      const ctx = canvas.getContext("2d");
      if (ctx) ctx.setTransform(dpr, 0, 0, dpr, 0, 0);

      const width = rect.width;
      const height = rect.height;

      runtimeRef.current = {
        width,
        height,
        time: 0,
        slot,
        particles: runtimeRef.current?.particles ?? [],
        paused
      };

      if (ctx && runtimeRef.current) drawPond(ctx, runtimeRef.current);
    };

    resize();
    const ro = new ResizeObserver(resize);
    ro.observe(canvas.parentElement || canvas);
    return () => ro.disconnect();
  }, [slot, paused]);

  useEffect(() => {
    if (runtimeRef.current) {
      runtimeRef.current.slot = slot;
      runtimeRef.current.paused = paused;
    }
  }, [slot, paused]);

  useEffect(() => {
    if (onFeedRequestRef) {
      onFeedRequestRef.current = () => {
        const runtime = runtimeRef.current;
        if (!runtime) return;
        const point = runtime.lastTouch ?? { x: runtime.width * 0.5, y: runtime.height * 0.5 };
        addFood(runtime, point.x, point.y);
      };
    }
    return () => {
      if (onFeedRequestRef) onFeedRequestRef.current = null;
    };
  }, [onFeedRequestRef]);

  useEffect(() => {
    let raf = 0;
    const frameInterval = 1000 / fpsCap;

    const tick = (now: number) => {
      const canvas = canvasRef.current;
      const runtime = runtimeRef.current;
      const ctx = canvas?.getContext("2d");

      if (!canvas || !runtime || !ctx) {
        raf = requestAnimationFrame(tick);
        return;
      }

      const hidden = document.visibilityState === "hidden";
      if (!hidden && !runtime.paused) {
        const elapsed = now - (lastFrameRef.current || now);
        accumulatorRef.current += elapsed;

        if (accumulatorRef.current >= frameInterval) {
          const dt = Math.min(0.08, accumulatorRef.current / 1000);
          runtime.time += dt;
          updatePond(runtime, dt);
          drawPond(ctx, runtime);
          accumulatorRef.current = 0;
        }
      } else {
        drawPond(ctx, runtime);
      }

      lastFrameRef.current = now;
      raf = requestAnimationFrame(tick);
    };

    raf = requestAnimationFrame(tick);
    return () => cancelAnimationFrame(raf);
  }, [fpsCap]);

  function getCanvasPoint(event: React.PointerEvent<HTMLCanvasElement>) {
    const rect = event.currentTarget.getBoundingClientRect();
    return {
      x: event.clientX - rect.left,
      y: event.clientY - rect.top
    };
  }

  function handlePointerDown(event: React.PointerEvent<HTMLCanvasElement>) {
    event.currentTarget.setPointerCapture(event.pointerId);
    const runtime = runtimeRef.current;
    if (!runtime) return;

    const point = getCanvasPoint(event);
    runtime.lastTouch = point;
    addRipple(runtime, point.x, point.y);
  }

  function handlePointerMove(event: React.PointerEvent<HTMLCanvasElement>) {
    if (event.buttons !== 1) return;
    const runtime = runtimeRef.current;
    if (!runtime) return;

    const now = performance.now();
    const throttleMs = slot.settings.rippleSensitivity === "high" ? 60 : 120;
    if (now - touchThrottleRef.current < throttleMs) return;
    touchThrottleRef.current = now;

    const point = getCanvasPoint(event);
    runtime.lastTouch = point;
    addRipple(runtime, point.x, point.y);
  }

  return (
    <canvas
      ref={canvasRef}
      className="pond-canvas"
      aria-label="Zen Pond touch surface"
      onPointerDown={handlePointerDown}
      onPointerMove={handlePointerMove}
    />
  );
}
