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

let stream = null;
let exports = null;
let disposed = false;

try {
  report(".NET WebAssembly booting · loading FSM_API-backed rabbit population…");
  const { getAssemblyExports, getConfig, runMain } = await dotnet.create();
  const config = getConfig();
  const assemblies = await getAssemblyExports(config.mainAssemblyName);
  exports = assemblies.SingularityBunnies.BrowserWasm.RabbitBrowserExports;
  const initialized = JSON.parse(exports.Initialize(128, 72, 0xB01B1E, 14));
  report(".NET WebAssembly ready · " + initialized.founders + " authoritative rabbits · initializing Visualize WebGPU…");
  await runtime.initialize();

  let observerRevision = 1;
  stream = createBunniesVisualizeFrameStream({
    runtime,
    captureFrame: () => {
      if (disposed) throw new Error("The browser host is shutting down.");
      const json = exports.CaptureNextFrame(
        1,
        0, 0, 50,
        0, 0, 0,
        observerRevision
      );
      return JSON.parse(json);
    },
    onFrame: frame => {
      report(
        "LIVE NATIVE FRAME · delivered " + frame.delivery.sequence +
        "\nsource: " + frame.sourceId + " @ tick " + frame.sourceRevision +
        "\nobserver: " + frame.observerId + " @ revision " + frame.observerRevision +
        "\nrabbits: " + frame.delivery.result.drawCalls + " ordered draw calls" +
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
  void stream?.stop();
  void runtime.dispose();
}, { once: true });
