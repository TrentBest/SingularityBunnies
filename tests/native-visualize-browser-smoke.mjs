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
  [".json", "application/json; charset=utf-8"]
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
  const failedModuleResponses = [];
  page.on("pageerror", error => pageErrors.push(error.message));
  page.on("response", response => {
    if (response.url().endsWith(".mjs") && response.status() >= 400)
      failedModuleResponses.push(response.status() + " " + response.url());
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
} finally {
  await browser?.close();
  await new Promise(resolveClose => server.close(resolveClose));
}
