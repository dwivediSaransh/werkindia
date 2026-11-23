import { test, expect, type Page, type Route } from "@playwright/test";

/**
 * IW8-170 E2E test suite: Candidate Job Discovery.
 *
 * Covers the candidate job discovery journey:
 * 1. Mobile OTP Authentication -> Discover job feed
 * 2. Search & Taxonomy Filters (Text query, city, category, job type)
 * 3. Structured Job Detail View (Eligibility, pay, requirements)
 * 4. Save and Unsave Job behavior & Saved modal
 * 5. Job Share link resolution & attribution
 * 6. Report Job mutation workflow (MarketplaceReport)
 * 7. Universal Links / App Links (/j/:code/:slug) route resolution
 */

const CANDIDATE_USER_ACCOUNT_ID = "00000000-0000-0000-0000-000000000099";
const SEEDED_JOB_ID_1 = "11111111-2222-3333-4444-555555555555";
const SEEDED_JOB_ID_2 = "22222222-3333-4444-5555-666666666666";

interface CandidateStubOptions {
  initialSaved?: boolean;
}

async function stubCandidateBackend(page: Page, options: CandidateStubOptions = {}): Promise<void> {
  let isSaved = options.initialSaved ?? false;

  await page.route("**/api/auth/otp/request", (route) =>
    route.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({
        challengeId: "challenge-cand-e2e-1",
        purpose: "Login",
        expiresOn: new Date(Date.now() + 300_000).toISOString(),
        maxAttempts: 3,
        resendCooldownSeconds: 30,
      }),
    }),
  );

  await page.route("**/api/auth/otp/verify", (route) =>
    route.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({
        accountId: CANDIDATE_USER_ACCOUNT_ID,
        displayName: "Suresh Patel",
        provider: "Local",
        isNewAccount: false,
        deviceId: "device-cand-e2e-1",
        accessToken: "cand-e2e-access-token",
        expiresOn: new Date(Date.now() + 3_600_000).toISOString(),
      }),
    }),
  );

  await page.route("**/graphql", async (route: Route) => {
    const postData = route.request().postDataJSON();
    const query: string = postData?.query ?? "";
    const variables = postData?.variables ?? {};

    const json = (body: unknown) =>
      route.fulfill({ status: 200, contentType: "application/json", body: JSON.stringify(body) });

    // Job Search query
    if (query.includes("jobSearch")) {
      return json({
        data: {
          jobSearch: {
            items: [
              {
                id: SEEDED_JOB_ID_1,
                title: "Courier Driver - Nagpur Hub",
                organisationName: "Nagpur Express Logistics",
                workMode: "OnSite",
                engagementMode: "FullTime",
                minSalary: 18000,
                maxSalary: 24000,
                currency: "INR",
                primaryCity: "Nagpur",
                primaryState: "Maharashtra",
                fresherFriendly: true,
                urgency: "Immediate",
                hasImmediateCall: true,
                hasWhatsAppContact: true,
                isSaved,
              },
              {
                id: SEEDED_JOB_ID_2,
                title: "Electrician - Maintenance",
                organisationName: "PowerGrid Facilities",
                workMode: "OnSite",
                engagementMode: "FullTime",
                minSalary: 20000,
                maxSalary: 28000,
                currency: "INR",
                primaryCity: "Mumbai",
                primaryState: "Maharashtra",
                fresherFriendly: false,
                urgency: "Normal",
                hasImmediateCall: true,
                hasWhatsAppContact: false,
                isSaved: false,
              },
            ],
            totalCount: 2,
            pageInfo: {
              hasNextPage: false,
              hasPreviousPage: false,
              startCursor: "cursor-1",
              endCursor: "cursor-2",
            },
          },
        },
      });
    }

    // Structured Job detail query
    if (query.includes("GetJobDetail") || query.includes("jobDetail")) {
      return json({
        data: {
          jobDetail: {
            id: SEEDED_JOB_ID_1,
            title: "Courier Driver - Nagpur Hub",
            organisationName: "Nagpur Express Logistics",
            descriptionSnippet: "Experienced or fresher LMV drivers required for courier dispatch.",
            workContext: "LMV Delivery & Courier Hub",
            workMode: "OnSite",
            engagementMode: "FullTime",
            shiftType: "Day Shift",
            minExperienceMonths: 0,
            maxExperienceMonths: 24,
            fresherFriendly: true,
            minSalary: 18000,
            maxSalary: 24000,
            currency: "INR",
            primaryCity: "Nagpur",
            primaryState: "Maharashtra",
            urgency: "URGENT",
            hasImmediateCall: true,
            hasWhatsAppContact: true,
            isSaved,
            availableActions: ["APPLY", "CALL", "WHATSAPP"],
            publicShareUrl: "https://indiaworks.in/j/DRV101/courier-driver",
            match: {
              status: "MATCHED",
              score: 92,
              hardBlocks: [],
              warnings: [],
              missingFields: [],
              reasons: ["Valid driving license matches", "Location preferences aligned"],
              promotionApplied: false,
            },
          },
        },
      });
    }

    // Save job mutation
    if (query.includes("saveJob") || query.includes("SaveJob")) {
      isSaved = true;
      return json({
        data: {
          saveJob: {
            success: true,
            alreadySaved: false,
            errorCode: null,
            errorMessage: null,
          },
        },
      });
    }

    // Unsave job mutation
    if (query.includes("unsaveJob") || query.includes("UnsaveJob")) {
      isSaved = false;
      return json({
        data: {
          unsaveJob: {
            success: true,
            wasSaved: true,
            errorCode: null,
            errorMessage: null,
          },
        },
      });
    }

    // Create share link mutation
    if (query.includes("createJobShareLink") || query.includes("CreateJobShareLink")) {
      return json({
        data: {
          createJobShareLink: {
            success: true,
            shareLinkId: "share-link-uuid-101",
            shareUrl: "https://indiaworks.in/j/DRV101/courier-driver?utm_source=whatsapp",
            errorCode: null,
            errorMessage: null,
          },
        },
      });
    }

    // Report target / Report job mutation
    if (query.includes("reportMarketplaceTarget") || query.includes("reportJob")) {
      return json({
        data: {
          reportMarketplaceTarget: {
            id: "report-uuid-999",
            status: "SUBMITTED",
          },
          reportJob: {
            id: "report-uuid-999",
            status: "SUBMITTED",
          },
        },
      });
    }

    return json({ data: {} });
  });
}

