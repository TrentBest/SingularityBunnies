import assert from "node:assert/strict";
import { createServer } from "node:http";
import { readFile, mkdir, stat, writeFile } from "node:fs/promises";
import { extname, resolve, sep } from "node:path";
import { pathToFileURL } from "node:url";

const root = resolve(process.cwd());
const fixture = resolve(process.env.VISUALIZER_FRAME_SUBMISSION ?? "./artifacts/visualizer-frame-submission.json");
const nextFixture = resolve(process.env.VISUALIZER_NEXT_FRAME_SUBMISSION ?? "./artifacts/visualizer-next-frame-submission.json");
const outputDirectory = resolve(process.env.VISUALIZER_BROWSER_PROOF_DIR ?? "./artifacts/browser-webgpu-proof");
const playwrightEntry = process.env.PLAYWRIGHT_MODULE_PATH;
assert.ok(playwrightEntry, "PLAYWRIGHT_MODULE_PATH must point to the installed Playwright ESM entry.");
const { chromium } = await import(pathToFileURL(playwrightEntry).href);
await mkdir(outputDirectory, { recursive: true });

const firstEnvelope = JSON.parse(await readFile(fixture, "utf8"));
const nextEnvelope = JSON.parse(await readFile(nextFixture, "utf8"));
assert.equal(firstEnvelope.schema, "visualize.browser-submission.v1");
assert.equal(nextEnvelope.schema, "visualize.browser-submission.v1");
assert.equal(firstEnvelope.source.sourceId, "SingularityBunnies.RabbitPopulation");
assert.equal(nextEnvelope.source.sourceId, firstEnvelope.source.sourceId);
assert.ok(nextEnvelope.source.sourceRevision > firstEnvelope.source.sourceRevision,
  "Successive native frames must have strictly increasing source revisions.");
assert.equal(nextEnvelope.observer.observerId, firstEnvelope.observer.observerId);
const identityKey = item => [item.entityId, item.partId, item.representation].join("|");
const firstIdentities = firstEnvelope.instances.find(item => item.id === 4)?.identityMap ?? [];
const nextIdentities = nextEnvelope.instances.find(item => item.id === 4)?.identityMap ?? [];
const nextIdentitySet = new Set(nextIdentities.map(identityKey));
const stableIdentityCount = firstIdentities.filter(item => nextIdentitySet.has(identityKey(item))).length;
assert.ok(stableIdentityCount >= 72,
  `Expected at least 72 stable rabbit identities across frames; found ${stableIdentityCount}.`);

const mimeTypes = new Map([
  [".html", "text/html; charset=utf-8"],
  [".mjs", "text/javascript; charset=utf-8"],
  [".js", "text/javascript; charset=utf-8"],
  [".json", "application/json; charset=utf-8"],
  [".wasm", "application/wasm"],
  [".dll", "application/octet-stream"],
  [".dat", "application/octet-stream"],
  [".blat", "application/octet-stream"],
  [".pdb", "application/octet-stream"]
]);
const server = createServer(async (request, response) => {
  try {
    const pathname = decodeURIComponent(new URL(request.url, "http://localhost").pathname);
    const filePath = resolve(root, "." + pathname);
    if (filePath !== root && !filePath.startsWith(root + sep)) {
      response.writeHead(403).end("Forbidden");
      return;
    }
    const bytes = await readFile(filePath);
    response.writeHead(200, { "content-type": mimeTypes.get(extname(filePath)) ?? "application/octet-stream" });
    response.end(bytes);
  } catch {
    response.writeHead(404).end("Not found");
  }
});
await new Promise((resolveListen, reject) => {
  server.once("error", reject);
  server.listen(8765, "127.0.0.1", resolveListen);
});

