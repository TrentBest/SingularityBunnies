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
    const nativeProofLinks = await page.evaluate(() => ({
      preview: document.querySelector('a[href="./native-visualize/visualizer-frame.html"]')?.textContent,
      submission: document.querySelector('a[href="./native-visualize/submission.json"]')?.getAttribute('download')
    }));
    if (!nativeProofLinks.preview?.includes('OPEN WORKSHOP WEBGPU PROOF') ||
        nativeProofLinks.submission !== 'bunnies-native-frame.json')
      throw new Error('Native Workshop proof is not discoverable from the field-station entrance: ' + JSON.stringify(nativeProofLinks));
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
      recorded: window.WorkshopPassport?.hasVisited('singularity-bunnies'),
      visitCount: window.WorkshopPassport?.getSnapshot()?.visits?.['singularity-bunnies']?.visitCount,
      returnVisitVisible: !document.querySelector('#returnVisitPanel')?.hidden
    }));
    if (!passportInitial.available || passportInitial.schema !== 1 || !passportInitial.enabled || !passportInitial.recorded ||
        passportInitial.visitCount !== 1 || passportInitial.returnVisitVisible)
      throw new Error('First visit did not retain baseline behavior or incorrectly exposed the return activity: ' + JSON.stringify(passportInitial));

    await page.reload({ waitUntil: 'networkidle' });
    await page.waitForSelector('#world canvas', { timeout: 15000 });
    const returnVisit = await page.evaluate(() => ({
      visitCount: window.WorkshopPassport?.getSnapshot()?.visits?.['singularity-bunnies']?.visitCount,
      visible: !document.querySelector('#returnVisitPanel')?.hidden
    }));
    if (returnVisit.visitCount !== 2 || !returnVisit.visible)
      throw new Error('Second visit did not reveal the optional Warren keepsake activity: ' + JSON.stringify(returnVisit));
    // Headless Chromium does not reliably grant real pointer lock. Keep the
    // browser event lifecycle under test, but inject the host-observed lock state
    // so this test does not pretend to prove a physical browser permission grant.
    await page.evaluate(() => {
      const canvas = document.querySelector('#world canvas');
      canvas.requestPointerLock = () => Promise.resolve();
      let target = null;
      Object.defineProperty(document, 'pointerLockElement', {
        configurable: true,
        get: () => target
      });
      window.setBunniesPointerLockForTest = locked => {
        target = locked ? canvas : null;
        document.dispatchEvent(new Event('pointerlockchange'));
      };
    });
    await page.locator('#enter').click();
    await page.waitForFunction(() => document.querySelector('#intro')?.classList.contains('hidden'), null, { timeout: 5000 });
    await page.locator('#returnVisitAction').click();
    const returnBoundary = await page.locator('#returnVisitStatus').textContent();
    if (!returnBoundary?.includes('cannot authorize') || !returnBoundary.includes('connected Workshop host'))
      throw new Error('Return activity overstated what the static Pages host can authorize: ' + returnBoundary);
    await page.evaluate(() => window.setBunniesPointerLockForTest(true));
    await page.waitForFunction(() => window.BunniesInputDiagnostics?.snapshot().pointerLocked, null, { timeout: 5000 });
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
    await page.evaluate(() => window.setBunniesPointerLockForTest(false));
    await page.waitForFunction(() => window.BunniesInputDiagnostics?.snapshot().lastInputReset === 'pointer-lock-lost', null, { timeout: 5000 });
    const afterPointerUnlock = await page.evaluate(() => window.BunniesInputDiagnostics?.snapshot());
    if (afterPointerUnlock?.heldKeys.length !== 0 || afterPointerUnlock.lastInputReset !== 'pointer-lock-lost' ||
        afterPointerUnlock.playerAxes?.forward !== 0 || afterPointerUnlock.playerAxes?.strafe !== 0 ||
        afterPointerUnlock.lastSemanticIntent !== 'bunnies.navigation.move')
      throw new Error('Pointer-lock loss did not clear held movement through the semantic host boundary: ' + JSON.stringify(afterPointerUnlock));
    await page.keyboard.up('KeyW');

    await page.evaluate(() => window.setBunniesPointerLockForTest(true));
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

    // The test replaced pointerLockElement with a synthetic host-observed state.
    // Release that same state through the test hook; the browser's native
    // exitPointerLock() cannot clear the injected getter.
    await page.evaluate(() => window.setBunniesPointerLockForTest(false));
    await page.waitForFunction(() => document.pointerLockElement === null, null, { timeout: 5000 });
    await page.locator('#journeyToggle').click();
    if (!(await page.locator('#journeyPanel').isVisible()))
      throw new Error('Workshop journey disclosure panel did not open');
    await page.locator('#journeyPause').click();
    const pausedPassport = await page.evaluate(() => ({
      enabled: window.WorkshopPassport.getSnapshot().enabled,
      recorded: window.WorkshopPassport.hasVisited('singularity-bunnies'),
      visits: Object.keys(window.WorkshopPassport.getSnapshot().visits),
      returnVisitVisible: !document.querySelector('#returnVisitPanel').hidden
    }));
    if (pausedPassport.enabled || pausedPassport.recorded || pausedPassport.visits.length !== 0 || pausedPassport.returnVisitVisible)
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
    // Read the simulation's authoritative snapshot, not the HUD text: the
    // HUD is intentionally throttled and may publish its last pre-pause tick
    // for several animation frames after the simulation has already stopped.
    await page.evaluate(() => new Promise(resolve =>
      requestAnimationFrame(() => requestAnimationFrame(resolve))));
    const pausedBaseline = await page.evaluate(() => window.BunniesSimulation?.getSnapshot());
    if (!pausedBaseline?.paused)
      throw new Error('Simulation snapshot did not report the globally paused state: ' + JSON.stringify(pausedBaseline));
    await page.waitForTimeout(650);
    const pausedSnapshot = await page.evaluate(() => window.BunniesSimulation?.getSnapshot());
    if (!pausedSnapshot?.paused || pausedSnapshot.tick !== pausedBaseline.tick)
      throw new Error('Simulation tick advanced while globally paused: ' +
        pausedBaseline?.tick + ' -> ' + pausedSnapshot?.tick);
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
    try {
      await page.waitForFunction(() => document.querySelector('#pop')?.textContent === '36' && document.querySelector('#populationAction')?.textContent === 'RUN STRESS TEST', null, { timeout: 30000 });
    } catch {
      const diagnostics = await page.evaluate(() => ({
        population: document.querySelector('#pop')?.textContent,
        action: document.querySelector('#populationAction')?.textContent,
        tick: document.querySelector('#tick')?.textContent,
        births: document.querySelector('#births')?.textContent,
        deaths: document.querySelector('#stationDeaths')?.textContent,
        simulation: window.BunniesSimulation?.getSnapshot()
      }));
      throw new Error('Eagle restoration did not return to the initial population; diagnostics: ' + JSON.stringify(diagnostics));
    }
    const restoredState = await page.evaluate(() => ({
      population: document.querySelector('#pop')?.textContent,
      action: document.querySelector('#populationAction')?.textContent
    }));
    if (restoredState.population !== '36' || restoredState.action !== 'RUN STRESS TEST')
      throw new Error('Eagle restoration did not return to the initial population: ' + JSON.stringify(restoredState));

    // Exercise the same semantic boundary on a coarse-pointer mobile viewport.
    const mobilePage = await browser.newPage({
      viewport: { width: 390, height: 844 },
      isMobile: true,
      hasTouch: true
    });
    const mobileErrors = [];
    mobilePage.on('pageerror', error => mobileErrors.push(error.message));
    await mobilePage.goto('http://127.0.0.1:4173/', { waitUntil: 'networkidle', timeout: 45000 });
    try {
      await mobilePage.waitForFunction(() => {
        const canvas = document.querySelector('#world canvas');
        if (!canvas) return false;
        const rect = canvas.getBoundingClientRect();
        const style = getComputedStyle(canvas);
        return rect.width > 0 && rect.height > 0 &&
          style.display !== 'none' && style.visibility !== 'hidden' &&
          Number(style.opacity) > 0 &&
          canvas.checkVisibility({ checkOpacity: true, checkVisibilityCSS: true });
      }, null, { polling: 100, timeout: 15000 });
    } catch (error) {
      const diagnostics = await mobilePage.evaluate(() => ({
        readyState: document.readyState,
        worldRect: (() => {
          const rect = document.querySelector('#world')?.getBoundingClientRect();
          return rect ? { x: rect.x, y: rect.y, width: rect.width, height: rect.height } : null;
        })(),
        worldChildren: [...(document.querySelector('#world')?.children ?? [])].map(node => {
          const rect = node.getBoundingClientRect();
          const style = getComputedStyle(node);
          return {
            tag: node.tagName,
            className: node.className,
            width: node.width,
            height: node.height,
            clientWidth: node.clientWidth,
            clientHeight: node.clientHeight,
            rect: { x: rect.x, y: rect.y, width: rect.width, height: rect.height },
            display: style.display,
            visibility: style.visibility,
            opacity: style.opacity,
            position: style.position,
            offsetParent: node.offsetParent?.id ?? node.offsetParent?.tagName ?? null,
            connected: node.isConnected,
            checkVisibility: node.checkVisibility?.({ checkOpacity: true, checkVisibilityCSS: true }) ?? null,
            ancestorVisibility: (() => {
              const chain = [];
              for (let current = node; current; current = current.parentElement) {
                const ancestorStyle = getComputedStyle(current);
                const ancestorRect = current.getBoundingClientRect();
                chain.push({
                  tag: current.tagName,
                  id: current.id,
                  display: ancestorStyle.display,
                  visibility: ancestorStyle.visibility,
                  opacity: ancestorStyle.opacity,
                  rect: { width: ancestorRect.width, height: ancestorRect.height }
                });
              }
              return chain;
            })()
          };
        }),
        touchControlsDisplay: getComputedStyle(document.querySelector('#touchControls')).display,
        inputDiagnosticsAvailable: !!window.BunniesInputDiagnostics,
        inputDiagnostics: window.BunniesInputDiagnostics?.snapshot(),
        moduleScripts: [...document.querySelectorAll('script[type="module"]')].map(node => node.src || 'inline')
      }));
      throw new Error('Mobile field-station renderer/input bootstrap did not expose its canvas; ' +
        JSON.stringify({ diagnostics, pageErrors: mobileErrors, waitError: error.message }));
    }
    const mobileReady = await mobilePage.evaluate(() => ({
      touchDevice: window.BunniesInputDiagnostics?.snapshot().touchDevice,
      controlsVisible: getComputedStyle(document.querySelector('#touchControls')).display !== 'none'
    }));
    if (!mobileReady.touchDevice || !mobileReady.controlsVisible)
      throw new Error('Mobile touch controls were not enabled for a coarse-pointer visitor: ' + JSON.stringify(mobileReady));
    await mobilePage.locator('#enter').click();
    const moveBox = await mobilePage.locator('#movePad').boundingBox();
    await mobilePage.locator('#movePad').dispatchEvent('pointerdown', {
      pointerId: 71, pointerType: 'touch', isPrimary: true,
      clientX: moveBox.x + moveBox.width / 2, clientY: moveBox.y + moveBox.height / 2
    });
    await mobilePage.locator('#movePad').dispatchEvent('pointermove', {
      pointerId: 71, pointerType: 'touch', isPrimary: true,
      clientX: moveBox.x + moveBox.width / 2 + 30, clientY: moveBox.y + moveBox.height / 2 - 30
    });
    const mobileMove = await mobilePage.evaluate(() => window.BunniesInputDiagnostics.snapshot());
    if (mobileMove.lastSemanticIntent !== 'bunnies.navigation.move' ||
        mobileMove.lastSemanticSource !== 'touch' ||
        mobileMove.playerAxes.forward <= 0 || mobileMove.playerAxes.strafe <= 0)
      throw new Error('Touch joystick did not publish semantic movement: ' + JSON.stringify(mobileMove));
    await mobilePage.locator('#movePad').dispatchEvent('pointerup', {
      pointerId: 71, pointerType: 'touch', isPrimary: true
    });
    const mobileReleased = await mobilePage.evaluate(() => window.BunniesInputDiagnostics.snapshot());
    if (mobileReleased.playerAxes.forward !== 0 || mobileReleased.playerAxes.strafe !== 0)
      throw new Error('Touch joystick release did not clear movement axes: ' + JSON.stringify(mobileReleased));
    const lookBox = await mobilePage.locator('#lookPad').boundingBox();
    await mobilePage.locator('#lookPad').dispatchEvent('pointerdown', {
      pointerId: 72, pointerType: 'touch', isPrimary: true,
      clientX: lookBox.x + 20, clientY: lookBox.y + 20
    });
    await mobilePage.locator('#lookPad').dispatchEvent('pointermove', {
      pointerId: 72, pointerType: 'touch', isPrimary: true,
      clientX: lookBox.x + 50, clientY: lookBox.y + 35
    });
    const mobileLook = await mobilePage.evaluate(() => window.BunniesInputDiagnostics.snapshot());
    if (mobileLook.lastSemanticIntent !== 'bunnies.navigation.look' ||
        mobileLook.lastSemanticSource !== 'touch' || mobileLook.yaw === 0 || mobileLook.pitch === 0)
      throw new Error('Touch look did not publish an independent semantic look intent: ' + JSON.stringify(mobileLook));
    await mobilePage.locator('#touchSprint').dispatchEvent('pointerdown', {
      pointerId: 73, pointerType: 'touch', isPrimary: true
    });
    const sprintHeld = await mobilePage.evaluate(() => window.BunniesInputDiagnostics.snapshot());
    if (!sprintHeld.playerAxes.sprint)
      throw new Error('Touch sprint did not enter the held state: ' + JSON.stringify(sprintHeld));
    await mobilePage.locator('#touchSprint').dispatchEvent('pointerup', {
      pointerId: 73, pointerType: 'touch', isPrimary: true
    });
    const sprintReleased = await mobilePage.evaluate(() => window.BunniesInputDiagnostics.snapshot());
    if (sprintReleased.playerAxes.sprint)
      throw new Error('Touch sprint did not release cleanly: ' + JSON.stringify(sprintReleased));
    if (mobileErrors.length) throw new Error('Mobile browser page errors: ' + mobileErrors.join(' | '));
    await mobilePage.close();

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
