# FSM_Dungeon consumer integration contract

**Status (2026-12-19):** API reconnaissance against FSM_Dungeon `development` commit `f56e7dbd34a43ebcf7745326eb0fe7f36e03cbf5`. This document records the concrete consumer seam and current API gaps. It does not claim that a rabbit warren adapter or underground simulation is implemented.

## Verified provider primitives

The current FSM_Dungeon development source exposes:

- `SpatialPoint3` and `SpatialExtent3` for finite 3D coordinates and positive axis-aligned extents.
- `SpatialRegion` for a continuous spatial volume with stable string identity, origin, extent, floor elevation, and formation reason.
- `SpatialFeature` for an open-ended semantic feature kind, optional region anchor, operational state, provenance, and optional `SpatialPlacement3` envelope.
- `SpatialConnection` for adjacency between two regions, with a traversal mode and optional required feature.
- `SpatialTopology` for immutable validation of region, feature, connection, relationship, discovery, and evidence identities. `CanTraverse` preserves adjacency while reporting whether a required feature is operational.
- `WithFeatureOperationalState` for producing a new topology snapshot after a feature-state change.

These primitives are a credible foundation for a first warren consumer proof. They are not yet a complete tunnel-network domain: a `SpatialPlacement3` is an axis-aligned volume envelope, not a tunnel centerline, curved passage, clearance profile, slope, mesh, collision volume, or navigable surface. The current topology also does not own dynamic occupant positions, route progress, excavation work, or soil mechanics.

## Consumer ownership and proposed mapping

The Bunnies adapter should remain in this repository and depend on FSM_Dungeon; FSM_Dungeon must not depend on Bunnies.

| Bunnies concept | FSM_Dungeon primitive | Consumer-owned information |
| --- | --- | --- |
| Chamber / entrance volume | `SpatialRegion` | Rabbit-specific chamber role, entrance policy, capacity, preferred use |
| Tunnel segment | `SpatialFeature` with kind `tunnel` and a placement envelope | Tunnel-specific dimensions, centerline/curve, slope, clearance, traversal cost until provider support exists |
| Chamber-to-chamber adjacency | `SpatialConnection` requiring the tunnel feature | Rabbit traversal intent and current route |
| Entrance, blocked gate, collapse marker | `SpatialFeature` | Biological response, maintenance/digging decisions |
| Rabbit currently underground | Bunnies occupancy projection keyed by stable rabbit ID and Dungeon identity | Exact position along a tunnel, movement progress, remembered routes, social access |
| X-ray view | Immutable composition of Dungeon topology plus Bunnies occupancy snapshot | Observer authorization and rabbit/skeleton pose |

Stable identifiers must be semantic and persistent, not array positions. A rabbit's current location must be distinct from its remembered/known route. A tunnel becoming blocked must disable traversal without erasing the underlying adjacency or historical identity.

## First vertical slice

1. Pin and consume the FSM_Dungeon `development` source from a Bunnies-owned adapter project; do not take a dependency on a pre-release package without verifying its published API.
2. Build one small warren with two chamber regions, one entrance feature, one tunnel feature, and one connection requiring that tunnel.
3. Project a Bunnies-owned occupancy record for one stable rabbit ID into an immutable `WarrenSnapshot`.
4. Prove enter / traverse / emerge using stable chamber and tunnel IDs. Until continuous tunnel geometry exists, movement is a bounded logical traversal through the connection, not a claim of physical pathfinding.
5. Toggle an X-ray observation projection and prove that it reads the same topology and occupancy without mutating either.
6. Add deterministic tests for invalid references, blocked traversal, occupancy identity, topology snapshot continuity, and read-only observation.

## Provider follow-up required before claiming a complete burrow model

FSM_Dungeon #13 should consider whether the reusable domain needs first-class tunnel geometry (centerline or spline, cross-section/clearance, slope, length), substrate and excavation state, and an immutable occupant/traversal projection contract. Keep these concepts general-purpose and independently useful beyond rabbits. Do not force rabbit-specific biology, social policy, or FSM_API behavior into FSM_Dungeon.

## Gestures and behavior boundary

Gestures already supplies reusable `rabbit.listen`, `rabbit.hop`, and `rabbit.dig` procedures, plus additional rest/sniff/graze/groom/startle/flee procedures in its public catalog. The Bunnies Gestures adapter currently evaluates a procedure from a snapshot and stable rabbit identity; it is not yet driven by a live per-rabbit/per-part FSM_API hierarchy. A digging gesture is a motion request, not excavation. The next behavior slice must add independently contextualized left/right ear handles and explicit rabbit-level intent before the procedure output can be treated as live articulation.

The existing Wandering/Resting FSM_API handle remains the current live behavior authority. Do not add a second enum-driven behavior engine or imply that the full hierarchy is present.

## Evidence boundary

This integration contract is based on the provider's current development source API. It is not a passing consumer build, not an implemented adapter, not a tunnel simulation, and not an X-ray renderer. The next implementation commit must include the pinned dependency, adapter code, deterministic tests, and a successful .NET 10 CI run before README or StoryBuilder may describe the warren as implemented.
