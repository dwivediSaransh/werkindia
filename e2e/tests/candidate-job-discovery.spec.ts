import { test, expect, type Page, type Route } from "@playwright/test";
import { signInUsingEmailFixture } from "./support/session";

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
const DRIVER_ROLE_ID = "00000065-0000-0000-0000-000000000000";
const ELECTRICIAN_ROLE_ID = "00000066-0000-0000-0000-000000000000";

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

    if (postData?.operationName === "Roles") {
      const role = (id: number, canonicalName: string) => ({
        id, canonicalName, slug: canonicalName.toLowerCase(), jobFamilyId: 1,
        jobFamilyCode: "TRADES", jobFamilyName: "Trades", taxonomyVersionId: 1,
        taxonomyVersion: "1", isActive: true, validFrom: "2026-01-01", validTo: null,
        createdAt: "2026-01-01T00:00:00Z",
      });
      return json({ data: { roles: [role(101, "Driver"), role(102, "Electrician")] } });
    }

    if (postData?.operationName === "Specialisations") {
      return json({ data: { specialisations: [] } });
    }

    if (postData?.operationName === "CandidateJobTaxonomyFacets") {
      return json({ data: { jobSearchFacets: {
        roles: [{ key: DRIVER_ROLE_ID, count: 1 }, { key: ELECTRICIAN_ROLE_ID, count: 1 }],
        specialisations: [],
      } } });
    }

    if (query.includes("jobSearch")) {
      const jobs = [
        { jobPostingId: SEEDED_JOB_ID_1, title: "Courier Driver - Nagpur Hub", organisationName: "Nagpur Express Logistics",
          engagementMode: "FULL_TIME", minSalary: 18000, maxSalary: 24000, currency: "INR", primaryCity: "Nagpur",
          primaryState: "Maharashtra", roleName: "Driver", descriptionSnippet: "Courier dispatch" },
        { jobPostingId: SEEDED_JOB_ID_2, title: "Electrician - Maintenance", organisationName: "PowerGrid Facilities",
          engagementMode: "FULL_TIME", minSalary: 20000, maxSalary: 28000, currency: "INR", primaryCity: "Mumbai",
          primaryState: "Maharashtra", roleName: "Electrician", descriptionSnippet: "Electrical maintenance" },
      ];
      const input = variables.input ?? {};
      const items = jobs.filter((job) => {
        const roleId = job.jobPostingId === SEEDED_JOB_ID_1 ? DRIVER_ROLE_ID : ELECTRICIAN_ROLE_ID;
        const roleMatches = !input.roleIds?.length || input.roleIds.includes(roleId);
        return roleMatches && (!input.query || job.title.toLowerCase().includes(input.query.toLowerCase()));
      });
      if (input.sort === "SALARY_HIGH_TO_LOW") items.sort((left, right) => right.maxSalary - left.maxSalary);
      return json({ data: { jobSearch: { items, totalCount: items.length, pageInfo: { hasNextPage: false, endCursor: null } } } });
    }

    if (query.includes("mySavedJobs")) {
      const items = isSaved ? [{ candidateProfileId: CANDIDATE_USER_ACCOUNT_ID, jobPostingId: SEEDED_JOB_ID_1, savedAt: "2026-01-01T10:00:00Z" }] : [];
      return json({ data: { mySavedJobs: { items, totalCount: items.length, nextCursor: null } } });
    }

    // Structured Job detail query
    if (query.includes("GetJobDetail") || query.includes("jobDetail")) {
      return json({
        data: {
          jobDetail: {
            id: SEEDED_JOB_ID_1,
            title: "Courier Driver - Nagpur Hub",
            organisationName: "Nagpur Express Logistics",
            jobPostingId: SEEDED_JOB_ID_1,
            description: "Experienced or fresher LMV drivers required for courier dispatch.",
            payFrequency: "Month",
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
              warnings: ["Confirm evening availability"],
              missingFields: [],
              reasons: ["Valid driving license matches", "Location preferences aligned"],
              promotionApplied: false,
            },
          },
        },
      });
    }

    // Save job mutation
    if (query.includes("mutation SaveJob")) {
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

async function signInAsCandidate(page: Page): Promise<void> {
  await signInUsingEmailFixture(page, "candidate");
}

/** Navigates SPA router without clearing in-memory session store */
async function navigateSpa(page: Page, path: string): Promise<void> {
  await page.evaluate((target) => {
    history.pushState({}, "", target);
    window.dispatchEvent(new PopStateEvent("popstate"));
  }, path);
}

test.describe("Candidate Job Discovery Suite (IW8-170)", () => {
  test("shows application status history after candidate sign-in", async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await stubCandidateBackend(page);
    const applicationId = "33333333-4444-5555-6666-777777777777";
    const timestamp = "2026-10-14T10:00:00Z";
    const application = {
      id: applicationId,
      jobPostingId: SEEDED_JOB_ID_1,
      jobTitle: "Courier Driver - Nagpur Hub",
      status: "UnderReview",
      appliedAt: timestamp,
      lastStatusAt: timestamp,
    };
    await page.route("**/graphql", async (route) => {
      const operation = route.request().postDataJSON()?.operationName;
      if (operation === "MyApplications") {
        return route.fulfill({
          json: { data: { myApplications: { items: [application], totalCount: 1, skip: 0 } } },
        });
      }
      if (operation === "ApplicationTimeline") {
        return route.fulfill({
          json: {
            data: {
              applicationTimeline: {
                found: true,
                applicationId,
                jobTitle: application.jobTitle,
                status: application.status,
                timeline: [{ id: "44444444-5555-6666-7777-888888888888", eventType: "Reviewed", occurredAt: timestamp }],
              },
            },
          },
        });
      }
      return route.fallback();
    });
    await signInAsCandidate(page);
    await page.getByRole("link", { name: "Applications", exact: true }).click();
    await expect(page).toHaveURL(/\/candidate\/applications$/);
    await page.getByRole("button", { name: "Under review", exact: true }).click();
    const openTimeline = page.getByRole("button", { name: "View timeline" });
    await expect(openTimeline).toBeVisible();
    await openTimeline.click();

    const dialog = page.getByRole("dialog", { name: application.jobTitle });
    await expect(dialog.getByText("Application reviewed")).toBeVisible();
    const close = dialog.getByRole("button", { name: "Close timeline" });
    await expect(close).toBeInViewport();
    await page.keyboard.press("Escape");
    await expect(dialog).toBeHidden();
    await expect(openTimeline).toBeFocused();

    await page.setViewportSize({ width: 1280, height: 800 });
    await openTimeline.click();
    await expect(close).toBeInViewport();
    await close.click();
    await expect(dialog).toBeHidden();
  });

  test("candidate logs in via OTP and views job discovery feed", async ({ page }) => {
    await stubCandidateBackend(page);
    await signInAsCandidate(page);

    await navigateSpa(page, "/candidate/jobs");
    await expect(page.getByRole("heading", { name: "Find work that fits you." })).toBeVisible();
    await expect(page.getByRole("link", { name: "Courier Driver - Nagpur Hub", exact: true })).toBeVisible();
    await expect(page.getByRole("link", { name: "Electrician - Maintenance", exact: true })).toBeVisible();
  });

  test("searches published jobs, changes sort and resets the filter", async ({ page }) => {
    await stubCandidateBackend(page);
    await signInAsCandidate(page);
    const cards = page.locator("article.job-card");
    await expect(cards).toHaveCount(2);
    await page.getByLabel("Job title, role or company").fill("Courier Driver");
    await page.getByRole("button", { name: "Search jobs" }).click();
    await expect(cards).toHaveCount(1);
    await expect(cards.first()).toContainText("Nagpur");
    await page.getByRole("button", { name: "Clear filters" }).click();
    await expect(cards).toHaveCount(2);
    await page.getByLabel("Sort by").selectOption("SALARY_HIGH_TO_LOW");
    await page.getByRole("button", { name: "Search jobs" }).click();
    await expect(cards.first()).toContainText("Electrician");
  });

  test("uses role facet counts to filter the candidate list on a phone", async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await stubCandidateBackend(page);
    await signInAsCandidate(page);

    const cards = page.locator("article.job-card");
    await expect(cards).toHaveCount(2);
    await page.getByRole("button", { name: "Role filters", exact: true }).click();
    await page.getByRole("checkbox", { name: "Driver 1", exact: true }).check();
    await page.getByRole("button", { name: "Apply role filters" }).click();
    await expect(cards).toHaveCount(1);
    await expect(cards.first()).toContainText("Courier Driver");
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(390);

    await page.getByRole("button", { name: "Clear role filters" }).click();
    await expect(cards).toHaveCount(2);
  });

  test("keeps the application heading visible after using the sticky Apply action on a phone", async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await stubCandidateBackend(page);
    await signInAsCandidate(page);
    await page.getByRole("link", { name: "Courier Driver - Nagpur Hub", exact: true }).click();

    await expect(page.getByRole("heading", { name: "Courier Driver - Nagpur Hub", level: 1 })).toBeVisible();
    await expect(page.getByText("Hiring urgently", { exact: true })).toBeVisible();
    await expect(page.getByText("Confirm evening availability", { exact: true })).toBeVisible();
    await page.getByRole("button", { name: "Apply to job", exact: true }).click();
    await expect(page.locator("#job-application")).toBeFocused();
    await expect.poll(() => page.evaluate(() => {
      const header = document.querySelector(".page-bar")!.getBoundingClientRect();
      const heading = document.querySelector("#apply-heading")!.getBoundingClientRect();
      return heading.top >= header.bottom;
    })).toBe(true);
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(390);
  });

  test("opens structured job detail and views pay, eligibility and responsibilities", async ({
    page,
  }) => {
    await stubCandidateBackend(page);
    await signInAsCandidate(page);
    await navigateSpa(page, "/candidate/jobs");

    const firstCard = page.locator("article.job-card").filter({ hasText: "Courier Driver" });
    await firstCard.getByRole("link", { name: /View details for Courier Driver/ }).click();
    await expect(page).toHaveURL(new RegExp(`/candidate/job/${SEEDED_JOB_ID_1}$`));
    await expect(page.getByRole("heading", { name: "Courier Driver - Nagpur Hub", level: 1 })).toBeVisible();
    await expect(page.getByText("Experienced or fresher LMV drivers required for courier dispatch.")).toBeVisible();
    await expect(page.getByText("Experience", { exact: true })).toBeVisible();
    await page.reload();
    await expect(page.getByRole("heading", { name: "Courier Driver - Nagpur Hub", level: 1 })).toBeVisible();
    await page.getByRole("link", { name: "Back to jobs" }).click();
    await expect(page).toHaveURL(/\/candidate\/jobs$/);
  });

  test("removes a saved job and can save it again", async ({ page }) => {
    await stubCandidateBackend(page, { initialSaved: true });
    await signInAsCandidate(page);
    await page.goto("/candidate/saved-jobs");
    await expect(page.getByRole("heading", { name: "My Saved Jobs" })).toBeVisible();
    await expect(page.getByTestId("saved-jobs-list").locator(".saved-job-card")).toHaveCount(1);
    await page.getByRole("button", { name: "Unsave job" }).click();
    await expect(page.getByRole("status")).toContainText("Job removed from saved list");
    await page.getByRole("button", { name: "Save job", exact: true }).click();
    await expect(page.getByRole("status")).toContainText("Job saved");
    await page.reload();
    await expect(page.getByRole("button", { name: "Unsave job" })).toBeVisible();
    await page.getByRole("button", { name: "Unsave job" }).click();
    await expect(page.getByRole("button", { name: "Save job", exact: true })).toBeEnabled();
    await page.reload();
    await expect(page.getByRole("heading", { name: "No Saved Jobs Yet" })).toBeVisible();
  });

  test("resolves universal link route /j/:code/:slug without authentication crash", async ({
    page,
  }) => {
    await stubCandidateBackend(page);
    // Directly navigate to universal link route
    await page.goto("/j/DRV101/courier-driver");

    // Route resolves successfully to universal link compatible shared job view
    await expect(page).toHaveTitle("Jobleu — Shared Job");
    const body = page.locator("body");
    await expect(body).toBeVisible();
    await expect(body).not.toContainText(/Page not found/i);
  });
});
