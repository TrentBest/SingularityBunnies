# Native Bunnies WebAssembly browser host

This host runs the authoritative `RabbitPopulation` inside .NET 10 WebAssembly. It does not reproduce the simulation in JavaScript.

## Frame authority

1. `RabbitPopulation` owns deterministic simulation state and FSM_API-backed integer behavior handles.
2. `RabbitBrowserExports.CaptureNextFrame` advances the population, captures an immutable snapshot, and supplies it to `RabbitRendererFrameProducer` with the browser observer view.
3. The existing Renderer → Visualize adapter and `VisualizerFrameSubmissionExporter` produce the exact browser submission envelope.
4. `live-frame-stream.mjs` applies monotonic source/observer validation and GPU backpressure.
5. The existing Visualize browser runtime owns WebGPU device, canvas, ordered submission, and recovery.

JavaScript owns browser scheduling, DOM status, and WebGPU delivery only. It does not own rabbit positions, behavior, simulation ticks, or renderer representation selection.

## Build and publish

The .NET 10 WebAssembly workload is required:

```sh
dotnet workload install wasm-tools
dotnet publish integrations/SingularityBunnies.BrowserWasm/SingularityBunnies.BrowserWasm.csproj \
  --configuration Release \
  --output site/native-visualize/wasm
```

The Pages workflow checks out the sibling Renderer and Visualize sources plus FSM_API, ProtocolAi, and MicroBundleDomain, publishes the WebAssembly runtime into `site/native-visualize/wasm`, and runs a Chromium/WebGPU smoke test before deployment.

Publish output is served from `site/native-visualize/wasm/wwwroot/`; the host module is copied there alongside `_framework`. Open `site/native-visualize/live-habitat.html` locally through an HTTP server or visit the published Pages exhibit.

## Current boundary

This is the first live browser-hosted native simulation → Renderer → Visualize path. The browser observer is currently a fixed proof camera, and the rabbit geometry is a shared silhouette instance. This is not yet the production first-person field-station host, articulated rabbit animation, terrain/lighting parity, Physics integration, or mobile/XR interaction. Those remain subsequent host and rendering milestones; the existing exhibit is not silently replaced by this proof.
