# Native Bunnies WebAssembly browser host

This host runs the authoritative `RabbitPopulation` inside .NET 10 WebAssembly. It does not reproduce the simulation in JavaScript.

## Frame authority

1. `RabbitPopulation` owns deterministic simulation state and FSM_API-backed integer behavior handles.
2. `RabbitBrowserExports.CaptureNextFrame` advances the population, captures an immutable snapshot, and supplies it to `RabbitRendererFrameProducer` with the browser observer view.
3. The existing Renderer → Visualize adapter and `VisualizerFrameSubmissionExporter` produce the exact browser submission envelope.
4. `live-frame-stream.mjs` applies monotonic source/observer validation and GPU backpressure.
5. The existing Visualize browser runtime owns WebGPU device, canvas, ordered submission, and recovery.

JavaScript owns browser event acquisition, scheduling, DOM status, and WebGPU delivery. It forwards keyboard and pointer observations to `BrowserNavigationController` in .NET; the controller creates `SemanticObservation`, `SemanticExpression`, `SemanticIntent`, `InteractionContext`, and `SemanticPayload` values from FSM_UserIO and owns the camera/player pose. It does not own rabbit positions, behavior, simulation ticks, or renderer representation selection. The host supplies the observer snapshot to the native Renderer request; observer revision advances independently of the Bunnies source revision.

## Browser controls

- **W / A / S / D** or **arrow keys**: move relative to the camera heading.
- **Q / E**: move vertically.
- **Shift**: sprint while held.
- **Pointer drag**: look around; pointer capture is released on up, cancel, or lost capture.
- Window blur and document visibility loss invalidate the host input leases, clear held movement, and terminate active pointer-look capture; a later focus event re-enables acquisition.
- Pointer-up, pointer-cancel, and lost pointer capture all terminate the active look gesture; unrelated pointer IDs cannot steer the camera.

The browser smoke workflow verifies keyboard movement, pointer-look, semantic-host activation, focus-loss cancellation, and focus restoration by inspecting successive delivered native frames.

## Build and publish

The .NET 10 WebAssembly workload is required:

```sh
dotnet workload install wasm-tools
dotnet publish integrations/SingularityBunnies.BrowserWasm/SingularityBunnies.BrowserWasm.csproj \
  --configuration Release \
  --output site/native-visualize/wasm
```

The Pages workflow checks out the sibling Renderer and Visualize sources plus FSM_API, FSM_UserIO, ProtocolAi, and MicroBundleDomain, publishes the WebAssembly runtime into `site/native-visualize/wasm`, and runs Chromium/WebGPU smoke tests before deployment.

Publish output is served from `site/native-visualize/wasm/wwwroot/`; the host module is copied there alongside `_framework`. Open `site/native-visualize/live-habitat.html` locally through an HTTP server or visit the published Pages exhibit.

## Current boundary

This is a live browser-hosted native simulation → Renderer → Visualize path with host-owned desktop camera controls and an initial FSM_UserIO semantic movement/look boundary. Keyboard and pointer events are represented as semantic observations and expressions with separate move/look intents and host-managed source leases. Inspection is not yet wired, and mobile/touch semantic controls, Physics collision/contact, articulated rabbit animation, terrain/lighting parity, and the production field-station visitor journey remain outstanding. The rabbit geometry is still a shared silhouette instance. The existing root exhibit still contains the legacy renderer and remains a migration blocker; this standalone proof does not silently replace it. The next host milestone is to add touch/movement source convergence and host-authorized inspection, then integrate Physics collision/contact before switching the root Pages entrypoint only after parity and dependency-guard gates pass.
