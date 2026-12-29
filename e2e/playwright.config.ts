import { defineConfig, devices } from '@playwright/test';

const baseURL = process.env.INDIAWORKS_E2E_BASE_URL ?? 'http://127.0.0.1:18473';
const localFixture = !process.env.INDIAWORKS_E2E_BASE_URL;

export default defineConfig({
  testDir: './tests',
  webServer: localFixture ? {
    command: 'node serve-browser-fixture.mjs',
    url: baseURL,
    env: { FIREBASE_PHONE_AUTH_ENABLED: 'false' },
  } : undefined,
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 2 : 0,
  workers: process.env.CI ? 1 : undefined,
  reporter: 'html',
  use: {
    baseURL,
    trace: 'on-first-retry',
    screenshot: 'only-on-failure',
    video: 'retain-on-failure',
  },
  projects: [
    {
      name: 'chromium',
      use: { ...devices['Desktop Chrome'] },
    },
    {
      name: 'firefox',
      use: { ...devices['Desktop Firefox'] },
    },
    {
      name: 'webkit',
      use: { ...devices['Desktop Safari'] },
    },
  ],
  globalSetup: undefined,
  globalTeardown: undefined,
});
