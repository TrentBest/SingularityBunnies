# Browser First-Person Input Lifecycle

The field-station exhibit owns its browser input adapter. The adapter is responsible for acquiring and releasing browser input; the rabbit simulation does not poll devices and the FSM_UserIO semantic core is not a browser event library.

## Current browser behavior

- WASD and arrow keys drive camera-relative movement.
- Mouse movement drives look only while the exhibit canvas owns pointer lock.
- Keyboard key-up clears the corresponding held key.
- Losing pointer lock clears every held movement key.
- Window blur, document visibility loss, page hide, and pointer-lock errors clear every held movement key.
- The browser smoke test verifies pointer-lock loss and window blur clear a held W key even when a matching key-up is not delivered.

The host exposes a small read-only `window.BunniesInputDiagnostics.snapshot()` view for browser acceptance tests. It reports held key codes, pointer-lock state, a monotonically increasing invalidation epoch, and the last teardown reason. It is diagnostic evidence, not an input API for other applications.

## Boundary and remaining work

This closes a concrete browser-host teardown gap; it does not yet establish the complete cross-platform input contract. In particular:

- Touch cancellation, gamepad disconnect, XR session end, and device-specific source teardown are not implemented by this browser adapter.
- The browser exhibit currently applies host input directly to its camera. It is not yet routing movement/look through FSM_UserIO `SemanticIntent` / `SemanticInteraction` contracts.
- The native FSM_UserIO first-person sample demonstrates the semantic envelope separately. The next integration step is a browser/host bridge that maps browser observations into those contracts without moving DOM/device polling into FSM_UserIO core.
- Physical browser/VR acceptance remains necessary beyond deterministic headless Chromium tests.

Keep camera movement/look separate from game actions. Pointer-lock loss and focus teardown must never synthesize an interaction or invoke a game-action dispatcher.

## Acceptance

The Pages deployment workflow runs `tests/browser-smoke.cjs` in headless Chromium. It enters the field, acquires W, verifies that W is held, releases pointer lock, and verifies that no movement source remains active. It then reacquires W, dispatches window blur, and verifies that the source is cleared again. The deployed exhibit is not considered validated unless the full workflow, including the browser smoke test and published-site checks, succeeds.
