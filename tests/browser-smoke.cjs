const { chromium } = require('playwright');
const { PNG } = require('pngjs');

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
    const bootPopulation = await page.evaluate(() => ({
      population: document.querySelector('#pop')?.textContent,
      action: document.querySelector('#populationAction')?.textContent
    }));
    if (bootPopulation.population !== '36' || bootPopulation.action !== 'RUN STRESS TEST')
      throw new Error('Compact resident population did not initialize: ' + JSON.stringify(bootPopulation));
    await page.waitForTimeout(1800);

    const passportInitial = await page.evaluate(() => ({
      available: !!window.WorkshopPassport,
      schema: window.WorkshopPassport?.getSnapshot()?.schema,
      enabled: window.WorkshopPassport?.getSnapshot()?.enabled,
      recorded: window.WorkshopPassport?.hasVisited('singularity-bunnies')
    }));
    if (!passportInitial.available || passportInitial.schema !== 1 || !passportInitial.enabled || !passportInitial.recorded)
      throw new Error('Local Workshop passport did not record the Bunnies visit: ' + JSON.stringify(passportInitial));
    await page.locator('#enter').click();
    await page.waitForFunction(() => document.querySelector('#intro')?.classList.contains('hidden'), null, { timeout: 5000 });
    // Pointer lock can be deferred by headless Chromium while the intro overlay
    // is transitioning. The exhibit also supports the ordinary follow-up canvas
    // click, so exercise that host path before declaring acquisition unavailable.
    if (await page.evaluate(() => document.pointerLockElement !== document.querySelector('#world canvas'))) {
      await page.locator('#world canvas').click({ position: { x: 640, y: 400 } });
    }
    try {
      await page.waitForFunction(() => document.pointerLockElement === document.querySelector('#world canvas'), null, { timeout: 5000 });
    } catch {
      const acquisition = await page.evaluate(() => ({
        introHidden: document.querySelector('#intro')?.classList.contains('hidden'),
        pointerLockSupported: typeof document.querySelector('#world canvas')?.requestPointerLock === 'function',
        pointerLocked: document.pointerLockElement === document.querySelector('#world canvas'),
        diagnostics: window.BunniesInputDiagnostics?.snapshot()
      }));
      throw new Error('First-person pointer lock was not acquired after the entry and canvas-click paths: ' + JSON.stringify(acquisition));
    }
    await page.keyboard.down('KeyW');
    const heldBeforePointerUnlock = await page.evaluate(() => window.BunniesInputDiagnostics?.snapshot());
    if (!heldBeforePointerUnlock?.heldKeys.includes('KeyW'))
      throw new Error('First-person keyboard source was not acquired: ' + JSON.stringify(heldBeforePointerUnlock));
    if (heldBeforePointerUnlock.lastSemanticIntent !== 'bunnies.navigation.move' ||
        heldBeforePointerUnlock.playerAxes?.forward !== 1)
      throw new Error('Keyboard input did not become an accepted semantic movement interaction: ' + JSON.stringify(heldBeforePointerUnlock));
    await page.evaluate(() => document.dispatchEvent(new MouseEvent('mousemove', { movementX: 12, movementY: -6 })));
    const semanticLook = await page.evaluate(() => window.BunniesInputDiagnostics?.snapshot());
    if (semanticLook?.lastSemanticIntent !== 'bunnies.navigation.look' ||
        semanticLook.lastSemanticSource !== 'pointer' || semanticLook.yaw === 0 || semanticLook.pitch === 0)
      throw new Error('Pointer look did not become an independent semantic look interaction: ' + JSON.stringify(semanticLook));
    // Pointer-lock loss must invalidate every held movement source, even when
    // the browser does not deliver a matching key-up event.
    await page.keyboard.press('Escape');
    await page.waitForFunction(() => document.pointerLockElement === null, null, { timeout: 5000 });
    const afterPointerUnlock = await page.evaluate(() => window.BunniesInputDiagnostics?.snapshot());
    if (afterPointerUnlock?.heldKeys.length !== 0 || afterPointerUnlock.lastInputReset !== 'pointer-lock-lost' ||
        afterPointerUnlock.playerAxes?.forward !== 0 || afterPointerUnlock.playerAxes?.strafe !== 0 ||
        afterPointerUnlock.lastSemanticIntent !== 'bunnies.navigation.move')
      throw new Error('Pointer-lock loss did not clear held movement through the semantic host boundary: ' + JSON.stringify(afterPointerUnlock));
    await page.keyboard.up('KeyW');

    await page.keyboard.down('KeyW');
    const heldBeforeBlur = await page.evaluate(() => window.BunniesInputDiagnostics?.snapshot());
    if (!heldBeforeBlur?.heldKeys.includes('KeyW'))
      throw new Error('Keyboard source was not reacquired after pointer unlock: ' + JSON.stringify(heldBeforeBlur));
    await page.evaluate(() => window.dispatchEvent(new Event('blur')));
    const afterBlur = await page.evaluate(() => window.BunniesInputDiagnostics?.snapshot());
    if (afterBlur?.heldKeys.length !== 0 || afterBlur.lastInputReset !== 'window-blur' ||
        afterBlur.playerAxes?.forward !== 0 || afterBlur.playerAxes?.strafe !== 0)
      throw new Error('Window blur did not clear semantic movement sources: ' + JSON.stringify(afterBlur));
    await page.keyboard.up('KeyW');

    // Release pointer lock before exercising ordinary DOM controls so the
    // browser does not retarget clicks.
    // Explicitly release pointer lock as well: headless Chromium can deliver Escape
    // before the asynchronous pointer-lock transition has settled.
    await page.evaluate(() => document.exitPointerLock?.());
    await page.waitForFunction(() => document.pointerLockElement === null, null, { timeout: 5000 });
    await page.locator('#journeyToggle').click();
    if (!(await page.locator('#journeyPanel').isVisible()))
      throw new Error('Workshop journey disclosure panel did not open');
    await page.locator('#journeyPause').click();
    const pausedPassport = await page.evaluate(() => ({
      enabled: window.WorkshopPassport.getSnapshot().enabled,
      recorded: window.WorkshopPassport.hasVisited('singularity-bunnies'),
      visits: Object.keys(window.WorkshopPassport.getSnapshot().visits)
    }));
    if (pausedPassport.enabled || pausedPassport.recorded || pausedPassport.visits.length !== 0)
      throw new Error('Pause & clear did not erase and disable local journey memory: ' + JSON.stringify(pausedPassport));
    await page.locator('#journeyResume').click();
    const resumedPassport = await page.evaluate(() => ({
      enabled: window.WorkshopPassport.getSnapshot().enabled,
      recorded: window.WorkshopPassport.hasVisited('singularity-bunnies')
    }));
    if (!resumedPassport.enabled || !resumedPassport.recorded)
      throw new Error('Resume did not restore local journey memory: ' + JSON.stringify(resumedPassport));

    const censusRules = await page.evaluate(() => ({
      eligible: document.querySelector('#stationEligible')?.textContent,
      lowEnergy: document.querySelector('#stationLowEnergy')?.textContent,
      explanation: document.querySelector('#stationPanel p')?.textContent
    }));
    const reproductionDiagnostics = await page.evaluate(() => ({
      resting: document.querySelector('#stationRestingIneligible')?.textContent,
      interval: document.querySelector('#stationIntervalWaiting')?.textContent,
      cap: document.querySelector('#stationLimitBlocked')?.textContent
    }));
    if (censusRules.eligible === undefined || censusRules.lowEnergy === undefined ||
        reproductionDiagnostics.resting === undefined || reproductionDiagnostics.interval === undefined ||
        reproductionDiagnostics.cap === undefined ||
        !censusRules.explanation?.includes('180-tick age boundary') ||
        !censusRules.explanation.includes('50% energy') ||
        !censusRules.explanation.includes('4,096-resident population cap'))
      throw new Error('Census does not explain or expose all natural reproduction eligibility reasons: ' +
        JSON.stringify({ censusRules, reproductionDiagnostics }));

    const engineNeutral = await page.evaluate(() => {
      const descriptor = window.BunniesSimulation?.getWorkloadDescriptor();
      const snapshot = window.BunniesSimulation?.getSnapshot();
      return {
        schemaVersion: snapshot?.schemaVersion,
        descriptorSeed: descriptor?.seed,
        count: snapshot?.population,
        rows: snapshot?.rabbits?.length,
        distinctAges: new Set(snapshot?.rabbits?.map(r => r.age)).size,
        distinctEnergy: new Set(snapshot?.rabbits?.map(r => r.energy)).size,
        leaksRendererObjects: snapshot?.rabbits?.some(r => 'mesh' in r || 'root' in r),
        reproductionPopulationLimit: descriptor?.reproductionPopulationLimit,
        capacity: descriptor?.capacity
      };
    });
    if (engineNeutral.schemaVersion !== 1 || engineNeutral.rows !== engineNeutral.count ||
        engineNeutral.count < 36 || engineNeutral.distinctAges < 20 || engineNeutral.distinctEnergy < 20 ||
        engineNeutral.leaksRendererObjects || engineNeutral.reproductionPopulationLimit !== 4096 ||
        engineNeutral.capacity !== 4096)
      throw new Error('Engine-neutral simulation snapshot or founder phase variation is invalid: ' + JSON.stringify(engineNeutral));

    const naturalPopulation = await page.evaluate(() => ({
      population: Number(document.querySelector('#pop')?.textContent || 0),
      action: document.querySelector('#populationAction')?.textContent
    }));
    if (naturalPopulation.population < 36 || naturalPopulation.action !== 'RUN STRESS TEST')
      throw new Error('Naturally grown compact population or stress control is invalid: ' + JSON.stringify(naturalPopulation));

    await page.locator('#pauseSimulation').click();
    if ((await page.locator('#pauseSimulation').textContent()) !== 'RESUME')
      throw new Error('Pause control did not enter the paused state');
    // Let any animation frame already in flight finish before establishing the
    // paused baseline; the pause click can race one final simulation tick.
    await page.evaluate(() => new Promise(resolve =>
      requestAnimationFrame(() => requestAnimationFrame(resolve))));
    const tickAfterPauseSettled = await page.locator('#tick').textContent();
    await page.waitForTimeout(650);
    const tickWhilePaused = await page.locator('#tick').textContent();
    if (tickWhilePaused !== tickAfterPauseSettled)
      throw new Error('Simulation tick advanced while globally paused: ' + tickAfterPauseSettled + ' -> ' + tickWhilePaused);
    await page.locator('#pauseSimulation').click();
    if ((await page.locator('#pauseSimulation').textContent()) !== 'PAUSE')
      throw new Error('Resume control did not restore simulation updates');

    try {
      await page.waitForFunction(() => Number(document.querySelector('#births')?.textContent?.replaceAll(',', '') || 0) > 0, null, { timeout: 20000 });
    } catch {
      const diagnostics = await page.evaluate(() => ({
        tick: document.querySelector('#tick')?.textContent,
        population: document.querySelector('#pop')?.textContent,
        births: document.querySelector('#births')?.textContent,
        reproduction: document.querySelector('#reproductionAction')?.textContent,
        paused: document.querySelector('#pauseSimulation')?.textContent
      }));
      throw new Error('Natural reproduction produced no births; browser simulation diagnostics: ' + JSON.stringify(diagnostics));
    }
    const naturalGrowth = await page.evaluate(() => ({
      population: Number(document.querySelector('#pop')?.textContent?.replaceAll(',', '')),
      births: Number(document.querySelector('#births')?.textContent?.replaceAll(',', '')),
      reproduction: document.querySelector('#reproductionAction')?.textContent
    }));
    if (naturalGrowth.births <= 0 || naturalGrowth.population <= 36 || naturalGrowth.reproduction !== 'REPRODUCTION: ON')
      throw new Error('Natural reproduction did not occur outside the stress test: ' + JSON.stringify(naturalGrowth));

    await page.evaluate(() => document.querySelector('#stationPanel')?.classList.add('open'));
    await page.locator('#populationAction').click();
    await page.waitForFunction(() => Number(document.querySelector('#pop')?.textContent) > 36, null, { timeout: 10000 });
    const runningState = await page.evaluate(() => ({
      population: Number(document.querySelector('#pop')?.textContent),
      action: document.querySelector('#populationAction')?.textContent
    }));
    if (runningState.population <= 36 || runningState.action !== 'STOP STRESS TEST')
      throw new Error('Stress test did not enter its running state: ' + JSON.stringify(runningState));

    await page.locator('#populationAction').click();
    if ((await page.locator('#populationAction').textContent()) !== 'RESTORE INITIAL POPULATION')
      throw new Error('Stopping the stress test did not expose the restore action');

    await page.locator('#populationAction').click();
    await page.waitForFunction(() => document.querySelector('#pop')?.textContent === '36' && document.querySelector('#populationAction')?.textContent === 'RUN STRESS TEST', null, { timeout: 30000 });
    const restoredState = await page.evaluate(() => ({
      population: document.querySelector('#pop')?.textContent,
      action: document.querySelector('#populationAction')?.textContent
    }));
    if (restoredState.population !== '36' || restoredState.action !== 'RUN STRESS TEST')
      throw new Error('Eagle restoration did not return to the initial population: ' + JSON.stringify(restoredState));

    const canvasShot = await page.locator('#world canvas').screenshot();
    const png = PNG.sync.read(canvasShot);
    const colors = new Set();
    for (let y = 0; y < 20; y++) {
      for (let x = 0; x < 20; x++) {
        const sampleY = Math.min(png.height - 1, Math.floor((y + 0.5) * png.height / 20));
        const sampleX = Math.min(png.width - 1, Math.floor((x + 0.5) * png.width / 20));
        const px = (sampleY * png.width + sampleX) * 4;
        colors.add(Array.from(png.data.subarray(px, px + 3)).join(','));
      }
    }
    const state = await page.evaluate(() => ({
      hasCanvas: !!document.querySelector('#world canvas'),
      hasWebGL: !!(document.querySelector('#world canvas')?.getContext('webgl2') || document.querySelector('#world canvas')?.getContext('webgl')),
      width: document.querySelector('#world canvas')?.width ?? 0,
      height: document.querySelector('#world canvas')?.height ?? 0,
      population: document.querySelector('#pop')?.textContent,
      tick: document.querySelector('#tick')?.textContent,
      introPresent: !!document.querySelector('#intro')
    }));
    state.distinctSampledColors = colors.size;

    if (!state.hasCanvas || !state.hasWebGL) throw new Error('Exhibit did not create a WebGL canvas: ' + JSON.stringify(state));
    if (state.width < 640 || state.height < 400) throw new Error('WebGL canvas has invalid dimensions: ' + JSON.stringify(state));
    if (pageErrors.length) throw new Error('Browser page errors: ' + pageErrors.join(' | '));
    if (consoleErrors.length) throw new Error('Browser console errors: ' + consoleErrors.join(' | '));
    if (state.distinctSampledColors < 8) throw new Error('Rendered scene appears blank or flat: ' + JSON.stringify(state));
    if (!state.population || state.population === '—') throw new Error('Population HUD did not initialize: ' + JSON.stringify(state));
    if (!state.tick || state.tick === '—' || Number(state.tick.replaceAll(',', '')) < 1) throw new Error('Simulation tick did not advance: ' + JSON.stringify(state));
    console.log('Browser exhibit smoke test passed:', JSON.stringify(state));
  } finally {
    await browser.close();
  }
})().catch(error => {
  console.error(error);
  process.exit(1);
});
