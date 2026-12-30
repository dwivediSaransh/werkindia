import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
import { readdir, readFile } from 'node:fs/promises';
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

async function post(path, body, token) {
  const response = await request(path, {
    method: 'POST',
    headers: { 'content-type': 'application/json', ...(token && { authorization: 'Bearer ' + token }) },
    body: JSON.stringify(body),
  });
  return response.json();
}

const graph = (query, variables, token) => post('/graphql', { query, variables }, token);
const taxonomy = await graph('{ nationalOccupations(search:"8322.0101", limit:1) { items { code } } }');
assert.equal(taxonomy.data?.nationalOccupations?.items?.[0]?.code, '8322.0101');
const protectedDrafts = await graph('{ myOrganisations { id } }');
assert.ok(protectedDrafts.errors?.length && !protectedDrafts.data?.myOrganisations,
  'An anonymous request reached the employer organisation data.');

async function signIn(persona) {
  const filesBefore = new Set(await readdir('/outbox'));
  const normalizedIdentifier = persona.toLowerCase() + '@jobleu.example.invalid';
  const challenge = await post('/api/auth/otp/request', {
    accountId: randomUUID(), normalizedIdentifier, purpose: 'Login', channel: 'Email',
  });
  assert.ok(challenge.challengeId, 'Sandbox OTP request failed for ' + persona);
  const deliveries = (await readdir('/outbox')).filter((name) => name.endsWith('.json') && !filesBefore.has(name));
  assert.equal(deliveries.length, 1, 'Expected one private test OTP delivery.');
  const { Code: code } = JSON.parse(await readFile('/outbox/' + deliveries[0], 'utf8'));
  const session = await post('/api/auth/otp/verify', {
    challengeId: challenge.challengeId, code, normalizedIdentifier, persona,
  });
  assert.ok(session.accessToken && session.accountId, 'Sandbox session creation failed for ' + persona);
  return session;
}

const candidate = await signIn('Candidate');
const employer = await signIn('Employer');
const org = await graph(
  'mutation($input:CreateOrganisationInput!){createOrganisation(input:$input){isActive organisationId}}',
  { input: { creatorUserAccountId: employer.accountId, legalName: 'Jobleu sandbox employer' } },
  employer.accessToken,
);
const organisationId = org.data?.createOrganisation?.organisationId;
assert.ok(organisationId && org.data.createOrganisation.isActive, 'Sandbox employer setup failed.');
const roles = await graph('{ roles(search:"private-chauffeur",isActive:true){id} }');
const roleId = roles.data?.roles?.[0]?.id;
assert.ok(roleId, 'The sandbox did not bootstrap the chauffeur role.');
const draft = await graph(
  'mutation($input:CreateJobDraftInput!){createJobDraft(input:$input){isSuccess jobPostingId}}',
  { input: {
    organisationId, callerUserAccountId: employer.accountId, roleId, engagementMode: 'FullTime', vacancyCount: 1,
    title: 'Sandbox chauffeur draft', description: 'Synthetic unpublished draft for release rehearsal.',
  } },
  employer.accessToken,
);
const jobPostingId = draft.data?.createJobDraft?.jobPostingId;
assert.ok(draft.data?.createJobDraft?.isSuccess && jobPostingId, 'Sandbox employer draft was not persisted.');
const listDrafts = 'query($id:UUID!){myJobs(organisationId:$id){id}}';
const employerJobs = await graph(listDrafts, { id: organisationId }, employer.accessToken);
assert.ok(employerJobs.data?.myJobs?.some((job) => job.id === jobPostingId), 'The saved draft was not read back.');
const candidateJobs = await graph(listDrafts, { id: organisationId }, candidate.accessToken);
assert.ok(candidateJobs.errors?.length && !candidateJobs.data?.myJobs,
  'A candidate could read another account’s employer drafts.');
console.log('Sandbox runtime passed SQL readiness, rendered HTML, auth, draft persistence and tenant isolation.');
