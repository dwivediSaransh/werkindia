const assert = require('node:assert/strict');
const path = require('node:path');
const { chromium } = require('../e2e/node_modules/@playwright/test');

module.exports = async function verifyEmployerJourney(options) {
  const browser = await chromium.launch({ headless: true });
  let page;
  let otpValue;
  try {
    const context = await browser.newContext({
      baseURL: options.baseURL, ignoreHTTPSErrors: true,
      httpCredentials: options.httpCredentials, viewport: { width: 1365, height: 900 },
    });
    page = await context.newPage();
    page.setDefaultTimeout(20000);
    await page.goto('/employer/otp-login', { waitUntil: 'networkidle' });
    await page.getByRole('button', { name: /Email/ }).click();
    await page.locator('#email').fill(options.identifier);
    const requested = page.waitForResponse(response => new URL(response.url()).pathname === '/api/auth/otp/request');
    await page.getByRole('button', { name: 'Send OTP', exact: true }).click();
    assert.equal((await requested).status(), 200, 'Browser OTP request failed.');
    otpValue = await options.readCode();
    await page.locator('#otp').fill(otpValue === '000000' ? '000001' : '000000');
    const rejectedCode = page.waitForResponse(response => new URL(response.url()).pathname === '/api/auth/otp/verify');
    await page.getByRole('button', { name: /Verify/ }).click();
    assert.equal((await rejectedCode).status(), 400);
    await page.locator('#otp').waitFor({ state: 'visible' });
    await page.getByRole('alert').filter({ hasText: /Invalid OTP/ }).waitFor();
    await page.locator('#otp').fill(otpValue);
    const verification = page.waitForResponse(response => new URL(response.url()).pathname === '/api/auth/otp/verify');
    await page.getByRole('button', { name: /Verify/ }).click();
    const verified = await verification;
    assert.equal(verified.status(), 200, 'Browser OTP verification failed.');
    const session = await verified.json();
    if (options.expectedNewAccount !== undefined) assert.equal(session.isNewAccount, options.expectedNewAccount);
    await page.waitForURL(url => url.pathname === '/employer');
    if (options.existingOnly) {
      await page.goto('/employer/organisation-setup', { waitUntil: 'networkidle' });
      await page.locator('.org-card').filter({ hasText: options.companyName }).first().click();
      await page.getByRole('button', { name: 'Continue with Selected', exact: true }).click();
      await page.waitForURL(url => url.pathname === '/employer');
      await page.goto('/employer/jobs', { waitUntil: 'networkidle' });
      await page.getByRole('heading', { name: options.jobTitle, exact: true }).waitFor();
      await page.locator('#employer-job-search').fill('no-matching-title');
      await page.getByRole('heading', { name: 'No jobs found', exact: true }).waitFor();
      await page.getByRole('button', { name: 'Clear filters', exact: true }).click();
      await page.getByRole('button', { name: 'Draft jobs filter', exact: true }).click();
      await page.waitForFunction(() => document.querySelector('[aria-label="Draft jobs filter"]')?.getAttribute('aria-pressed') === 'true');
      await page.getByRole('button', { name: 'View summary of ' + options.jobTitle, exact: true }).click();
      await page.getByText('This draft is saved and is not visible to candidates.', { exact: true }).waitFor();
      await page.reload({ waitUntil: 'networkidle' });
      await page.getByRole('heading', { name: options.jobTitle, exact: true }).waitFor();
      if (options.artifactDirectory) await page.screenshot({ path: path.join(options.artifactDirectory, 'job-list-desktop.png'), fullPage: true, animations: 'disabled' });
      await page.setViewportSize({ width: 390, height: 844 });
      assert.equal(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth), true);
      if (options.artifactDirectory) await page.screenshot({ path: path.join(options.artifactDirectory, 'job-list-mobile.png'), fullPage: true, animations: 'disabled' });
      await page.getByRole('navigation', { name: 'Employer navigation' }).getByRole('link', { name: 'Company profile', exact: true }).click();
      await page.getByText(options.companyName, { exact: true }).first().waitFor();
      await page.getByRole('button', { name: 'Sign out', exact: true }).click();
      await page.waitForURL(url => url.pathname === '/employer/otp-login');
      await page.goto('/employer/jobs', { waitUntil: 'networkidle' });
      assert.equal(new URL(page.url()).pathname, '/employer/otp-login');
      return { existingProfileVerified: true, draftVerified: true, filtersVerified: true, mobileVerified: true, signOutVerified: true };
    }
    await page.getByRole('button', { name: 'Set up organisation', exact: true }).click();
    await page.getByRole('button', { name: /Create New Organisation/ }).click();
    await page.locator('#legalName').fill('IndiaWorks ');
    await page.locator('#legalName').pressSequentially('UX');
    assert.equal(await page.locator('#legalName').inputValue(), 'IndiaWorks UX');
    await page.locator('#legalName').fill(options.companyName);
    await page.locator('#tradeName').fill(options.companyName);
    await page.getByRole('button', { name: 'Next: Company Details', exact: true }).click();
    await page.locator('#employeeBand').fill('1-10');
    await page.locator('#organisationType').fill('Staging test organisation');
    await page.getByRole('button', { name: 'Next: Confirm Role', exact: true }).click();
    await page.getByRole('button', { name: /Create Organisation & Assign Me as Owner/ }).click();
    await page.getByText('Organisation Created', { exact: true }).waitFor();
    await page.getByRole('button', { name: 'Continue to Dashboard', exact: true }).click();
    await page.getByRole('button', { name: 'Post a job', exact: true }).click();
    await page.getByTestId('next-step-btn').click();
    await page.getByRole('alert').filter({ hasText: /job title/ }).waitFor();
    await page.locator('#job-title').fill(options.jobTitle);
    await page.waitForFunction(() => document.querySelector('#job-role')?.options.length > 1);
    await page.locator('#job-role').selectOption({ index: 1 });
    await page.getByTestId('next-step-btn').click();
    await page.locator('#job-vacancies').fill('1.5');
    await page.getByTestId('next-step-btn').click();
    await page.getByRole('alert').filter({ hasText: /whole number/ }).waitFor();
    await page.locator('#job-vacancies').fill('1');
    await page.getByTestId('next-step-btn').click();
    await page.locator('#job-description').fill('Synthetic staging vacancy for testing account and job authoring. Keep this draft unpublished.');
    if (options.artifactDirectory) await page.screenshot({ path: path.join(options.artifactDirectory, 'job-form-desktop.png'), fullPage: true, animations: 'disabled' });
    await page.getByTestId('go-to-preview').click();
    await page.waitForFunction(() => document.querySelector('[aria-label="Job draft progress"]')?.getAttribute('aria-valuenow') === '100');
    const saved = page.waitForResponse(async response => {
      if (new URL(response.url()).pathname !== '/graphql') return false;
      return response.request().postData()?.includes('createJobDraft') ?? false;
    });
    await page.getByTestId('save-draft').click();
    assert.equal((await saved).status(), 200);
    await page.getByRole('heading', { name: 'Draft Saved', exact: true }).waitFor();
    const jobId = (await page.getByTestId('draft-id').innerText()).replace(/^Draft:\s*/, '');
    assert.match(jobId, /^[a-f\d-]{36}$/i, 'The UI must show a server-generated job ID.');
    await page.goto('/employer/jobs', { waitUntil: 'networkidle' });
    await page.getByRole('heading', { name: options.jobTitle, exact: true }).waitFor();
    await page.locator('#employer-job-search').fill('no-matching-title');
    await page.getByRole('heading', { name: 'No jobs found' }).waitFor();
    await page.getByRole('button', { name: 'Clear filters', exact: true }).click();
    await page.getByRole('button', { name: 'Draft jobs filter', exact: true }).click();
    await page.waitForFunction(() => document.querySelector('[aria-label="Draft jobs filter"]')?.getAttribute('aria-pressed') === 'true');
    await page.getByRole('button', { name: 'View summary of ' + options.jobTitle, exact: true }).click();
    await page.getByText('This draft is saved and is not visible to candidates.', { exact: true }).waitFor();
    await page.reload({ waitUntil: 'networkidle' });
    await page.getByRole('heading', { name: options.jobTitle, exact: true }).waitFor();
    if (options.verifyPublication) {
      await page.getByRole('button', { name: 'View summary of ' + options.jobTitle, exact: true }).click();
      await page.locator('[id="city-' + jobId + '"]').selectOption({index:1});
      await page.locator('[id="salary-min-' + jobId + '"]').fill('22000');
      await page.locator('[id="salary-max-' + jobId + '"]').fill('28000');
      await page.getByRole('button', { name: 'Activate free evaluation', exact: true }).click();
      await page.getByText('Free evaluation activated. Job-slot limits apply.', {exact:true}).waitFor();
      await page.getByRole('button', { name: 'Publish job', exact: true }).click();
      await page.getByRole('button', { name: 'All jobs filter', exact: true }).click();
      await page.locator('.job-card').filter({hasText:options.jobTitle}).locator('.badge-published').waitFor();
      await page.getByRole('button', { name: 'Sign out', exact: true }).click();
      await page.waitForURL(url=>url.pathname==='/employer/otp-login');
      await page.goto('/candidate/otp-login', {waitUntil:'networkidle'});
      await page.getByRole('button', {name:/Email/}).click();
      await page.locator('#email').fill(options.identifier);
      await page.getByRole('button',{name:'Send OTP',exact:true}).click();
      await page.locator('#otp').waitFor();
      otpValue=await options.readCode();
      await page.locator('#otp').fill(otpValue);
      await page.getByRole('button',{name:/Verify/}).click();
      await page.waitForURL(url=>url.pathname==='/candidate/jobs');
      await page.locator('#live-job-query').fill(options.jobTitle);
      await page.getByRole('button',{name:'Search jobs',exact:true}).click();
      await page.getByRole('heading',{name:options.jobTitle,exact:true}).waitFor();
      if (options.verifyApplication) {
        await page.getByRole('button',{name:'Apply to job',exact:true}).click();
        await page.getByRole('button',{name:'Submit application',exact:true}).click();
        await page.getByRole('alert').filter({hasText:/Enter your name/}).waitFor();
        await page.locator('[id="applicant-name-'+jobId+'"]').fill('Synthetic browser applicant');
        await page.getByRole('checkbox',{name:/I want to apply/}).check();
        await page.getByRole('button',{name:'Submit application',exact:true}).click();
        await page.getByRole('heading',{name:'Application submitted',exact:true}).waitFor();
      }
      await page.getByRole('button',{name:'View details',exact:true}).click();
      await page.getByRole('heading',{name:'About this role',exact:true}).waitFor();
      await page.reload({waitUntil:'networkidle'});
      await page.getByRole('heading',{name:options.jobTitle,exact:true}).waitFor();
      await page.setViewportSize({width:390,height:844});
      assert.equal(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),true);
      if(options.artifactDirectory) await page.screenshot({path:path.join(options.artifactDirectory,'published-candidate-job-mobile.png'),fullPage:true,animations:'disabled'});
      await page.getByRole('button',{name:'Sign out',exact:true}).click();
      await page.waitForURL(url=>url.pathname==='/candidate/otp-login');
      return {accountId:session.accountId,jobId,profilePersisted:true,jobPersistedAfterReload:true,publishedVisibleToCandidate:true};
    }
    await page.goto('/employer/organisation-setup', { waitUntil: 'networkidle' });
    await page.getByText(options.companyName, { exact: true }).first().waitFor();
    if (options.artifactDirectory) {
      await page.screenshot({ path: path.join(options.artifactDirectory, 'employer-profile-verified.png'), fullPage: true, animations: 'disabled' });
      await page.goto('/employer/jobs', { waitUntil: 'networkidle' });
      await page.screenshot({ path: path.join(options.artifactDirectory, 'job-draft-verified.png'), fullPage: true, animations: 'disabled' });
      await page.setViewportSize({ width: 390, height: 844 });
      assert.equal(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth), true, 'Mobile workspace must not overflow horizontally.');
      await page.screenshot({ path: path.join(options.artifactDirectory, 'job-list-mobile.png'), fullPage: true, animations: 'disabled' });
    }
    await page.getByRole('button', { name: 'Sign out', exact: true }).click();
    await page.waitForURL(url => url.pathname === '/employer/otp-login');
    await page.goto('/employer/jobs', { waitUntil: 'networkidle' });
    assert.equal(new URL(page.url()).pathname, '/employer/otp-login');
    return { accountId: session.accountId, jobId, profilePersisted: true, jobPersistedAfterReload: true };
  } catch (error) {
    if (page && new URL(page.url()).hostname === '127.0.0.1') {
      const codes = await page.locator('[data-testid="error-code"]').allTextContents();
      const state = await page.locator('h1, h2, h3, .error-message, .error-banner').allTextContents();
      console.error(JSON.stringify({ path: new URL(page.url()).pathname, codes, state }));
    }
    let message = error.message.split(options.identifier).join('[redacted account]');
    if (otpValue) message = message.split(otpValue).join('[redacted code]');
    throw new Error(message);
  } finally {
    await browser.close();
  }
};
