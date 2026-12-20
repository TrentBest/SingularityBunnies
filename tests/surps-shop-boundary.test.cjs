const fs = require('node:fs');
const assert = require('node:assert/strict');
const { spawnSync } = require('node:child_process');
const path = require('node:path');

const repositoryRoot = path.resolve(__dirname, '..');
const html = fs.readFileSync(path.join(repositoryRoot, 'site', 'index.html'), 'utf8');
const moduleScript = html.match(/<script type="module">([\s\S]*?)<\/script>/);
assert.ok(moduleScript, 'the habitat exhibit must have its module script');

const syntax = spawnSync(process.execPath, ['--check', '--input-type=module'], {
  input: moduleScript[1],
  encoding: 'utf8'
});
assert.equal(syntax.status, 0, `habitat module syntax must parse: ${syntax.stderr}`);

assert.match(html, /id="surpsBoundary"[^>]*role="dialog"/, 'the external destination prompt must be an accessible dialog');
assert.match(html, /SURPS Shop is hosted on the Singularity Universal Roleplaying System's pages\. Do you wish to leave this page\?/, 'the visitor must be told which site they are leaving');
assert.match(html, /id="cancelSurps"[^>]*>Stay with the rabbits</, 'the visitor must be able to decline');
assert.match(html, /id="confirmSurps"[^>]*>Yes — enter SURPS Shop</, 'the visitor must explicitly accept');
assert.match(html, /const surpsShop=new THREE\.Group\(\)/, 'the SURPS Shop must be a distinct habitat building');
assert.match(html, /function nearShop\(\)/, 'the shop must have an approach interaction boundary');
assert.match(html, /if\(nearShop\(\)\)\{askToEnterSurps\(\);return\}/, 'interaction must request consent at the shop');
assert.ok(html.includes("$('cancelSurps').onclick=closeSurpsBoundary"), 'declining must remain in the habitat');

const confirmAt = html.indexOf("$('confirmSurps').onclick=");
const animateDoorAt = html.indexOf('shopLeftDoor.rotation.y=-.95*eased', confirmAt);
const navigateAt = html.indexOf("window.location.assign('https://trentbest.github.io/TheSingularityWorkshop.SingularityUniversalRoleplayingSystem/')", confirmAt);
assert.ok(confirmAt >= 0 && animateDoorAt > confirmAt && navigateAt > animateDoorAt,
  'only confirmed entry may animate the doors and then navigate to SURPS');

console.log('SURPS Shop boundary contract passed: accessible disclosure, decline path, explicit acceptance, door animation, and destination URL.');
