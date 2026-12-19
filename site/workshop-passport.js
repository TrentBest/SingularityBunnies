/* Workshop Visitor Passport v1 — same-origin, browser-local journey memory.
 * No account identifier, network request, fingerprint, or remote telemetry.
 * Workshop Pages under trentbest.github.io share this origin's localStorage.
 */
(() => {
  "use strict";
  const KEY = "singularity.workshop.visitor-passport.v1";
  const SCHEMA = 1;
  const EXPERIENCE_ID = /^[a-z0-9][a-z0-9._-]{0,63}$/;

  function fresh() {
    return { schema: SCHEMA, enabled: true, visits: {} };
  }

  function read() {
    try {
      const value = JSON.parse(localStorage.getItem(KEY) || "null");
      if (!value || value.schema !== SCHEMA || typeof value.visits !== "object" || value.visits === null || Array.isArray(value.visits)) return fresh();
      return { schema: SCHEMA, enabled: value.enabled !== false, visits: value.visits };
    } catch {
      return fresh();
    }
  }

  function write(value) {
    try {
      localStorage.setItem(KEY, JSON.stringify(value));
      return true;
    } catch {
      return false;
    }
  }

  function recordVisit(experienceId) {
    if (typeof experienceId !== "string" || !EXPERIENCE_ID.test(experienceId)) return false;
    const state = read();
    if (!state.enabled) return false;
    const now = new Date().toISOString();
    const previous = state.visits[experienceId];
    state.visits[experienceId] = {
      firstVisitedAt: previous?.firstVisitedAt || now,
      lastVisitedAt: now,
      visitCount: Math.min(1000000, Number.isSafeInteger(previous?.visitCount) ? previous.visitCount + 1 : 1)
    };
    return write(state);
  }

  function hasVisited(experienceId) {
    const state = read();
    return state.enabled && Object.prototype.hasOwnProperty.call(state.visits, experienceId);
  }

  function getSnapshot() {
    const state = read();
    return JSON.parse(JSON.stringify(state));
  }

  function setEnabled(enabled, clearWhenPausing = true) {
    const state = read();
    state.enabled = enabled === true;
    if (!state.enabled && clearWhenPausing) state.visits = {};
    return write(state);
  }

  function clear() {
    return write(fresh());
  }

  window.WorkshopPassport = Object.freeze({
    schema: SCHEMA,
    key: KEY,
    recordVisit,
    hasVisited,
    getSnapshot,
    setEnabled,
    clear
  });
})();