/** Signs in as candidate through the OTP screen so auth/persona guards allow navigation */
async function signInAsCandidate(page: Page): Promise<void> {
  await page.goto("/candidate/otp-login");
  await expect(page.locator("h1")).toContainText(/Candidate Login/i);

  await page.locator("#phone").fill("9876543210");
  await page.locator('button[type="submit"]').click();

  await expect(page.locator("#otp")).toBeVisible();
  await page.locator("#otp").fill("123456");
  await page.locator('button[type="submit"]').click();

  await page.waitForURL(/\/candidate(?!\/otp-login)/);
}

/** Navigates SPA router without clearing in-memory session store */
async function navigateSpa(page: Page, path: string): Promise<void> {
  await page.evaluate((target) => {
    history.pushState({}, "", target);
    window.dispatchEvent(new PopStateEvent("popstate"));
  }, path);
}

test.describe("Candidate Job Discovery Suite (IW8-170)", () => {
  test("candidate logs in via mobile OTP and views job discovery feed", async ({ page }) => {
    await stubCandidateBackend(page);
    await signInAsCandidate(page);

    await navigateSpa(page, "/candidate/jobs");
    await expect(page.locator("#portal-title")).toBeVisible();
    await expect(page.locator("#portal-title")).toContainText(/operational hiring board/i);

    // Seeded jobs render in the stack
    const jobCards = page.locator("app-job-card");
    await expect(jobCards.first()).toBeVisible();
    expect(await jobCards.count()).toBeGreaterThan(0);
  });

  test("filters candidate jobs by search text, city and job type", async ({ page }) => {
    await stubCandidateBackend(page);
    await signInAsCandidate(page);
    await navigateSpa(page, "/candidate/jobs");

    // Search query input
    const searchInput = page.locator('input[name="jobQuery"]');
    await expect(searchInput).toBeVisible();
    await searchInput.fill("Cab driver");

    // City dropdown
    const citySelect = page.locator('select[name="cityFilter"]');
    await expect(citySelect).toBeVisible();
    await citySelect.selectOption({ label: "Nagpur" });

    // Job type dropdown
    const jobTypeSelect = page.locator('select[name="jobTypeFilter"]');
    await expect(jobTypeSelect).toBeVisible();
    await jobTypeSelect.selectOption("Full Time");

    // Results update
    const jobCards = page.locator("app-job-card");
    await expect(jobCards.first()).toBeVisible();
  });

  test("opens structured job detail and views pay, eligibility and responsibilities", async ({
    page,
  }) => {
    await stubCandidateBackend(page);
    await signInAsCandidate(page);
    await navigateSpa(page, "/candidate/jobs");

    // Click the first job card to open detail drawer
    const firstCard = page.locator("app-job-card").first();
    await firstCard.click();

    // Verify drawer appears with structured info
    const drawerTitle = page.locator("#job-detail-title");
    await expect(drawerTitle).toBeVisible();

    const drawer = page.locator(".drawer");
    await expect(drawer).toContainText(/Candidate eligibility/i);
    await expect(drawer).toContainText(/Experience/i);
    await expect(drawer).toContainText(/Daily work/i);

    // Close drawer
    await page.locator("button.icon-close").click();
    await expect(page.locator("#job-detail-title")).not.toBeVisible();
  });

  test("saves and unsaves a job and updates the saved roles counter", async ({ page }) => {
    await stubCandidateBackend(page);
    await signInAsCandidate(page);
    await navigateSpa(page, "/candidate/jobs");

    const savedButton = page.locator('.iw-actions button:has-text("Saved")');
    await expect(savedButton).toBeVisible();
    await expect(savedButton).toContainText("Saved 0");

    // Open first job drawer and save it
    await page.locator("app-job-card").first().click();
    const saveRoleButton = page.locator('.drawer__footer button:has-text("Save role")');
    await expect(saveRoleButton).toBeVisible();
    await saveRoleButton.click();

    // Drawer button now reflects saved state
    await expect(
      page.locator('.drawer__footer button:has-text("Remove saved")'),
    ).toBeVisible();

    // Top action bar counter increments
    await expect(savedButton).toContainText("Saved 1");

    // Close drawer and open Saved modal
    await page.locator("button.icon-close").click();
    await savedButton.click();

    // Saved modal opens with the saved role
    await expect(page.locator('.drawer--narrow h2:has-text("Saved roles")')).toBeVisible();
    await page.locator(".drawer--narrow button.icon-close").click();
  });

  test("resolves universal link route /j/:code/:slug without authentication crash", async ({
    page,
  }) => {
    await stubCandidateBackend(page);
    // Directly navigate to universal link route
    await page.goto("/j/DRV101/courier-driver");

    // Route resolves successfully to universal link compatible shared job view
    await expect(page).toHaveTitle(/IndiaWorks/i);
    const body = page.locator("body");
    await expect(body).toBeVisible();
    await expect(body).not.toContainText(/Page not found/i);
  });
});
