# Native Bunnies WebAssembly browser host

This host runs the authoritative `RabbitPopulation` inside .NET 10 WebAssembly. It does not reproduce the simulation in JavaScript.

## Frame authority

1. `RabbitPopulation` owns deterministic simulation state and FSM_API-backed integer behavior handles.
2. `RabbitBrowserExports.CaptureNextFrame` advances the population, captures an immutable snapshot, and supplies it to `RabbitRendererFrameProducer` with the browser observer view.
3. The existing Renderer → Visualize adapter and `VisualizerFrameSubmissionExporter` produce the exact browser submission envelope.
4. `live-frame-stream.mjs` applies monotonic source/observer validation and GPU backpressure.
5. The existing Visualize browser runtime owns WebGPU device, canvas, ordered submission, and recovery.

JavaScript owns browser scheduling, DOM status, camera/player input, and WebGPU delivery only. It does not own rabbit positions, behavior, simulation ticks, or renderer representation selection. Camera pose is passed to the native Renderer request; observer revision advances independently of the Bunnies source revision.

## Browser controls

- **W / A / S / D** or **arrow keys**: move relative to the camera heading.
- **Q / E**: move vertically.
- **Shift**: sprint while held.
- **Pointer drag**: look around; pointer capture is released on up, cancel, or lost capture.
- Window blur and document visibility loss clear held movement and terminate active pointer-look capture.
- Pointer-up, pointer-cancel, and lost pointer capture all terminate the active look gesture; unrelated pointer IDs cannot steer the camera.

The browser smoke workflow verifies keyboard movement, pointer-look, and that camera movement stops after focus loss by inspecting successive delivered native frames.

## Build and publish

The .NET 10 WebAssembly workload is required:

```sh
dotnet workload install wasm-tools
dotnet publish integrations/SingularityBunnies.BrowserWasm/SingularityBunnies.BrowserWasm.csproj \
  --configuration Release \
  --output site/native-visualize/wasm
```

The Pages workflow checks out the sibling Renderer and Visualize sources plus FSM_API, ProtocolAi, and MicroBundleDomain, publishes the WebAssembly runtime into `site/native-visualize/wasm`, and runs Chromium/WebGPU smoke tests before deployment.

Publish output is served from `site/native-visualize/wasm/wwwroot/`; the host module is copied there alongside `_framework`. Open `site/native-visualize/live-habitat.html` locally through an HTTP server or visit the published Pages exhibit.

## Current boundary

This is a live browser-hosted native simulation → Renderer → Visualize path with interactive desktop camera controls. The rabbit geometry is still a shared silhouette instance. This is not yet the production first-person field-station host, articulated rabbit animation, terrain/lighting parity, Physics integration, mobile/XR interaction, or complete semantic FSM_UserIO interaction. The existing root exhibit still contains the legacy renderer and remains a migration blocker; this standalone proof does not silently replace it. The next host milestone is to bring the field-station visitor journey and semantic interactions onto the native host, then switch the root Pages entrypoint only after parity and dependency-guard gates pass.
