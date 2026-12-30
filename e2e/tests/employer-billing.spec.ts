import { expect, test } from "@playwright/test";
import { seedEmployerContext } from "./support/session";

test("employer can retry checkout cancellation on mobile and desktop", async ({ page }) => {
  const organisationId = "00000000-0000-0000-0000-000000000001";
  const checkoutId = "00000000-0000-0000-0000-000000000100";
  const storageKey = "indiaworks_pending_checkout:" + organisationId;
  await seedEmployerContext(page);
  await page.addInitScript(
    ({ key, id }) => sessionStorage.setItem(key, id),
    { key: storageKey, id: checkoutId },
  );

  const queryResults: Record<string, object> = {
    GetPlans: { getPlans: [] },
    GetSubscription: { getSubscription: null },
    GetUsage: {
      getUsage: {
        freeCandidateUnlockLimit: 5,
        freeCandidateUnlockUsed: 1,
        freeCandidateUnlockRemaining: 4,
      },
    },
    GetBillingHistory: { getInvoices: [], getPaymentTransactions: [] },
    GetEntitlementBalances: { getEntitlementBalances: [] },
  };
  let cancellations = 0;
  await page.route("**/graphql", async (route) => {
    const { operationName, variables } = route.request().postDataJSON();
    if (operationName === "CancelCheckout") {
      expect(variables).toEqual({ organisationId, checkoutId });
      cancellations++;
      const cancelCheckout =
        cancellations === 1
          ? { success: false, errorCode: "CHECKOUT_CANCELLATION_UNCONFIRMED" }
          : { success: true, errorCode: null };
      return route.fulfill({ json: { data: { cancelCheckout } } });
    }
    const data = queryResults[operationName];
    if (data) return route.fulfill({ json: { data } });
    return route.fulfill({ status: 503 });
  });

  await page.setViewportSize({ width: 390, height: 844 });
  await page.goto("/employer/billing");
  await expect(page.getByRole("heading", { name: "Plans and billing" })).toBeVisible();
  await expect(page.getByText("4 free candidate unlocks remaining.")).toBeVisible();
  const cancel = page.getByRole("button", { name: "Cancel checkout", exact: true });
  const checkStatus = page.getByRole("button", { name: "Check payment status", exact: true });
  for (const button of [cancel, checkStatus]) {
    await expect(button).toBeVisible();
    const bounds = await button.boundingBox();
    expect(bounds?.x ?? -1).toBeGreaterThanOrEqual(0);
    expect((bounds?.x ?? 390) + (bounds?.width ?? 1)).toBeLessThanOrEqual(390);
  }

  await cancel.click();
  await expect(page.getByRole("alert").getByText(/Cancellation could not be confirmed/)).toBeVisible();
  expect(await page.evaluate((key) => sessionStorage.getItem(key), storageKey)).toBe(checkoutId);

  await page.setViewportSize({ width: 1200, height: 900 });
  await expect(cancel).toBeVisible();
  await expect(checkStatus).toBeVisible();
  await cancel.click();
  await expect(page.getByRole("heading", { name: "Checkout cancelled" })).toBeVisible();
  await expect(cancel).toHaveCount(0);
  expect(await page.evaluate((key) => sessionStorage.getItem(key), storageKey)).toBeNull();
  expect(cancellations).toBe(2);
});

test("employer can read paid plan allowances on mobile and desktop", async ({ page }) => {
  const organisationId = "00000000-0000-0000-0000-000000000001";
  await seedEmployerContext(page);
  const responses: Record<string, object> = {
    GetPlans: { getPlans: [] },
    GetSubscription: {
      getSubscription: {
        id: "billing-history-fixture",
        planId: "starter-fixture",
        planCode: "STARTER",
        planName: "Starter",
        status: "ACTIVE",
        currentPeriodStart: "2026-12-01T00:00:00Z",
        currentPeriodEnd: "2027-01-01T00:00:00Z",
        cancelAtPeriodEnd: false,
        createdAt: "2026-12-01T00:00:00Z",
      },
    },
    GetUsage: { getUsage: null },
    GetBillingHistory: { getInvoices: [], getPaymentTransactions: [] },
    GetEntitlementBalances: {
      getEntitlementBalances: [
        {
          entitlementDefinitionCode: "JOB_SLOTS",
          unit: "COUNT",
          cadence: "BILLING_PERIOD",
          allowance: 10,
          consumption: 3,
          available: 7,
        },
        {
          entitlementDefinitionCode: "CONTACT_REVEALS",
          unit: "CREDIT",
          cadence: "MONTHLY",
          allowance: null,
          consumption: 1.25,
          available: null,
        },
      ],
    },
  };
  await page.route("**/graphql", async (route) => {
    const { operationName, variables } = route.request().postDataJSON();
    if (operationName === "GetEntitlementBalances") expect(variables).toEqual({ organisationId });
    const data = responses[operationName];
    if (data) return route.fulfill({ json: { data } });
    return route.fulfill({ status: 503 });
  });

  await page.setViewportSize({ width: 390, height: 844 });
  await page.goto("/employer/billing");
  const allowances = page.getByRole("region", { name: "Paid plan allowances" });
  const jobSlots = allowances.getByRole("listitem").filter({ hasText: "Job slots" });
  for (const width of [390, 1200]) {
    await page.setViewportSize({ width, height: 900 });
    await expect(jobSlots.getByText("7", { exact: true })).toBeVisible();
    await expect(allowances.getByText("Allowance not specified.")).toBeVisible();
    const bounds = await jobSlots.boundingBox();
    expect(bounds?.x ?? -1).toBeGreaterThanOrEqual(0);
    expect((bounds?.x ?? width) + (bounds?.width ?? 1)).toBeLessThanOrEqual(width);
  }
});
