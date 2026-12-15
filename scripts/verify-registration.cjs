// IW8-035 regression. Uses a disposable local SQL Server database and generated test identity.
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const crypto = require('node:crypto');
const { spawn, spawnSync } = require('node:child_process');
const { setTimeout } = require('node:timers/promises');
const assert = require('node:assert/strict');

const apiDirectory = path.resolve(process.argv[2] ?? '');
assert.ok(process.argv[2] && fs.existsSync(path.join(apiDirectory, 'IndiaWorks.Api.dll')), 'Pass the published API directory.');
const database = 'IndiaWorks_Registration_' + crypto.randomUUID().replaceAll('-', '');
const identifier = crypto.randomUUID() + '@example.invalid';
const delivery = fs.mkdtempSync(path.join(os.tmpdir(), 'indiaworks-registration-'));
const origin = 'http://127.0.0.1:15449';
const environment = {
  ...process.env,
  ASPNETCORE_ENVIRONMENT: 'Staging', DOTNET_ENVIRONMENT: 'Staging', ASPNETCORE_URLS: origin,
  ConnectionStrings__IndiaWorksDb: 'Server=lpc:localhost;Database=' + database + ';Integrated Security=True;TrustServerCertificate=True',
  IndiaWorks__Jwt__SigningKey: crypto.randomBytes(32).toString('base64'),
  IndiaWorks__StagingOtp__Directory: delivery,
  IndiaWorks__StagingOtp__RecipientSha256: crypto.createHash('sha256').update(identifier).digest('hex'),
};

function sql(query, inputFile) {
  const args = ['-S', 'lpc:localhost', '-E', '-C', '-I', '-b'];
  if (inputFile) args.push('-d', database, '-i', inputFile);
  else args.push('-Q', query);
  const result = spawnSync('sqlcmd', args, { encoding: 'utf8' });
  if(result.status!==0) console.error((result.stdout+'\n'+result.stderr).split(/\r?\n/).filter(line=>/^(Msg |Sqlcmd:|Invalid |Incorrect |Cannot |There is |Column names|The object)/.test(line)).join('\n'));
  assert.equal(result.status, 0, 'Disposable SQL operation failed.');
}

async function post(route, body, token) {
  const response = await fetch(origin + route, {
    method: 'POST', headers: { 'content-type': 'application/json', ...(token ? { 'X-IndiaWorks-Authorization': 'Bearer ' + token } : {}) },
    body: JSON.stringify(body), signal: AbortSignal.timeout(15000),
  });
  return { status: response.status, body: await response.json() };
}

async function graph(query, variables, token) {
  const result = await post('/graphql', { query, variables }, token);
  assert.ok(!result.body.errors?.length, 'GraphQL failed for ' + query.slice(0, 80) + ' with ' + JSON.stringify(result.body.errors?.map(error => error.extensions?.code)));
  return result.body.data;
}

function code() {
  const files = fs.readdirSync(delivery).filter(file => file.endsWith('.json'));
  assert.equal(files.length, 1, 'Exactly one private OTP delivery is expected.');
  return JSON.parse(fs.readFileSync(path.join(delivery, files[0]), 'utf8')).Code;
}

