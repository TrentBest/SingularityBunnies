# Native Bunnies → Renderer → Visualize proof

This executable integration proof starts from the actual .NET 10 `RabbitPopulation` snapshot, applies the Bunnies observer policy backed by Workshop Renderer Event Horizons, adapts the resulting `RenderFrame` through Visualize's `RendererFrameAdapter`, and emits two complementary artifacts:

1. A deterministic CPU/SVG diagnostic field map rendered by Visualize's `SvgVisualizerBackend`.
2. A `visualize.browser-submission.v1` frame envelope generated from the same Renderer-selected frame for Visualize's browser WebGPU runner.

The browser submission uses a shared instance resource for the authoritative per-rabbit transforms. It retains one draw-command identity per selected rabbit; each command selects its own instance record through `firstInstance`. This is a correctness-first consumer integration, not yet an optimized draw-call batching strategy.

The specimen intentionally includes:
- native stable rabbit IDs, position, energy, behavior, and normalized heading;
- per-rabbit observer-relative Renderer representation selection;
- body orientation derived from the authoritative `RabbitSnapshot.HeadingRadians` value;
- stable entity identity carried into each Renderer draw command and browser submission;
- a Visualize-owned resource catalog and CPU/SVG backend;
- a shared Visualize instance buffer containing each rabbit's authoritative transform;
- source tick/seed provenance in the Renderer frame and sidecar manifest.

## Run in a composed Workshop workspace

The proof uses current `development` sources for Renderer and Visualize. Arrange sibling checkouts:

- `SingularityBunnies`
- `TheSingularityWorkshop.Renderer`
- `TheSingularityWorkshop.Visualize`
- `FSM_API`

Then run from the workspace root:

```bash
dotnet run --project SingularityBunnies/integrations/SingularityBunnies.VisualizeProof/SingularityBunnies.VisualizeProof.csproj --configuration Release -- SingularityBunnies/artifacts/bunnies-population.svg
```

The executable writes the SVG, its JSON manifest, and a sibling `.browser-submission.json` file. The Pages deployment workflow copies the browser submission and Visualize-owned browser runner into the deployed `site/native-visualize/` field station, then uses Playwright/Chromium with WebGPU enabled to load the generated native submission, execute the frame, and retain a screenshot plus machine-readable browser evidence as a workflow artifact.

The Bunnies-owned `site/native-visualize/live-frame-stream.mjs` is the producer-side browser bridge contract. It pulls one immutable native Renderer submission at a time, validates stable source/observer identity and monotonic independent revisions, and applies backpressure by waiting for `runtime.submit()` before requesting the next frame. It never advances the population or invents a frame; the future .NET/WASM host must supply `captureFrame` from the authoritative native population and Renderer adapter. The stream controller is covered by Node tests for source/observer advancement, stale and duplicate rejection, token mutation, cancellation, and bounded in-flight delivery. This is a reusable continuous-delivery seam, not yet a connected native browser producer.

The Visualize project uses its existing MicroBundleDomain package fallback when that sibling source checkout is absent. The Bunnies Renderer adapter prefers the sibling Renderer source when present and otherwise retains its existing approved package fallback.

## Evidence boundary

The CPU/SVG output is a top-down diagnostic field map, not a 3D habitat. The browser WebGPU smoke test proves that this generated native frame is accepted and submitted by the Visualize browser runner and that a canvas screenshot is captured; it does not prove optimized batching, a sustained 4,096-rabbit frame rate, or a completed interactive first-person habitat.

The specimen currently advances the native population to tick 240 with a bounded proof population. It does not implement underground ecology, forage, articulated poses, visitor locomotion, or FSM_UserIO input. The interactive Pages host and native exhibit replacement remain tracked in [Bunnies #2](https://github.com/TrentBest/SingularityBunnies/issues/2), [Bunnies #8](https://github.com/TrentBest/SingularityBunnies/issues/8), and [Visualize #62](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/62).
