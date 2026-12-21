# Workshop visitor passport integration

**Status:** Bunnies is the first browser-local passport issuer. This is not authentication or a server-side visitor record.

The canonical v1 schema and shared implementation live in [Experiences — Visitor Passport and Structural Drift](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/blob/development/docs/VISITOR_PASSPORT_AND_STRUCTURAL_DRIFT.md). The local `site/workshop-passport.js` is a self-contained Pages copy of that small browser helper so the field station remains testable and available without a live cross-repository script dependency. Keep its schema and behavior aligned with the canonical source.

## Bunnies contribution

When the field station loads, it records the semantic Experience ID `singularity-bunnies`. The record is stored under `singularity.workshop.visitor-passport.v1` in this browser's local storage. On the shared GitHub Pages origin `https://trentbest.github.io/`, other Workshop Pages can read the same record across repository paths.

The passport stores only:
- stable Experience ID;
- first and most recent visit timestamps;
- a bounded visit count;
- a visitor-controlled enabled flag.

It stores no name, email, account ID, location, device fingerprint, or personal profile. It makes no network request. The field station exposes a **Workshop Journey · Local** panel with an explanation and **Pause & Clear / Resume** controls. Pausing clears all visit stamps and prevents further recording until resumed.

## Return-visit discovery

Bunnies records the current visit before evaluating the optional return-visit invitation. The invitation is hidden on the first recorded visit and appears when the browser-local count reaches two or more. It is a presentation-only discovery: the passport is visitor-controlled and cannot authorize rabbit conversion, prove collectible ownership, confirm physical pickup, or settle Economy. The static Pages exhibit explains that a connected Workshop host is required.

The native `RabbitConversionService` owns the host-authorized domain transition. Economy owns market listing and ledger settlement. ServerApp's host adapter joins those contracts only after the trusted host resolves the visitor to a seller account and confirms custody. Pausing/clearing the passport removes the return-visit invitation until the visitor resumes and records visits again.

## Destination behavior

A destination may ask `window.WorkshopPassport.hasVisited("singularity-bunnies")` and choose an authored, presentation-only trace. Bunnies does not prescribe the destination's art or narrative. The destination must preserve its baseline for first-time visitors and must not make its simulated inhabitants react to an incidental cameo.

## Boundaries

- The local passport is not a trusted identity, proof of account ownership, entitlement, or security signal.
- It does not synchronize across browsers, devices, private contexts, custom domains, or storage partitions.
- No remote analytics or server-side visitor history is introduced.
- Bunnies owns its rabbit simulation; it does not own the cross-Experience identity schema, destination narrative, or host storage policy.
- NuGet remains unchanged.