(async () => {
  let api;
  let diagnostics = '';
  try {
    sql('CREATE DATABASE [' + database + '];');
    sql(null, path.join(apiDirectory, '../migrations.sql'));
    if (process.env.INDIAWORKS_VERIFY_PUBLICATION === 'true') sql(null, path.join(apiDirectory, '../migrations.sql'));
    const seed = spawnSync('dotnet', ['IndiaWorks.Api.dll', '--IndiaWorks:SeedReferenceData=true'], { cwd: apiDirectory, env: environment, stdio: 'ignore', timeout: 60000 });
    assert.equal(seed.status, 0, 'Canonical taxonomy bootstrap failed.');
    const promotion = spawnSync('dotnet', ['IndiaWorks.Api.dll', '--IndiaWorks:SeedPromotionalPricing=true'], { cwd: apiDirectory, env: environment, stdio: 'ignore', timeout: 60000 });
    assert.equal(promotion.status, 0, 'Promotional pricing bootstrap failed.');
    const promotionRepeat = spawnSync('dotnet', ['IndiaWorks.Api.dll', '--IndiaWorks:SeedPromotionalPricing=true'], { cwd: apiDirectory, env: environment, stdio: 'ignore', timeout: 60000 });
    assert.equal(promotionRepeat.status, 0, 'Promotional pricing bootstrap must be repeatable.');
    api = spawn('dotnet', ['IndiaWorks.Api.dll'], { cwd: apiDirectory, env: environment, stdio: ['ignore', 'pipe', 'pipe'] });
    api.stdout.on('data', data => diagnostics += data);
    api.stderr.on('data', data => diagnostics += data);
    let ready;
    for (let attempt = 0; attempt < 60 && api.exitCode === null; attempt++) {
      ready = await fetch(origin + '/ready', { signal: AbortSignal.timeout(1000) }).catch(() => null);
      if (ready?.ok) break;
      await setTimeout(500);
    }
    assert.ok(ready?.ok, 'Local API did not become ready.');
    const clientId = crypto.randomUUID();
    const request = await post('/api/auth/otp/request', { accountId: clientId, normalizedIdentifier: identifier, purpose: 'Login', channel: 'Email' });
    assert.equal(request.status, 200, 'Registration request failed.');
    const challengeId = request.body.challengeId;
    const otp = code();
    const mismatch = await post('/api/auth/otp/verify', { challengeId, code: otp, normalizedIdentifier: 'different@example.invalid' });
    assert.equal(mismatch.body.code, 'OTP_INVALID');
    const invalid = await post('/api/auth/otp/verify', { challengeId, code: otp === '000000' ? '000001' : '000000', normalizedIdentifier: identifier });
    assert.equal(invalid.body.code, 'OTP_INVALID');
    const verified = await post('/api/auth/otp/verify', { challengeId, code: otp, normalizedIdentifier: identifier, persona: 'Employer' });
    assert.equal(verified.status, 200, 'Generated OTP verification failed.');
    assert.equal(verified.body.isNewAccount, true);
    assert.notEqual(verified.body.accountId, clientId);
    assert.ok(verified.body.sessionId && verified.body.refreshTokenHash);
    const token = verified.body.accessToken;
    const replay = await post('/api/auth/otp/verify', { challengeId, code: otp, normalizedIdentifier: identifier });
    assert.equal(replay.body.code, 'OTP_INVALID');
    const empty = await graph('{ myOrganisations { id } }', {}, token);
    assert.equal(empty.myOrganisations.length, 0);
    const organisation = await graph('mutation($input:CreateOrganisationInput!){createOrganisation(input:$input){isActive organisationId errorCode}}', {
      input: { creatorUserAccountId: verified.body.accountId, legalName: 'Registration smoke organisation' },
    }, token);
    assert.equal(organisation.createOrganisation.isActive, true);
    const organisations = await graph('{ myOrganisations { id legalName } roles(isActive:true){id canonicalName} }', {}, token);
    assert.equal(organisations.myOrganisations.length, 1);
    assert.ok(organisations.roles.length > 0);
    const input = {
      organisationId: organisation.createOrganisation.organisationId, callerUserAccountId: verified.body.accountId,
      title: 'Registration smoke draft', description: 'Synthetic draft for registration verification. Keep unpublished.',
      engagementMode: 'FullTime', vacancyCount: 1, roleId: organisations.roles[0].id,
    };
    const query = 'mutation($input:CreateJobDraftInput!){createJobDraft(input:$input){isSuccess jobPostingId errorCode}}';
    const denied = await post('/graphql', { query, variables: { input: { ...input, callerUserAccountId: crypto.randomUUID() } } }, token);
    assert.equal(denied.body.errors?.[0]?.extensions?.code, 'FORBIDDEN');
    const created = await graph(query, { input }, token);
    assert.equal(created.createJobDraft.isSuccess, true);
    const jobs = await graph('query($id:UUID!){myJobs(organisationId:$id){id title status}}', { id: input.organisationId }, token);
    assert.equal(jobs.myJobs[0].id, created.createJobDraft.jobPostingId);
    const jwtSegment=value=>Buffer.from(JSON.stringify(value)).toString('base64url');
    const foreignPayload=jwtSegment({sub:crypto.randomUUID().replaceAll('-',''),sid:crypto.randomUUID().replaceAll('-',''),persona:'Employer',iss:'IndiaWorks',aud:'IndiaWorks',exp:Math.floor(Date.now()/1000)+300});
    const foreignUnsigned=jwtSegment({alg:'HS256',typ:'JWT'})+'.'+foreignPayload;
    const foreignToken=foreignUnsigned+'.'+crypto.createHmac('sha256',Buffer.from(environment.IndiaWorks__Jwt__SigningKey,'base64')).update(foreignUnsigned).digest('base64url');
    let candidateToken;
    if (process.env.INDIAWORKS_VERIFY_APPLICATION_EMAIL === 'true') {
      const candidateRequest=await post('/api/auth/otp/request',{accountId:crypto.randomUUID(),normalizedIdentifier:identifier,purpose:'Login',channel:'Email'});
      assert.equal(candidateRequest.status,200);
      const candidateSession=await post('/api/auth/otp/verify',{challengeId:candidateRequest.body.challengeId,code:code(),normalizedIdentifier:identifier,persona:'Candidate'});
      assert.equal(candidateSession.status,200);candidateToken=candidateSession.body.accessToken;
    }
    if (process.env.INDIAWORKS_VERIFY_PUBLICATION === 'true') await require('./verify-publication.cjs')({graph,post,token,accountId:verified.body.accountId,organisationId:input.organisationId,jobId:created.createJobDraft.jobPostingId,candidateToken,foreignToken,sql:query=>sql('USE ['+database+']; '+query)});
    const again = await post('/api/auth/otp/request', { accountId: crypto.randomUUID(), normalizedIdentifier: identifier.toUpperCase(), purpose: 'Login', channel: 'Email' });
    assert.equal(again.status, 200);
    const relogin = await post('/api/auth/otp/verify', { challengeId: again.body.challengeId, code: code(), normalizedIdentifier: identifier, persona: 'Employer' });
    assert.equal(relogin.status, 200);
    assert.equal(relogin.body.accountId, verified.body.accountId);
    assert.equal(relogin.body.isNewAccount, false);
    if (process.argv[3]) {
      const { createServer, request: proxyRequest } = require('node:http');
      const { pathToFileURL } = require('node:url');
      process.env.NG_ALLOWED_HOSTS = '127.0.0.1,localhost';
      const { reqHandler } = await import(pathToFileURL(path.join(path.resolve(process.argv[3]), 'server/server.mjs')));
      const gateway = createServer((incoming, outgoing) => {
        if (incoming.url.startsWith('/graphql') || incoming.url.startsWith('/api/')) {
          const proxy = proxyRequest(origin + incoming.url, { method: incoming.method, headers: incoming.headers }, response => {
            outgoing.writeHead(response.statusCode, response.headers);
            response.pipe(outgoing);
          });
          proxy.on('error', () => {
            if (outgoing.destroyed || outgoing.writableEnded) return;
            if (!outgoing.headersSent) outgoing.writeHead(502);
            outgoing.end();
          });
          incoming.pipe(proxy);
        } else reqHandler(incoming, outgoing, () => { outgoing.writeHead(404); outgoing.end(); });
      });
      await new Promise(resolve => gateway.listen(15448, '127.0.0.1', resolve));
      try {
        const browser = await require('./registration-browser.cjs')({
          baseURL: 'http://127.0.0.1:15448', identifier, readCode: async () => code(),
          artifactDirectory: process.env.INDIAWORKS_UX_ARTIFACTS,
          verifyPublication: process.env.INDIAWORKS_VERIFY_PUBLICATION === 'true',
          verifyApplication: process.env.INDIAWORKS_VERIFY_APPLICATION_EMAIL === 'true',
          expectedNewAccount: false, companyName: 'Browser smoke organisation', jobTitle: 'Browser smoke draft',
        });
        assert.equal(browser.accountId, verified.body.accountId);
        console.log('PASS browser login, employer profile creation, job creation and persistence after reload.');
      } finally { await new Promise(resolve => gateway.close(resolve)); }
    }
    if (process.env.INDIAWORKS_VERIFY_ADMIN === 'true') {
      const attempted=await post('/api/auth/otp/request',{accountId:crypto.randomUUID(),normalizedIdentifier:identifier,purpose:'Login',channel:'Email'});
      assert.equal(attempted.status,200);
      const refused=await post('/api/auth/otp/verify',{challengeId:attempted.body.challengeId,code:code(),normalizedIdentifier:identifier,persona:'Admin'});
      assert.equal(refused.status,401);
      assert.equal(refused.body.code,'FORBIDDEN','An unprovisioned verified account cannot become Admin');
      assert.ok(!refused.body.accessToken);
      api.kill();await new Promise(resolve=>api.once('exit',resolve));
      environment.IndiaWorks__Security__PlatformAdminUserIds__0=verified.body.accountId;
      api=spawn('dotnet',['IndiaWorks.Api.dll'],{cwd:apiDirectory,env:environment,stdio:['ignore','pipe','pipe']});
      api.stdout.on('data',data=>diagnostics+=data);api.stderr.on('data',data=>diagnostics+=data);
      let adminReady=false;for(let index=0;index<120;index++){try{if((await fetch(origin+'/ready')).ok){adminReady=true;break}}catch{}await setTimeout(250)}
      assert.ok(adminReady,'Admin-configured API must become ready');
      const adminRequest=await post('/api/auth/otp/request',{accountId:crypto.randomUUID(),normalizedIdentifier:identifier,purpose:'Login',channel:'Email'});
      assert.equal(adminRequest.status,200);
      const admin=await post('/api/auth/otp/verify',{challengeId:adminRequest.body.challengeId,code:code(),normalizedIdentifier:identifier,persona:'Admin'});
      assert.equal(admin.status,200,'Provisioned account can sign in with verified OTP');
      const queue=await graph('{jobModerationQueue{totalCount}}',{},admin.body.accessToken);assert.equal(typeof queue.jobModerationQueue.totalCount,'number');
      const ordinary=await post('/graphql',{query:'{jobModerationQueue{totalCount}}'},token);
      assert.equal(ordinary.body.errors?.[0]?.extensions?.code,'FORBIDDEN','Even an allowlisted account needs its Admin session');
      sql("USE ["+database+"]; IF (SELECT COUNT(*) FROM AdminAuditEntries WHERE ActorUserAccountId='"+verified.body.accountId+"') < 3 THROW 51000,'Admin attempts and outcomes must persist',1;");
      console.log('PASS provisioned Admin OTP sign-in, denied self-provisioning, required Admin session and durable operation/denial audit evidence.');
    }
    console.log('PASS registration, identifier binding, wrong code, replay, session issuance, organisation profile, role bootstrap, job persistence, caller rejection and repeat login.');
  } catch (error) {
    const exceptionNames = [...new Set(diagnostics.match(/\b[A-Za-z.]+Exception:[^\r\n]*/g) ?? [])];
    console.error(exceptionNames.map(line => line.slice(0, 600)).join('\n'));
    throw error;
  } finally {
    if (api && api.exitCode === null) {
      api.kill();
      await new Promise(resolve => api.once('exit', resolve));
    }
    sql('IF DB_ID(N\'' + database + '\') IS NOT NULL BEGIN ALTER DATABASE [' + database + '] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [' + database + ']; END');
    for (const name of fs.readdirSync(delivery)) fs.unlinkSync(path.join(delivery, name));
    fs.rmdirSync(delivery);
  }
})().catch(error => { console.error(error.message); process.exitCode = 1; });
