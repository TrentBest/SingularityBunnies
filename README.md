# SingularityBunnies

A native, measurable rabbit-population simulation for the Singularity Workshop.

## Purpose

SingularityBunnies explores how a living population can be represented, advanced, observed, and scaled—from a handful of animals to stress-test populations—without making the cost of each simulated rabbit unnecessarily expensive.

This repository is the simulation domain. It is not a Unity project and does not own the rendering engine, desktop host, or visitor narrative.

## Design boundaries

- **Simulation owns:** rabbit identity and state, population lifecycle, behavior rules, habitat interactions, deterministic time advancement, and simulation telemetry.
- **Renderer / Visualize own:** presentation, rendering primitives, visualization tooling, and their respective GPU boundaries.
- **StoryBuilder owns:** experience composition, visitor journey, world lore, and narrative framing. It must distinguish implemented simulation facts from proposed or fictional exhibit elements.
- **Workshop host owns:** application hosting and integration. The simulation core should remain independently testable and headless.

## Engineering principles

1. Prefer compact, data-oriented representations when they improve measured population throughput or memory use.
2. Keep deterministic simulation rules separable from wall-clock pacing and presentation.
3. Make random inputs reproducible through explicit seeds.
4. Measure before introducing spatial indexes, complex behavior graphs, or per-agent infrastructure.
5. Use FSM ecosystem packages only where their actual contracts add clear domain value; do not create a heavyweight FSM instance per rabbit by default.
6. Keep documentation honest: planned capabilities are not described as implemented capabilities.

## Scale is a test target, not a claim

The initial benchmark ladder is 100, 1,000, 10,000, and 100,000 rabbits. These are targets to validate with repeatable scenarios and recorded hardware/runtime context—not performance promises.

## Current status

The repository is being bootstrapped. The first implementation milestone is a small, deterministic, headless population core with tests and a separate benchmark harness. The Pages exhibit will follow verified behavior rather than simulate capabilities that do not exist yet.

See [the implementation and scale issue](https://github.com/TrentBest/SingularityBunnies/issues/1) for the initial work plan.
