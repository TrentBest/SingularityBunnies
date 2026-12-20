const panel = document.querySelector("#physics-observation");
const status = document.querySelector("#physics-observation-status");

async function loadPhysicsObservation() {
  if (!panel || !status) throw new Error("Physics observation panel is missing.");
  const response = await fetch("./physics-observation.json", { cache: "no-store" });
  if (!response.ok) throw new Error(`Physics observation request failed: HTTP ${response.status}`);
  const record = await response.json();

  if (record.schemaVersion !== "1" ||
      record.status !== "computed-from-physics-model" ||
      record.modelId !== "physics.radiation.gray-surface-absorption.v1" ||
      record.units?.irradiance !== "W/m^2" ||
      record.units?.power !== "W" ||
      record.inputs?.material?.absorptance?.status !== "Known" ||
      record.inputs?.material?.absorptance?.provenance?.evidenceClass !== "Illustrative") {
    throw new Error("Physics observation does not satisfy the declared gray-absorption contract.");
  }

  const values = {
    "physics-source-revision": record.sourceRevision,
    "physics-source-id": record.inputs.source.id,
    "physics-irradiance": `${record.inputs.incidentIrradianceWattsPerSquareMeter} W/m²`,
    "physics-absorptance": `${record.inputs.material.absorptance.minimum}–${record.inputs.material.absorptance.maximum}`,
    "physics-absorbed-power": `${Math.round(record.observation.minimumAbsorbedPowerWatts)}–${Math.round(record.observation.maximumAbsorbedPowerWatts)} W`,
    "physics-model": record.modelId
  };
  for (const [id, value] of Object.entries(values)) {
    const target = document.getElementById(id);
    if (target) target.textContent = String(value);
  }

  status.textContent = "Loaded from the Physics-generated observation; illustrative inputs, not measured material data.";
  panel.dataset.state = "loaded";
}

loadPhysicsObservation().catch(error => {
  if (status) status.textContent = `Physics observation unavailable: ${error.message}`;
  if (panel) panel.dataset.state = "error";
});
