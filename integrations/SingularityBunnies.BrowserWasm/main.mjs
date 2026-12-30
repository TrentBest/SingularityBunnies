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

// Browser host owns camera lifecycle; .NET remains authoritative for population state.
const camera = { x: 0, y: 0, z: 50, yaw: 0, pitch: 0 };
const keys = new Set();
let observerRevision = 1;
let dragging = false;
let activePointerId = null;
let lastPointer = null;
let lastCameraSignature = "";

function cameraView() {
  const cp = Math.cos(camera.pitch);
  const forward = { x: Math.sin(camera.yaw) * cp, y: Math.sin(camera.pitch), z: -Math.cos(camera.yaw) * cp };
  return { x: camera.x, y: camera.y, z: camera.z,
    targetX: camera.x + forward.x * 50,
    targetY: camera.y + forward.y * 50,
    targetZ: camera.z + forward.z * 50 };
}

function updateCamera() {
  const speed = keys.has("shift") ? 0.55 : 0.22;
  const fx = Math.sin(camera.yaw), fz = -Math.cos(camera.yaw);
  const rx = Math.cos(camera.yaw), rz = Math.sin(camera.yaw);
  if (keys.has("w") || keys.has("arrowup")) { camera.x += fx * speed; camera.z += fz * speed; }
  if (keys.has("s") || keys.has("arrowdown")) { camera.x -= fx * speed; camera.z -= fz * speed; }
  if (keys.has("d") || keys.has("arrowright")) { camera.x += rx * speed; camera.z += rz * speed; }
  if (keys.has("a") || keys.has("arrowleft")) { camera.x -= rx * speed; camera.z -= rz * speed; }
  if (keys.has("e")) camera.y += speed;
  if (keys.has("q")) camera.y -= speed;
  camera.x = Math.max(-60, Math.min(60, camera.x));
  camera.y = Math.max(-24, Math.min(24, camera.y));
  camera.z = Math.max(-60, Math.min(80, camera.z));
  const view = cameraView();
  const signature = [view.x, view.y, view.z, view.targetX, view.targetY, view.targetZ].map(v => v.toFixed(4)).join(",");
  if (signature !== lastCameraSignature) {
    if (lastCameraSignature) observerRevision += 1;
    lastCameraSignature = signature;
  }
  return view;
}

window.addEventListener("keydown", event => {
  const key = event.key.toLowerCase();
  if (["w","a","s","d","q","e","shift","arrowup","arrowdown","arrowleft","arrowright"].includes(key)) {
    keys.add(key);
    event.preventDefault();
  }
});
window.addEventListener("keyup", event => keys.delete(event.key.toLowerCase()));
canvas.addEventListener("pointerdown", event => {
  if (event.button !== 0 || dragging) return;
  dragging = true;
  activePointerId = event.pointerId;
  lastPointer = { x: event.clientX, y: event.clientY };
  canvas.setPointerCapture?.(event.pointerId);
});
canvas.addEventListener("pointermove", event => {
  if (!dragging || event.pointerId !== activePointerId || !lastPointer) return;
  const dx = event.clientX - lastPointer.x, dy = event.clientY - lastPointer.y;
  lastPointer = { x: event.clientX, y: event.clientY };
  camera.yaw -= dx * 0.004;
  camera.pitch = Math.max(-1.15, Math.min(1.15, camera.pitch - dy * 0.004));
});
function endDrag() {
  const pointerId = activePointerId;
  activePointerId = null;
  dragging = false;
  lastPointer = null;
  if (pointerId !== null && canvas.hasPointerCapture?.(pointerId))
    canvas.releasePointerCapture(pointerId);
}
function clearInputSources() {
  keys.clear();
  endDrag();
}
window.addEventListener("blur", clearInputSources);
document.addEventListener("visibilitychange", () => {
  if (document.visibilityState === "hidden") clearInputSources();
});
canvas.addEventListener("pointerup", endDrag);
canvas.addEventListener("pointercancel", endDrag);
canvas.addEventListener("lostpointercapture", endDrag);

let stream = null;
let disposed = false;

try {
  report(".NET WebAssembly booting · loading FSM_API-backed rabbit population…");
  const { getAssemblyExports, getConfig, runMain } = await dotnet.create();
  const config = getConfig();
  const assemblies = await getAssemblyExports(config.mainAssemblyName);
  const exports = assemblies.SingularityBunnies.BrowserWasm.RabbitBrowserExports;
  const initialized = JSON.parse(exports.Initialize(128, 72, 0xB01B1E, 14));
  report(".NET WebAssembly ready · " + initialized.founders + " authoritative rabbits · initializing Visualize WebGPU…");
  await runtime.initialize();

  stream = createBunniesVisualizeFrameStream({
    runtime,
    captureFrame: () => {
      if (disposed) throw new Error("The browser host is shutting down.");
      const view = updateCamera();
      return JSON.parse(exports.CaptureNextFrame(
        1, view.x, view.y, view.z, view.targetX, view.targetY, view.targetZ, observerRevision
      ));
    },
    onFrame: frame => {
      const view = cameraView();
      report(
        "LIVE NATIVE FRAME · delivered " + frame.delivery.sequence +
        "\nsource: " + frame.sourceId + " @ tick " + frame.sourceRevision +
        "\nobserver: " + frame.observerId + " @ revision " + frame.observerRevision +
        "\ncamera: " + view.x.toFixed(1) + ", " + view.y.toFixed(1) + ", " + view.z.toFixed(1) +
        "\nrabbits: " + frame.delivery.result.drawCalls + " ordered draw calls" +
        "\nWASD / arrows move · Q/E vertical · Shift sprint · drag canvas to look" +
        "\nsource: .NET 10 WebAssembly + FSM_API → Bunnies → Renderer → Visualize WebGPU"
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
