const { chromium } = require('playwright');

(async () => {
  const browser = await chromium.launch({
    headless: true,
    args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-webgl', '--ignore-gpu-blocklist']
  });
  const page = await browser.newPage({ viewport: { width: 1280, height: 800 } });
  const pageErrors = [];
  const consoleErrors = [];
  page.on('pageerror', error => pageErrors.push(error.message));
  page.on('console', message => {
    if (message.type() === 'error') consoleErrors.push(message.text());
  });

  try {
    await page.goto('http://127.0.0.1:4173/', { waitUntil: 'networkidle', timeout: 45000 });
    await page.waitForSelector('#world canvas', { timeout: 15000 });
    await page.waitForTimeout(1800);

    const state = await page.evaluate(() => {
      const canvas = document.querySelector('#world canvas');
      const gl = canvas && (canvas.getContext('webgl2') || canvas.getContext('webgl'));
      if (!canvas || !gl) return { hasCanvas: !!canvas, hasWebGL: !!gl };
      const pixels = new Uint8Array(4 * 20 * 20);
      const colors = new Set();
      for (let y = 0; y < 20; y++) {
        for (let x = 0; x < 20; x++) {
          const offset = (y * 20 + x) * 4;
          gl.readPixels(
            Math.floor((x + 0.5) * canvas.width / 20),
            Math.floor((y + 0.5) * canvas.height / 20),
            1, 1, gl.RGBA, gl.UNSIGNED_BYTE, pixels.subarray(offset, offset + 4)
          );
          colors.add(Array.from(pixels.subarray(offset, offset + 3)).join(','));
        }
      }
      return {
        hasCanvas: true,
        hasWebGL: true,
        width: canvas.width,
        height: canvas.height,
        distinctSampledColors: colors.size,
        population: document.querySelector('#pop')?.textContent,
        tick: document.querySelector('#tick')?.textContent,
        introPresent: !!document.querySelector('#intro')
      };
    });

    if (!state.hasCanvas || !state.hasWebGL) throw new Error('Exhibit did not create a WebGL canvas: ' + JSON.stringify(state));
    if (state.width < 640 || state.height < 400) throw new Error('WebGL canvas has invalid dimensions: ' + JSON.stringify(state));
    if (state.distinctSampledColors < 8) throw new Error('Rendered scene appears blank or flat: ' + JSON.stringify(state));
    if (!state.population || state.population === '—') throw new Error('Population HUD did not initialize: ' + JSON.stringify(state));
    if (!state.tick || state.tick === '—' || Number(state.tick.replaceAll(',', '')) < 1) throw new Error('Simulation tick did not advance: ' + JSON.stringify(state));
    if (pageErrors.length) throw new Error('Browser page errors: ' + pageErrors.join(' | '));
    if (consoleErrors.length) throw new Error('Browser console errors: ' + consoleErrors.join(' | '));

    console.log('Browser exhibit smoke test passed:', JSON.stringify(state));
  } finally {
    await browser.close();
  }
})().catch(error => {
  console.error(error);
  process.exit(1);
});
