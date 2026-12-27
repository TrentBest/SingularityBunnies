import assert from "node:assert/strict";
import { createBunniesVisualizeFrameStream } from "../site/native-visualize/live-frame-stream.mjs";

function fixture(sourceRevision, observerRevision = 1, sourceRevisionId = `tick-${sourceRevision}`) {
  return {
    schema: "visualize.browser-submission.v1",
    source: { sourceId: "SingularityBunnies.RabbitPopulation", sourceRevision, sourceRevisionId },
    observer: { observerId: "field-station-observer", observerRevision },
    view: {}, commands: [], geometries: [], materials: [], instances: [], imageCompositions: []
  };
}

function harness(frames, options = {}) {
  const callbacks = [];
  const cancelled = [];
  const deliveries = [];
  const errors = [];
  let cursor = 0;
  const submitGate = options.submitGate ?? null;
  const runtime = {
    async submit(frame) {
      if (submitGate) await submitGate;
      deliveries.push(frame);
      return { sequence: deliveries.length, cancelled: false };
    }
  };
  const stream = createBunniesVisualizeFrameStream({
    runtime,
    captureFrame: async previous => {
      options.onCapture?.(previous);
      if (cursor >= frames.length) throw new Error("fixture exhausted");
      return frames[cursor++];
    },
    requestFrame(callback) { callbacks.push(callback); return callbacks.length; },
    cancelFrame(handle) { cancelled.push(handle); },
    onFrame: options.onFrame ?? (() => {}),
    onError: error => errors.push(error)
  });
  return {
    stream, callbacks, cancelled, deliveries, errors,
    async step() {
      const callback = callbacks.shift();
      assert.ok(callback, "a frame callback should be scheduled");
      callback();
      // Let capture, submit, and the completion continuation settle.
      await new Promise(resolve => setImmediate(resolve));
      await new Promise(resolve => setImmediate(resolve));
    }
  };
}

{
  const capturedPrevious = [];
  const h = harness([fixture(240), fixture(241), fixture(241, 2)], {
    onCapture: previous => capturedPrevious.push(previous)
  });
  h.stream.start();
  await h.step();
  await h.step();
  await h.step();
  assert.equal(h.deliveries.length, 3);
  assert.deepEqual(h.deliveries.map(frame => frame.source.sourceRevision), [240, 241, 241]);
  assert.deepEqual(h.deliveries.map(frame => frame.observer.observerRevision), [1, 1, 2]);
  assert.equal(capturedPrevious[0], null);
  assert.equal(capturedPrevious[1].sourceRevision, 240);
  assert.equal(capturedPrevious[2].observerRevision, 1);
  assert.equal(h.stream.lastAcceptedFrame.sourceRevision, 241);
  assert.equal(h.stream.lastAcceptedFrame.observerRevision, 2);
  await h.stream.stop();
  assert.equal(h.stream.isRunning, false);
}

for (const [name, frames] of [
  ["source regression", [fixture(241), fixture(240)]],
  ["observer regression", [fixture(241, 2), fixture(242, 1)]],
  ["duplicate pair", [fixture(241), fixture(241)]],
  ["source token mutation", [fixture(241, 1, "original"), fixture(241, 2, "mutated")]]
]) {
  const h = harness(frames);
  h.stream.start();
  await h.step();
  await h.step();
  assert.equal(h.deliveries.length, 1, name);
  assert.equal(h.errors.length, 1, name);
  assert.match(h.errors[0].message, /revision|Duplicate|token/i, name);
  assert.equal(h.stream.isRunning, false, name);
}

{
  let release;
  const gate = new Promise(resolve => { release = resolve; });
  const h = harness([fixture(10), fixture(11)], { submitGate: gate });
  // Block the first submission to prove the stream does not schedule another
  // capture while Visualize is still consuming the previous immutable frame.
  h.stream.start();
  const callback = h.callbacks.shift();
  callback();
  await new Promise(resolve => setImmediate(resolve));
  assert.equal(h.callbacks.length, 0);
  const stopping = h.stream.stop();
  release();
  await stopping;
  assert.equal(h.deliveries.length, 1);
}

{
  const h = harness([fixture(10)]);
  h.stream.start();
  await h.stream.stop();
  assert.equal(h.cancelled.length, 1);
  assert.equal(h.stream.isRunning, false);
}

console.log("BUNNIES_VISUALIZE_FRAME_STREAM_TESTS_PASSED");
