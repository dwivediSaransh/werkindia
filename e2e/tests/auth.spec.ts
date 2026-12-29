import { test, expect, type Page } from "@playwright/test";

const mobileConfig = {
  enabled: true, projectId: "browser-fixture", apiKey: "browser-fixture-public-key",
  authDomain: "browser-fixture.firebaseapp.com", appId: "browser-fixture-app",
};

async function configureMobile(page: Page) {
  await page.route("**/api/auth/otp/firebase/config", (route) =>
    route.fulfill({ json: mobileConfig }),
  );
}

test.describe("IndiaWorks Authentication Flows", () => {
  for (const [persona, path] of [["candidate", "/candidate/jobs"], ["employer", "/employer"]]) {
    test(`redirects an unauthenticated ${persona} and preserves the return URL`, async ({ page }) => {
      await page.goto(path);
      await expect(page).toHaveURL(new RegExp(`/${persona}/otp-login\\?returnUrl=`));
      await expect(page.getByRole("heading", { level: 1 })).toContainText(new RegExp(`${persona} Login`, "i"));
    });
  }

  test("candidate consents to mobile verification and exchanges the confirmed provider identity", async ({ page }) => {
    // All provider replies stay in the browser fixture. No SMS or provider account is used.
    await configureMobile(page);
    const projectHost = new URL(String(test.info().project.use.baseURL)).hostname;
    expect(["localhost", "127.0.0.1"]).toContain(projectHost);
    await page.addInitScript(() => {
      Object.defineProperty(window, "grecaptcha", {
        value: { render: () => 1, getResponse: () => "fixture-recaptcha", reset: () => {} },
      });
    });
    const subject = "fixture-firebase-user";
    const exp = Math.floor(Date.now() / 1000) + 3600;
    const token = [
      Buffer.from(JSON.stringify({ alg: "none" })).toString("base64url"),
      Buffer.from(JSON.stringify({ sub: subject, auth_time: exp - 3600, iat: exp - 3600, exp })).toString("base64url"),
      "fixture",
    ].join(".");
    let sends = 0;
    let exchanges = 0;
    await page.route(/https:\/\/(identitytoolkit|securetoken)\.googleapis\.com\//, async (route) => {
      const path = new URL(route.request().url()).pathname;
      const json = (payload: unknown) => route.fulfill({ json: payload, headers: { "Access-Control-Allow-Origin": "*" } });
      if (route.request().method() === "OPTIONS") return route.fulfill({ status: 204, headers: {
        "Access-Control-Allow-Origin": "*", "Access-Control-Allow-Headers": "*", "Access-Control-Allow-Methods": "GET, POST, OPTIONS",
      } });
      if (path.endsWith("/projects")) return json({ authorizedDomains: [projectHost] });
      if (path.endsWith("/recaptchaParams")) return json({ recaptchaSiteKey: "fixture-site-key" });
      if (path.endsWith("/recaptchaConfig")) return json({ recaptchaEnforcementState: [] });
      if (path.endsWith(":sendVerificationCode")) {
        sends++;
        return json({ sessionInfo: "fixture-phone-challenge" });
      }
      if (path.endsWith(":signInWithPhoneNumber")) {
        expect(route.request().postDataJSON()).toMatchObject({ code: "123456", sessionInfo: "fixture-phone-challenge" });
        return json({ localId: subject, idToken: token, refreshToken: "fixture-refresh", expiresIn: "3600" });
      }
      if (path.endsWith(":lookup")) return json({ users: [{ localId: subject }] });
      if (path.endsWith("/token")) return json({ user_id: subject, access_token: token, id_token: token, refresh_token: "fixture-refresh", expires_in: "3600" });
      return route.abort();
    });
    await page.route("**/api/auth/otp/firebase/exchange", async (route) => {
      exchanges++;
      expect(route.request().postDataJSON()).toEqual({ idToken: token, persona: "Candidate" });
      await route.fulfill({ json: {
        accountId: "00000000-0000-0000-0000-000000000099", provider: "FirebasePhone",
        accessToken: "fixture-jobleu-session", deviceId: "fixture-device",
        expiresOn: new Date(Date.now() + 3600_000).toISOString(),
      } });
    });
    await page.route("**/graphql", (route) =>
      route.fulfill({ json: { data: { jobSearch: { items: [], totalCount: 0, pageInfo: { hasNextPage: false, endCursor: null } } } } }),
    );
    await page.goto("/candidate/otp-login");
    const mobile = page.getByLabel("Mobile number");
    const send = page.getByRole("button", { name: "Send OTP" });
    await expect(send).toBeDisabled();
    await mobile.fill("9876543210");
    await expect(send).toBeDisabled();
    await page.getByRole("checkbox", { name: /receive a verification SMS/i }).check();
    await expect(send).toBeEnabled();
    await send.click();
    const otp = page.getByLabel("Enter OTP");
    await expect(otp).toBeVisible();
    await expect(page.getByRole("button", { name: "Verify & Login" })).toBeDisabled();
    await otp.fill("123456");
    await page.getByRole("button", { name: "Verify & Login" }).click();
    await expect(page).toHaveURL(/\/candidate\/jobs$/);
    expect(sends).toBe(1);
    expect(exchanges).toBe(1);
  });

  test("employer can switch from mobile verification to email", async ({ page }) => {
    await configureMobile(page);
    await page.goto("/employer/otp-login");
    await expect(page.getByRole("heading", { level: 1 })).toContainText(/Employer Login/i);
    await expect(page.getByLabel("Mobile number")).toBeVisible();
    await page.getByRole("button", { name: /Email/ }).click();
    await expect(page.getByLabel("Mobile number")).toBeHidden();
    await page.getByLabel("Email Address").fill("operator@example.invalid");
    await expect(page.getByRole("button", { name: "Send OTP" })).toBeEnabled();
  });
});
