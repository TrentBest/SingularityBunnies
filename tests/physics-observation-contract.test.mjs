import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";

const path = process.argv[2] ?? "site/native-visualize/physics-observation.json";
const record = JSON.parse(await readFile(path, "utf8"));

assert.equal(record.schemaVersion, "1");
assert.equal(record.status, "computed-from-physics-model");
assert.equal(record.modelId, "physics.radiation.gray-surface-absorption.v1");
assert.match(record.sourceRevision, /^[0-9a-f]{40}$/);
assert.equal(record.units.irradiance, "W/m^2");
assert.equal(record.units.power, "W");
assert.equal(record.inputs.material.absorptance.status, "Known");
assert.equal(record.inputs.material.absorptance.provenance.evidenceClass, "Illustrative");
assert.equal(record.inputs.source.provenance.evidenceClass, "Illustrative");
assert.equal(record.observation.incidentPowerWatts, 1275);
assert.ok(Math.abs(record.observation.minimumAbsorbedPowerWatts - 306) <= 1e-12);
assert.ok(Math.abs(record.observation.maximumAbsorbedPowerWatts - 357) <= 1e-12);
assert.ok(record.limitations.some(value => value.includes("already resolved")));
assert.ok(record.limitations.some(value => value.includes("No source geometry")));
assert.ok(record.limitations.some(value => value.includes("No thermal state")));
console.log("PASS: Bunnies consumes the exact Physics-generated gray absorption observation and preserves its evidence limits.");
