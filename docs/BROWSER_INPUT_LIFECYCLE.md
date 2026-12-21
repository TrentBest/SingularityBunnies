# Browser First-Person Input Lifecycle

The field-station exhibit owns browser input acquisition, source lifetime, semantic adaptation, and application policy. Browser DOM/device APIs stay in SingularityBunnies; the rabbit simulation consumes only the resulting player/camera state. FSM_UserIO remains a platform-neutral set of semantic value contracts, not a browser event library.

## Acquisition and teardown

- WASD and arrow keys drive camera-relative movement while the exhibit canvas owns pointer lock; movement key presses outside pointer lock do not acquire a movement source.
- On coarse-pointer/touch devices, a virtual left joystick publishes the same bounded Move axes, a right drag surface publishes Look deltas, a hold-to-sprint control publishes Sprint state, and an Interact button invokes the same contextual interaction dispatcher. Touch devices do not request desktop pointer lock.
- Mouse movement drives look only while the exhibit canvas owns pointer lock.
- Keyboard key-up clears the corresponding held key.
- Losing pointer lock clears every held movement key and publishes a zero-axis movement interaction.
- Window blur, document visibility loss, page hide, and pointer-lock errors clear every held movement key and publish the same zero-axis state.
- The browser smoke test verifies pointer-lock loss and window blur clear a held W key even when a matching key-up is not delivered.

## Semantic host boundary

The browser adapter now separates source observation from application-owned meaning:

| Browser source | Observation / expression | Semantic intent | Payload schema |
|---|---|---|---|
| WASD / arrows / Shift | `keyboard.axes` / `navigation.move` | `bunnies.navigation.move` | `bunnies.navigation.axes.v1` |
| Touch joystick / sprint | `navigation.axes` / `navigation.move` | `bunnies.navigation.move` | `bunnies.navigation.axes.v1` |
| Pointer-lock mouse delta or touch drag | `pointer.delta` / `navigation.look` | `bunnies.navigation.look` | `bunnies.navigation.look-delta.v1` |

Each interaction carries the current FSM_UserIO-shaped value fields: `Intent`, `Context`, `Observation`, `Expression`, and `Payload`. The browser host assigns a correlation ID and timestamp, records the source label as descriptive metadata, and encodes the app-owned JSON payload as base64 bytes with an explicit media type and schema label. Movement and look are separate intents; a host-lifecycle release is a zero-axis movement observation, not a fabricated game action.

The application-owned host handler validates the intent name, payload schema, finite numeric ranges, and required axis types before changing the authoritative browser navigation state. The animation loop consumes only that accepted state. Movement and look are therefore no longer applied directly from raw DOM events.

**Interop limitation:** this is a JavaScript consumer-side projection of the current FSM_UserIO record shape. It does not instantiate the .NET `SemanticInteraction` record, call a .NET/WASM runtime, or define a general transport/serialization standard. The core repository explicitly leaves serialization and transport to consumers. ConstructorBots provides the sibling .NET/Blazor WebAssembly proof where browser JavaScript calls a real .NET host through JS interop; Bunnies is currently a standalone JavaScript exhibit. A future native/WASM host can replace this projection without changing the app-owned intent vocabulary.

## Diagnostics and scope

The host exposes `window.BunniesInputDiagnostics.snapshot()` for browser acceptance tests. It reports held key codes, pointer-lock state, invalidation epoch/reason, accepted player axes, the last semantic intent/source, and the resulting yaw/pitch. It is read-only acceptance evidence, not a public input API for other applications.

Touch controls now share the same semantic movement/look payload schemas as keyboard and mouse. Joystick release, touch cancellation, lost pointer capture, and the global focus/visibility/page teardown paths clear active touch movement. Gamepad disconnect and XR session end remain future source adapters. Physical browser/VR acceptance remains necessary beyond deterministic headless Chromium tests.

Keep camera movement/look separate from game actions. Pointer-lock loss and focus teardown must never synthesize an interaction or invoke a game-action dispatcher.

## Acceptance

The Pages deployment workflow runs `tests/browser-smoke.cjs` in headless Chromium. The same test opens a second emulated mobile/touch context and verifies coarse-pointer controls are visible, joystick movement reaches the accepted semantic movement state, release returns axes to zero, right-side drag publishes a separate touch look intent, and sprint is held/released cleanly. Because headless Chromium does not reliably grant real pointer lock, the test substitutes a deterministic host-observed pointer-lock state and dispatches the same browser `pointerlockchange` event the production adapter handles. It enters the field, acquires W, verifies the semantic movement intent and forward axis, injects a pointer delta and verifies an independent look intent, then simulates pointer-lock loss and verifies the movement axes are zero. It reacquires the test lock, dispatches window blur, and verifies the semantic movement state is cleared again. This proves the adapter's event handling and semantic host boundary, not a real browser permission grant; physical browser/VR pointer-lock acceptance remains outstanding. The deployed exhibit is not considered validated unless the full workflow, including browser smoke and published-site checks, succeeds.
