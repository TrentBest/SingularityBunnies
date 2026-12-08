# SingularityBunnies

A native, measurable rabbit-population simulation for the Singularity Workshop.

## Purpose

SingularityBunnies explores how a living population can be represented, advanced, observed, and scaled—from a handful of animals to stress-test populations—without making the cost of each simulated rabbit unnecessarily expensive.

This repository owns simulation behavior. It does not own the rendering engine, desktop host, or visitor narrative.

## Current implementation

The first vertical slice is in place:

- A fixed-capacity, data-oriented population core using parallel arrays rather than one heap object per rabbit.
- Stable monotonically assigned rabbit IDs.
- Fixed-tick advancement with deterministic movement derived from the explicit seed, tick, and rabbit ID.
- Basic lifecycle rules: energy drain, maximum age, optional interval-based reproduction, and capacity limits.
- Snapshot capture for observation outside the update hot path.
- NUnit tests for capacity, deterministic replay, reproduction, age-based removal, and argument validation.
- A dependency-free console benchmark with 100, 1,000, 10,000, and 100,000 rabbit checkpoints.

This is deliberately a first simulation slice, not yet a complete ecology model. Habitat resources, richer behavior, spatial interactions, predator/prey relationships, persistence, and visual presentation remain future work.

## Design boundaries

- **Simulation owns:** rabbit identity and state, population lifecycle, behavior rules, habitat interactions, deterministic time advancement, and simulation telemetry.
- **Renderer / Visualize own:** presentation, rendering primitives, visualization tooling, and their respective GPU boundaries.
- **StoryBuilder owns:** experience composition, visitor journey, world lore, and narrative framing. It must distinguish implemented simulation facts from proposed or fictional exhibit elements.
- **Workshop host owns:** application hosting and integration. The simulation core remains independently testable and headless.

## Engineering principles

1. Prefer compact, data-oriented representations when they improve measured population throughput or memory use.
2. Keep deterministic simulation rules separable from wall-clock pacing and presentation.
3. Make random inputs reproducible through explicit seeds.
4. Measure before introducing spatial indexes, complex behavior graphs, or per-agent infrastructure.
5. Use FSM ecosystem packages only where their actual contracts add clear domain value; do not create a heavyweight FSM instance per rabbit by default.
6. Keep documentation honest: planned capabilities are not described as implemented capabilities.

## Build, test, and benchmark

Requires the .NET 8 SDK.

```bash
dotnet test tests/SingularityBunnies.Core.Tests/SingularityBunnies.Core.Tests.csproj
dotnet run -c Release --project benchmarks/SingularityBunnies.Benchmarks/SingularityBunnies.Benchmarks.csproj
```

Pass explicit population sizes to the benchmark to run a custom set:

```bash
dotnet run -c Release --project benchmarks/SingularityBunnies.Benchmarks/SingularityBunnies.Benchmarks.csproj -- 1000 5000 25000
```

Benchmark output includes runtime, OS, processor count, elapsed time, and simulated ticks per second. Results are meaningful only when recorded with the machine, runtime, build configuration, and workload context.

## Scale is a test target, not a claim

The initial benchmark ladder is 100, 1,000, 10,000, and 100,000 rabbits. These are targets to validate with repeatable scenarios and recorded hardware/runtime context—not performance promises.

## Roadmap

1. Validate the first core slice with CI and local execution.
2. Add explicit scenario configuration and richer rabbit behavior without compromising reproducibility.
3. Introduce habitat resources and interaction rules, with tests that define their semantics.
4. Measure memory, allocation rate, and throughput before choosing spatial partitioning or more elaborate agent structures.
5. Coordinate a StoryBuilder exhibit whose interactions expose real simulation state and whose narrative is clearly separated from implemented facts.

See [the implementation and scale issue](https://github.com/TrentBest/SingularityBunnies/issues/1) for the work plan.
