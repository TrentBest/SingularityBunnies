# Native Bunnies → Renderer → Visualize CPU proof

This executable integration proof starts from the actual .NET 10 `RabbitPopulation` snapshot, applies the existing Bunnies observer policy backed by Workshop Renderer Event Horizons, adapts the resulting `RenderFrame` through Visualize's own `RendererFrameAdapter`, and emits a deterministic CPU/SVG artifact with `SvgVisualizerBackend`.

The specimen intentionally includes:
- native stable rabbit IDs, position, energy, behavior, and normalized heading;
- per-rabbit observer-relative Renderer representation selection;
- body orientation derived from the authoritative `RabbitSnapshot.HeadingRadians` value;
- stable entity identity carried into each Renderer draw command;
- a Visualize-owned resource catalog and CPU/SVG backend;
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

The Visualize project uses its existing MicroBundleDomain package fallback when that sibling source checkout is absent. The Bunnies Renderer adapter prefers the sibling Renderer source when present and otherwise retains its existing approved package fallback.

## Evidence boundary

This proof demonstrates a real native snapshot → Renderer → Visualize CPU/SVG composition. The output is a top-down diagnostic field map, not a 3D habitat, GPU presentation, browser host, or population-scale benchmark. It does not implement underground ecology, forage, articulated poses, visitor locomotion, or FSM_UserIO input. The interactive Pages host remains tracked in [Bunnies #2](https://github.com/TrentBest/SingularityBunnies/issues/2) and [Visualize #62](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/62).
