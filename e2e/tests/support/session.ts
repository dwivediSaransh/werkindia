import { expect, type Page } from "@playwright/test";

const ORG_ID = "00000000-0000-0000-0000-000000000001";
const EMPLOYER_ID = "00000000-0000-0000-0000-000000000099";

export async function seedEmployerContext(
  page: Page,
  userId = EMPLOYER_ID,
  authenticated = true,
) {
  await page.addInitScript(
    ({ userId, orgId, authenticated }) => {
      localStorage.setItem(
        "indiaworks_session",
        JSON.stringify({
          organisationId: orgId,
          userId,
          persona: "Employer",
        }),
      );
      if (authenticated) {
        sessionStorage.setItem(
          "indiaworks_auth",
          JSON.stringify({
            userId,
            persona: "Employer",
            accessToken: "browser-fixture-session",
            refreshTokenHash: null,
            deviceId: null,
            sessionId: null,
            expiresOn: new Date(Date.now() + 30 * 60_000).toISOString(),
          }),
        );
      }
    },
    { userId, orgId: ORG_ID, authenticated },
  );
}

export async function signInUsingEmailFixture(
  page: Page,
  persona: "candidate" | "employer",
) {
  await page.route("**/api/auth/otp/firebase/config", (route) =>
    route.fulfill({ json: { enabled: false } }),
  );
  await page.goto(`/${persona}/otp-login`);
  await page.getByRole("button", { name: /Email/ }).click();
  await page.getByLabel("Email Address").fill("operator@example.invalid");
  await page.getByRole("button", { name: "Send OTP" }).click();
  await page.getByLabel("Enter OTP").fill("123456");
  await page.getByRole("button", { name: "Verify & Login" }).click();
  await expect(page).toHaveURL(
    persona === "candidate" ? /\/candidate\/jobs$/ : /\/employer$/,
  );
}
