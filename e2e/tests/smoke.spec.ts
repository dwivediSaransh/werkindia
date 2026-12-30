import { test, expect } from '@playwright/test';

/**
 * IndiaWorks E2E smoke foundation.
 *
 * This is the baseline E2E test that validates the test runner, baseURL wiring and
 * the application's public-rendering boundary. Feature-specific E2E tests are added by
 * their owning stories; this file only establishes conventions.
 */
test.describe('IndiaWorks E2E foundations', () => {
  test('application base page is reachable', async ({ page }) => {
    // Act
    await page.goto('/');

    // Anonymous visitors reach the candidate sign-in page after the route guard runs.
    await expect(page).toHaveURL(/\/candidate\/otp-login(?:[?#].*)?$/);
    await expect(page).toHaveTitle('Jobleu — Candidate OTP Login');
  });

  test('unknown route renders the not-found boundary', async ({ page }) => {
    // Act
    await page.goto('/this-route-does-not-exist-in-foundation');

    // Assert - a dedicated not-found page is shown instead of a raw client error
    const body = page.locator('body');
    await expect(body).toContainText(/not found/i);
  });
});
