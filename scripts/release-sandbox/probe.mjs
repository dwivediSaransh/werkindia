import assert from 'node:assert/strict';
import { setTimeout as delay } from 'node:timers/promises';

const origin = 'http://gateway';
const request = (path, options) =>
  fetch(origin + path, { signal: AbortSignal.timeout(5000), ...options });

let ready = false;
for (let attempt = 0; attempt < 30 && !ready; attempt++) {
  try {
    const response = await request('/health/ready');
    ready = response.ok && (await response.json()).status === 'ready';
  } catch {
    ready = false;
  }
  if (!ready) await delay(2000);
}
assert.ok(ready, 'Packaged API did not report SQL-backed readiness.');
assert.ok((await request('/health')).ok, 'Packaged API liveness failed.');

const page = await request('/privacy');
assert.ok(page.ok, 'Packaged frontend did not serve the privacy route.');
const html = await page.text();
assert.match(html, /<h1[^>]*>\s*Privacy Policy\b/i, 'Expected server-rendered privacy content.');
const scriptPath = html.match(/<script[^>]+src="((?:\.\/|\/)?main-[\w-]+\.js)"/i)?.[1];
assert.ok(scriptPath, 'The rendered HTML did not reference the packaged application script.');
assert.ok((await request('/' + scriptPath.replace(/^\.?\//, ''))).ok, 'Packaged browser asset unavailable.');

const graph = async (query) => {
  const response = await request('/graphql', {
    method: 'POST',
    headers: { 'content-type': 'application/json' },
    body: JSON.stringify({ query }),
  });
  assert.ok(response.ok, 'Same-origin GraphQL transport failed.');
  return response.json();
};
const taxonomy = await graph('{ nationalOccupations(search:"8322.0101", limit:1) { items { code } } }');
assert.equal(taxonomy.data?.nationalOccupations?.items?.[0]?.code, '8322.0101');
const protectedDrafts = await graph('{ myOrganisations { id } }');
assert.ok(protectedDrafts.errors?.length && !protectedDrafts.data?.myOrganisations,
  'An anonymous request reached the employer organisation data.');
console.log('Sandbox runtime passed SQL readiness, rendered HTML, browser asset, GraphQL, and anonymous authorization.');