let browser;
try {
  browser = await chromium.launch({
    headless: true,
    args: [
      "--enable-unsafe-webgpu",
      "--enable-unsafe-swiftshader",
      "--enable-features=Vulkan",
      "--enable-gpu",
      "--use-angle=swiftshader",
      "--use-vulkan=swiftshader",
      "--use-webgpu-adapter=swiftshader"
    ]
  });
  const page = await browser.newPage({ viewport: { width: 1440, height: 1000 }, deviceScaleFactor: 1 });
  const pageErrors = [];
  const consoleMessages = [];
  const failedModuleResponses = [];
  const failedResponses = [];
  page.on("pageerror", error => pageErrors.push(error.message));
  page.on("console", message => {
    if (message.type() === "error") consoleMessages.push(message.text());
  });
  page.on("console", message => { if (message.type() === "error") pageErrors.push("console: " + message.text()); });
  page.on("requestfailed", request => { if (request.url().includes("/native-visualize/wasm/")) failedResponses.push("request failed " + request.url() + " · " + (request.failure()?.errorText ?? "unknown")); });
  page.on("response", response => {
    if (response.status() >= 400) {
      const failure = response.status() + " " + response.url();
      if (response.url().includes("/native-visualize/wasm/")) failedResponses.push(failure);
      if (response.url().endsWith(".mjs")) failedModuleResponses.push(failure);
    }
  });
  await page.goto("http://127.0.0.1:8765/SingularityBunnies/site/native-visualize/visualizer-frame.html", { waitUntil: "networkidle" });
  await page.waitForFunction(() =>
    document.querySelector("#physics-observation")?.dataset.state === "loaded",
    null,
    { timeout: 10000 }
  );
  const physicsPanel = await page.locator("#physics-observation").innerText();
  assert.match(physicsPanel, /850 W\/m²/);
  assert.match(physicsPanel, /306–357 W/);
  assert.match(physicsPanel, /Illustrative fixture only/);
  assert.deepEqual(failedModuleResponses, [], "A Visualize browser runtime module failed to load.");
  assert.deepEqual(pageErrors, [], "The Visualize browser host failed during module initialization.");
  const renderButton = page.getByRole("button", { name: "Render all commands" });
  const submitFrame = async (path, expectedRevision, expectedSequence) => {
    await page.locator("#submission").setInputFiles(path);
    await page.waitForFunction(() => {
      const button = document.querySelector("#render");
      const status = document.querySelector("#status")?.textContent ?? "";
      return (button && !button.disabled) || status.startsWith("Submission rejected:");
    }, null, { timeout: 30000 });
    const submissionStatus = await page.locator("#status").textContent();
    assert.equal(await renderButton.isEnabled(), true, "Browser rejected the C# fixture: " + submissionStatus);
    await renderButton.click();
    await page.waitForFunction(() => {
      const status = document.querySelector("#status")?.textContent ?? "";
      return status.startsWith("SUBMITTED") || status.startsWith("Render failed:");
    }, null, { timeout: 30000 });
    const renderStatus = await page.locator("#status").textContent();
    assert.ok(renderStatus?.startsWith("SUBMITTED"), "Browser WebGPU render failed: " + renderStatus);
    assert.ok(renderStatus.includes("SUBMITTED · frame " + expectedSequence));
    assert.ok(renderStatus.includes("source: SingularityBunnies.RabbitPopulation @ " + expectedRevision));
    return renderStatus;
  };
  const firstRenderStatus = await submitFrame(fixture, firstEnvelope.source.sourceRevision, 1);
  const secondRenderStatus = await submitFrame(nextFixture, nextEnvelope.source.sourceRevision, 2);
  assert.ok(secondRenderStatus.includes("observer: bunnies-proof-observer @ 1"));
  assert.deepEqual(pageErrors, [], "The browser host raised an uncaught page error.");

  const canvas = page.locator("#surface");
  const screenshotPath = resolve(outputDirectory, "visualizer-frame-webgpu.png");
  await canvas.screenshot({ path: screenshotPath });
  const screenshot = await stat(screenshotPath);
  assert.ok(screenshot.size > 1024, "The browser canvas screenshot is unexpectedly small.");

  const evidence = await page.evaluate(() => ({
    userAgent: navigator.userAgent,
    secureContext: isSecureContext,
    webGpuAvailable: Boolean(navigator.gpu),
    canvasWidth: document.querySelector("#surface").width,
    canvasHeight: document.querySelector("#surface").height,
    status: document.querySelector("#status").textContent
  }));
  assert.equal(evidence.webGpuAvailable, true);
  assert.ok(evidence.status.includes("source: SingularityBunnies.RabbitPopulation @ " + nextEnvelope.source.sourceRevision));
  assert.ok(evidence.status.includes("observer: bunnies-proof-observer @ 1"), "Browser delivery must retain the Renderer observer identity and revision.");
  assert.ok(evidence.status.includes("SUBMITTED · frame 2"));
  assert.match(evidence.status, /ordered draw calls: [1-9][0-9]*/);
  assert.match(evidence.status, /total indices: [1-9][0-9]*/);
  await writeFile(resolve(outputDirectory, "browser-proof.json"), JSON.stringify({
    schema: "visualize.browser-webgpu-smoke.v1",
    fixture: "SingularityBunnies.RabbitPopulation successive native frames",
    frames: [
      { sourceRevision: firstEnvelope.source.sourceRevision, status: firstRenderStatus },
      { sourceRevision: nextEnvelope.source.sourceRevision, status: secondRenderStatus }
    ],
    stableRabbitIdentityCount: stableIdentityCount,
    screenshot: "visualizer-frame-webgpu.png",
    screenshotBytes: screenshot.size,
    ...evidence
  }, null, 2) + "\n");
  console.log("BROWSER_WEBGPU_PIXEL_CAPTURE=" + screenshotPath);
  console.log("BROWSER_WEBGPU_EVIDENCE=" + resolve(outputDirectory, "browser-proof.json"));
  console.log(evidence.status);

  pageErrors.length = 0;
  failedResponses.length = 0;
  await page.goto("http://127.0.0.1:8765/SingularityBunnies/site/native-visualize/live-habitat.html", { waitUntil: "networkidle" });
  try {
    await page.waitForFunction(() => {
    const status = document.querySelector("#status")?.textContent ?? "";
    const tick = Number(status.match(/@ tick (\d+)/)?.[1] ?? 0);
    return (status.startsWith("LIVE NATIVE FRAME") && tick >= 3) ||
      status.startsWith("Native WebAssembly host failed:") ||
      status.startsWith("Native frame stream stopped:") ||
      status.startsWith("Visualize unavailable:");
    }, null, { polling: 100, timeout: 45000 });
  } catch (error) {
    const diagnostic = await page.locator("#status").innerText().catch(() => "<status unavailable>");
    throw new Error("Live WebAssembly frame delivery timed out. Last status: " + diagnostic +
      "\nPage errors: " + JSON.stringify(pageErrors) +
      "\nConsole errors: " + JSON.stringify(consoleMessages) +
      "\nFailed asset responses: " + JSON.stringify(failedResponses) +
      "\nOriginal wait failure: " + error.message);
  }
  const liveStatus = await page.locator("#status").innerText();
  assert.ok(liveStatus.startsWith("LIVE NATIVE FRAME"), "Native browser host did not deliver a live frame: " + liveStatus);
  assert.match(liveStatus, /source: SingularityBunnies\.RabbitPopulation @ tick [3-9][0-9]*/);
  assert.match(liveStatus, /observer: bunnies-live-browser-observer @ revision 1/);
  assert.match(liveStatus, /FSM_API → Bunnies → Renderer → Visualize WebGPU/);
  assert.match(liveStatus, /FSM_UserIO semantic host/);
  // Prove browser-hosted movement and look input alter the Renderer observer
  // revision without replacing or fabricating the native source revision.
  const initialObserverRevision = Number(liveStatus.match(/observer: bunnies-live-browser-observer @ revision (\d+)/)?.[1] ?? 0);
  assert.equal(initialObserverRevision, 1);
  await page.keyboard.down("w");
  try {
    await page.waitForFunction(() => {
      const status = document.querySelector("#status")?.textContent ?? "";
      const revision = Number(status.match(/observer: bunnies-live-browser-observer @ revision (\d+)/)?.[1] ?? 0);
      const z = Number(status.match(/camera: [-\d.]+, [-\d.]+, ([-\d.]+)/)?.[1] ?? 50);
      return revision > 1 && z < 49.9;
    }, null, { timeout: 10000 });
  } finally {
    await page.keyboard.up("w");
  }
  const movedStatus = await page.locator("#status").innerText();
  const movedRevision = Number(movedStatus.match(/observer: bunnies-live-browser-observer @ revision (\d+)/)?.[1] ?? 0);
  assert.ok(movedRevision > initialObserverRevision, "WASD movement must advance observer provenance.");

  // A lost host focus must release held movement rather than leaving a stale key active.
  const cameraZ = status => Number(status.match(/camera: [-\d.]+, [-\d.]+, ([-\d.]+)/)?.[1] ?? 50);
  await page.keyboard.down("w");
  try {
    await page.waitForFunction(previousZ => {
      const status = document.querySelector("#status")?.textContent ?? "";
      return cameraZFromStatus(status) < previousZ - 0.05;
      function cameraZFromStatus(value) {
        return Number(value.match(/camera: [-\d.]+, [-\d.]+, ([-\d.]+)/)?.[1] ?? 50);
      }
    }, cameraZ(movedStatus), { timeout: 10000 });
    await page.evaluate(() => window.dispatchEvent(new Event("blur")));
    const blurStatus = await page.locator("#status").innerText();
    const stoppedZ = cameraZ(blurStatus);
    const stoppedSequence = Number(blurStatus.match(/delivered (\d+)/)?.[1] ?? 0);
    await page.waitForFunction(sequence => {
      const status = document.querySelector("#status")?.textContent ?? "";
      return Number(status.match(/delivered (\d+)/)?.[1] ?? 0) >= sequence + 3;
    }, stoppedSequence, { timeout: 10000 });
    const afterFocusLoss = await page.locator("#status").innerText();
    assert.ok(Math.abs(cameraZ(afterFocusLoss) - stoppedZ) < 0.0001,
      "Camera movement continued after host focus was lost.");
    await page.evaluate(() => window.dispatchEvent(new Event("focus")));
  } finally {
    await page.keyboard.up("w");
  }

  const bounds = await page.locator("#surface").boundingBox();
  assert.ok(bounds, "Native habitat canvas must be visible for pointer-look input.");
  await page.mouse.move(bounds.x + bounds.width * 0.5, bounds.y + bounds.height * 0.5);
  await page.mouse.down();
  await page.mouse.move(bounds.x + bounds.width * 0.62, bounds.y + bounds.height * 0.5, { steps: 4 });
  await page.mouse.up();
  await page.waitForFunction(revision => {
    const status = document.querySelector("#status")?.textContent ?? "";
    const current = Number(status.match(/observer: bunnies-live-browser-observer @ revision (\d+)/)?.[1] ?? 0);
    return current > revision;
  }, movedRevision, { timeout: 10000 });
  const interactiveStatus = await page.locator("#status").innerText();
  assert.match(interactiveStatus, /observer: bunnies-live-browser-observer @ revision [2-9][0-9]*/);
  assert.match(interactiveStatus, /camera:/);
  assert.deepEqual(failedResponses, [], "The native WebAssembly habitat requested a missing asset.");
  assert.deepEqual(pageErrors, [], "The native WebAssembly habitat raised an uncaught browser error.");
  const liveEvidence = await page.evaluate(() => ({
    userAgent: navigator.userAgent,
    webGpuAvailable: Boolean(navigator.gpu),
    status: document.querySelector("#status").textContent,
    canvasWidth: document.querySelector("#surface").width,
    canvasHeight: document.querySelector("#surface").height
  }));
  assert.equal(liveEvidence.webGpuAvailable, true);
  const liveScreenshotPath = resolve(outputDirectory, "native-wasm-live-habitat.png");
  await page.locator("#surface").screenshot({ path: liveScreenshotPath });
  const liveScreenshot = await stat(liveScreenshotPath);
  assert.ok(liveScreenshot.size > 1024, "The live native habitat screenshot is unexpectedly small.");
  await writeFile(resolve(outputDirectory, "native-wasm-habitat-proof.json"), JSON.stringify({
    schema: "singularity-bunnies.native-wasm-habitat-proof.v1",
    authority: ".NET 10 WebAssembly + FSM_API → Bunnies → Renderer → Visualize WebGPU",
    screenshot: "native-wasm-live-habitat.png",
    screenshotBytes: liveScreenshot.size,
    ...liveEvidence
  }, null, 2) + "\n");
  console.log("NATIVE_WASM_LIVE_HABITAT=" + liveEvidence.status);
} finally {
  await browser?.close();
  await new Promise(resolveClose => server.close(resolveClose));
}
