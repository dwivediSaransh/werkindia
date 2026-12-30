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
