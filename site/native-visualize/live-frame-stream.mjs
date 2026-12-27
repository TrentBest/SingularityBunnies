const SCHEMA = "visualize.browser-submission.v1";

function revision(value, path) {
  if (!Number.isSafeInteger(value) || value < 0)
    throw new TypeError(`Invalid Bunnies frame at ${path}: expected a non-negative safe integer revision.`);
  return value;
}

function identity(value, path) {
  if (typeof value !== "string" || !value.trim())
    throw new TypeError(`Invalid Bunnies frame at ${path}: expected a non-empty identity.`);
  return value;
}

/**
 * Pulls one immutable native frame at a time and delivers it to Visualize.
 *
 * captureFrame is the authority boundary: it must return the next frame produced
 * from the native Bunnies population + Renderer observer request. This module
 * never advances simulation, invents revisions, or fabricates browser frames.
 * Delivery is back-pressured by runtime.submit(), so a slow GPU cannot accumulate
 * an unbounded queue of obsolete frames.
 */
export function createBunniesVisualizeFrameStream({
  runtime,
  captureFrame,
  requestFrame = callback => requestAnimationFrame(callback),
  cancelFrame = handle => cancelAnimationFrame(handle),
  onFrame = () => {},
  onError = () => {}
}) {
  if (!runtime || typeof runtime.submit !== "function")
    throw new TypeError("A Visualize runtime with submit() is required.");
  if (typeof captureFrame !== "function")
    throw new TypeError("A native Renderer frame capture function is required.");
  if (typeof requestFrame !== "function" || typeof cancelFrame !== "function")
    throw new TypeError("Frame scheduling and cancellation functions are required.");
  if (typeof onFrame !== "function" || typeof onError !== "function")
    throw new TypeError("Frame and error observers must be functions.");

  let running = false;
  let scheduled = null;
  let inFlight = null;
  let lastAccepted = null;
  let generation = 0;

  function validateNext(envelope) {
    if (!envelope || typeof envelope !== "object" || envelope.schema !== SCHEMA)
      throw new TypeError(`Native frame capture must return ${SCHEMA}.`);
    const source = envelope.source;
    const observer = envelope.observer;
    if (!source || typeof source !== "object")
      throw new TypeError("Native frame is missing source provenance.");
    if (!observer || typeof observer !== "object")
      throw new TypeError("Native frame is missing observer provenance.");
    const sourceId = identity(source.sourceId, "source.sourceId");
    const sourceRevision = revision(source.sourceRevision, "source.sourceRevision");
    const sourceRevisionId = source.sourceRevisionId ?? null;
    if (sourceRevisionId !== null) identity(sourceRevisionId, "source.sourceRevisionId");
    const observerId = identity(observer.observerId, "observer.observerId");
    const observerRevision = revision(observer.observerRevision, "observer.observerRevision");

    if (lastAccepted) {
      if (sourceId !== lastAccepted.sourceId)
        throw new Error("Native frame source identity changed during a live stream.");
      if (observerId !== lastAccepted.observerId)
        throw new Error("Observer identity changed during a live stream.");
      if (sourceRevision < lastAccepted.sourceRevision)
        throw new Error("Stale native source revision rejected.");
      if (observerRevision < lastAccepted.observerRevision)
        throw new Error("Stale observer revision rejected.");
      if (sourceRevision === lastAccepted.sourceRevision &&
          sourceRevisionId !== lastAccepted.sourceRevisionId)
        throw new Error("Native source revision token changed without a revision advance.");
      if (sourceRevision === lastAccepted.sourceRevision &&
          observerRevision === lastAccepted.observerRevision)
        throw new Error("Duplicate native source/observer revision pair rejected.");
    }

    return Object.freeze({ sourceId, sourceRevision, sourceRevisionId, observerId, observerRevision });
  }

  function schedule() {
    if (!running || scheduled !== null || inFlight !== null) return;
    scheduled = requestFrame(() => {
      scheduled = null;
      const acceptedGeneration = generation;
      const operation = (async () => {
        try {
          const envelope = await captureFrame(lastAccepted);
          if (!running || acceptedGeneration !== generation) return;
          const next = validateNext(envelope);
          const delivery = await runtime.submit(envelope);
          if (!running || acceptedGeneration !== generation) return;
          if (delivery?.cancelled) throw new Error("Visualize cancelled the native frame before delivery.");
          lastAccepted = next;
          onFrame(Object.freeze({ ...next, delivery }));
        } catch (error) {
          if (running && acceptedGeneration === generation) {
            running = false;
            generation += 1;
            onError(error);
          }
        }
      })();
      inFlight = operation.finally(() => {
        inFlight = null;
        schedule();
      });
    });
  }

  function start() {
    if (running) throw new Error("The Bunnies → Visualize frame stream is already running.");
    if (lastAccepted) throw new Error("A stopped frame stream cannot be restarted; create a new stream to establish a new epoch.");
    running = true;
    generation += 1;
    schedule();
    return controller;
  }

  async function stop() {
    if (!running && scheduled === null && inFlight === null) return;
    running = false;
    generation += 1;
    if (scheduled !== null) {
      cancelFrame(scheduled);
      scheduled = null;
    }
    if (inFlight) await inFlight;
  }

  const controller = Object.freeze({
    start,
    stop,
    get isRunning() { return running; },
    get lastAcceptedFrame() { return lastAccepted; }
  });
  return controller;
}
