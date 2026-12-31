import { dotnet } from "./_framework/dotnet.js";
import { createVisualizerBrowserRuntime } from "../../browser-runtime.mjs";
import { createBunniesVisualizeFrameStream } from "../../live-frame-stream.mjs";

const canvas = document.querySelector("#surface");
const status = document.querySelector("#status");
const runtime = createVisualizerBrowserRuntime({
  canvas,
  onStateChange: ({ state, detail }) => {
    if (state === "ready") report("Visualize WebGPU ready · waiting for native Bunnies frame");
    if (state === "unavailable") report("Visualize unavailable: " + (detail?.message ?? String(detail)));
  }
});
runtime.observeSize();

function report(message) {
  if (status) status.textContent = message;
}

// The browser only acquires physical events. FSM_UserIO semantic interpretation,
// camera authority, and observer revision remain in the .NET host.
let hostExports = null;
let lastObserverView = null;
let dragging = false;
let activePointerId = null;
let lastPointer = null;

function endDrag() {
  const pointerId = activePointerId;
  activePointerId = null;
  dragging = false;
  lastPointer = null;
  if (pointerId !== null) {
    hostExports?.EndPointer(String(pointerId));
    if (canvas.hasPointerCapture?.(pointerId))
      canvas.releasePointerCapture(pointerId);
  }
}

function clearInputSources() {
  hostExports?.ClearInputSources();
  endDrag();
}

window.addEventListener("keydown", event => {
  const key = event.key.toLowerCase();
  if (hostExports?.SetKey(key, true)) event.preventDefault();
});
window.addEventListener("keyup", event => {
  hostExports?.SetKey(event.key.toLowerCase(), false);
});
window.addEventListener("blur", clearInputSources);
window.addEventListener("focus", () => hostExports?.RestoreInputFocus());
document.addEventListener("visibilitychange", () => {
  if (document.visibilityState === "hidden") clearInputSources();
});
canvas.addEventListener("pointerdown", event => {
  if (event.button !== 0 || dragging || !hostExports?.BeginPointer(String(event.pointerId))) return;
  dragging = true;
  activePointerId = event.pointerId;
  lastPointer = { x: event.clientX, y: event.clientY };
  canvas.setPointerCapture?.(event.pointerId);
});
canvas.addEventListener("pointermove", event => {
  if (!dragging || event.pointerId !== activePointerId || !lastPointer) return;
  const dx = event.clientX - lastPointer.x;
  const dy = event.clientY - lastPointer.y;
  lastPointer = { x: event.clientX, y: event.clientY };
  hostExports?.ApplyPointerDelta(String(event.pointerId), dx, dy);
});
canvas.addEventListener("pointerup", endDrag);
canvas.addEventListener("pointercancel", endDrag);
canvas.addEventListener("lostpointercapture", endDrag);

let stream = null;
let disposed = false;

try {
  report(".NET WebAssembly booting · loading FSM_UserIO and FSM_API-backed rabbit population…");
  const { getAssemblyExports, getConfig, runMain } = await dotnet.create();
  const config = getConfig();
  const assemblies = await getAssemblyExports(config.mainAssemblyName);
  hostExports = assemblies.SingularityBunnies.BrowserWasm.RabbitBrowserExports;
  const initialized = JSON.parse(hostExports.Initialize(128, 72, 0xB01B1E, 14));
  report(".NET WebAssembly ready · " + initialized.founders + " authoritative rabbits · FSM_UserIO navigation ready · initializing Visualize WebGPU…");
  await runtime.initialize();

  stream = createBunniesVisualizeFrameStream({
    runtime,
    captureFrame: () => {
      if (disposed) throw new Error("The browser host is shutting down.");
      lastObserverView = JSON.parse(hostExports.CaptureObserver());
      return JSON.parse(hostExports.CaptureNextFrame(
        1,
        lastObserverView.x, lastObserverView.y, lastObserverView.z,
        lastObserverView.targetX, lastObserverView.targetY, lastObserverView.targetZ,
        lastObserverView.observerRevision
      ));
    },
    onFrame: frame => {
      const view = lastObserverView;
      report(
        "LIVE NATIVE FRAME · delivered " + frame.delivery.sequence +
        "\nsource: " + frame.sourceId + " @ tick " + frame.sourceRevision +
        "\nobserver: " + frame.observerId + " @ revision " + frame.observerRevision +
        "\ncamera: " + view.x.toFixed(1) + ", " + view.y.toFixed(1) + ", " + view.z.toFixed(1) +
        "\nrabbits: " + frame.delivery.result.drawCalls + " ordered draw calls" +
        "\nWASD / arrows move · Q/E vertical · Shift sprint · drag canvas to look" +
        "\ninput: FSM_UserIO semantic host · source: .NET 10 WebAssembly + FSM_API → Bunnies → Renderer → Visualize WebGPU"
      );
    },
    onError: error => report("Native frame stream stopped: " + (error?.stack ?? error?.message ?? String(error)))
  });
  stream.start();
  await runMain();
} catch (error) {
  report("Native WebAssembly host failed: " + (error?.stack ?? error?.message ?? String(error)));
}

window.addEventListener("pagehide", () => {
  disposed = true;
  clearInputSources();
  void stream?.stop();
  void runtime.dispose();
}, { once: true });
