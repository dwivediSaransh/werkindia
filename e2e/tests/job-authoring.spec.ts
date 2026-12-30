import { test, expect, type Page, type Route } from "@playwright/test";
import { seedEmployerContext, signInUsingEmailFixture } from "./support/session";

const AUTHORING_LOCALITY = "11fcf66f-ca91-4eb7-b677-e7728138162e";
const AUTHORING_PIN = "5fc54525-7d4b-4907-a3ea-334aff8bdd51";

/**
 * IW8-114 E2E tests: employer job authoring.
 *
 * Covers the Driver job-authoring slice delivered by IW8-098..IW8-113: author a
 * Driver draft through the wizard, list it, open its structured detail, and drive
 * the publish / pause / resume / close lifecycle (IW8-111 GraphQL mutations
 * surfaced by IW8-113).
 *
 * The suite runs against the real Angular application (dev server or a deployed
 * baseURL) with the Hot Chocolate GraphQL endpoint and the OTP REST endpoints
 * stubbed at the network boundary, mirroring the existing auth / organisation E2E
 * conventions. Fixtures reuse the *seeded* Driver taxonomy - the canonical
 * `COURIER_DRIVER` role with its `Light Motor Vehicle` specialisation and
 * `LMV Delivery` work context from
 * `src/backend/IndiaWorks.Infrastructure/Persistence/Seed/seed-specialisations-and-aliases-for-driver-and-delivery.json`
 * - so assertions exercise product vocabulary rather than invented placeholders.
 *
 * Session note: employer routes are protected by `authGuard` / `personaGuard`,
 * which read an in-memory signals store. A session therefore only survives
 * client-side navigation, so each test authenticates through the real employer OTP
 * screen and then navigates with `navigateSpa` instead of a full `page.goto` reload.
 */

const ORGANISATION_ID = "00000000-0000-0000-0000-000000000001";
const CALLER_USER_ACCOUNT_ID = "00000000-0000-0000-0000-000000000002";
const DRIVER_JOB_ID = "11111111-2222-3333-4444-555555555555";

/** Seeded Driver taxonomy: COURIER_DRIVER / Light Motor Vehicle / LMV Delivery. */
const DRIVER_ROLE = { id: 5, name: "Courier Driver" };
const DRIVER_SPECIALISATION = { id: 10, name: "Light Motor Vehicle" };
const DRIVER_WORK_CONTEXT = { id: 15, name: "LMV Delivery" };

type JobStatus = "DRAFT" | "PUBLISHED" | "PAUSED" | "CLOSED";

interface StubOptions {
  /** Status served by the job detail query (defaults to DRAFT). */
  initialStatus?: JobStatus;
  /** When set, the job detail query fails with this stable GraphQL error code. */
  detailErrorCode?: "FORBIDDEN" | "VALIDATION_FAILED" | null;
  /** When set, every lifecycle mutation fails with this stable error code. */
  lifecycleErrorCode?: string | null;
}

interface StubState {
  status: JobStatus;
  lifecycleErrorCode: string | null;
}

const driverJobDetail = (status: JobStatus) => ({
  id: DRIVER_JOB_ID,
  title: "Courier Driver - Nagpur Hub",
  description:
    "Light motor vehicle delivery driver required for last-mile parcel dispatch across Nagpur.",
  status,
  engagementMode: "FullTime",
  vacancyCount: 4,
  urgency: "Immediate",
  applicantCount: 0,
  planIndicator: "Growth Plan",
  isPromoted: false,
  promotionLabel: null,
  role: DRIVER_ROLE,
  specialisation: DRIVER_SPECIALISATION,
  workContext: DRIVER_WORK_CONTEXT,
  locations: [{ city: "Nagpur", state: "Maharashtra", pincode: "440001" }],
  compensation: { minSalary: 25000, maxSalary: 32000, payFrequency: "Month", currency: "INR" },
  createdAt: "2026-10-01T10:00:00Z",
  updatedAt: null,
  expiresAt: null,
});

const graphqlData = (field: string, payload: unknown) => ({ data: { [field]: payload } });

/**
 * Stubs the OTP REST endpoints and the GraphQL endpoint. Returns mutable state so
 * tests can assert status transitions and inject stable failure codes.
 */
async function stubBackend(page: Page, options: StubOptions = {}): Promise<StubState> {
  const state: StubState = {
    status: options.initialStatus ?? "DRAFT",
    lifecycleErrorCode: options.lifecycleErrorCode ?? null,
  };

  await page.route("**/api/auth/otp/request", (route) =>
    route.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({
        challengeId: "challenge-e2e-1",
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
        accountId: CALLER_USER_ACCOUNT_ID,
        displayName: "Nagpur Logistics",
        provider: "Local",
        isNewAccount: false,
        deviceId: "device-e2e-1",
        accessToken: "e2e-access-token",
        expiresOn: new Date(Date.now() + 3_600_000).toISOString(),
      }),
    }),
  );

  await page.route("**/graphql", async (route: Route) => {
    const query: string = route.request().postDataJSON()?.query ?? "";
    const json = (body: unknown) =>
      route.fulfill({ status: 200, contentType: "application/json", body: JSON.stringify(body) });

    if (query.includes("JobDraftReferences")) {
      return json({ data: {
        myOrganisations: [{ id: ORGANISATION_ID, legalName: "Nagpur Express Logistics" }],
        roles: [{ id: DRIVER_ROLE.id, canonicalName: DRIVER_ROLE.name, code: "COURIER_DRIVER" }],
      } });
    }

    if (query.includes("query SearchJobDraftRoles")) {
      expect(route.request().postDataJSON()?.variables).toEqual({ search: "delivery driver" });
      return json(graphqlData("roles", [{ id: DRIVER_ROLE.id, canonicalName: DRIVER_ROLE.name }]));
    }

    if (query.includes("query JobDraftRoleOptions")) {
      expect(route.request().postDataJSON()?.variables).toEqual({ roleId: DRIVER_ROLE.id });
      return json({ data: {
        specialisations: [DRIVER_SPECIALISATION],
        workContexts: [DRIVER_WORK_CONTEXT],
      } });
    }

    if (query.includes("query JobDraftRoleSuggestions")) {
      expect(route.request().postDataJSON()?.variables).toEqual({
        roleId: DRIVER_ROLE.id, specialisationId: DRIVER_SPECIALISATION.id,
        workContextId: DRIVER_WORK_CONTEXT.id,
      });
      return json(graphqlData("roleTemplateDefaultRequirements", {
        isSuccess: false, errorCode: "ROLE_TEMPLATE_NOT_CONFIGURED", defaultRequirements: [],
      }));
    }

    if (query.includes("query Geographies")) {
      const variables = route.request().postDataJSON()?.variables;
      const isPin = variables?.type === "PIN";
      expect(variables).toMatchObject(isPin ? { type: "PIN", search: "440001" } : {
        type: "LOCALITY", search: "Sitabuldi",
      });
      return json(graphqlData("geographies", [{
        id: isPin ? AUTHORING_PIN : AUTHORING_LOCALITY,
        type: isPin ? "PIN" : "LOCALITY",
        name: isPin ? "440001" : "Sitabuldi",
        code: isPin ? "440001" : "SITABULDI",
        parentName: isPin ? "Sitabuldi" : "Nagpur",
        parentId: null,
        parentCode: null,
        latitude: null,
        longitude: null,
        createdAt: "2026-01-01T00:00:00Z",
      }]));
    }

    if (query.includes("mutation CreateJobDraft")) {
      const input = route.request().postDataJSON()?.variables?.input;
      expect(input).toMatchObject({
        title: "Courier Driver - Nagpur Hub", organisationId: ORGANISATION_ID,
        roleId: DRIVER_ROLE.id, specialisationId: DRIVER_SPECIALISATION.id,
        workContextId: DRIVER_WORK_CONTEXT.id, vacancyCount: 4, urgency: "High",
        locations: [
          { geographyId: AUTHORING_PIN, candidateRadiusKm: 12.25 },
          { geographyId: AUTHORING_LOCALITY, candidateRadiusKm: null },
        ],
      });
      expect(input.description).toContain("last-mile parcel dispatch");
      return json(graphqlData("createJobDraft", {
        isSuccess: true, jobPostingId: DRIVER_JOB_ID, title: input.title, status: "Draft",
        organisationId: ORGANISATION_ID, errorCode: null, errorMessage: null,
      }));
    }

    // Job detail read (IW8-113)
    if (query.includes("GetEmployerJobDetail") || query.includes("job(")) {
      if (options.detailErrorCode) {
        return json({
          errors: [
            {
              message: `Request rejected: ${options.detailErrorCode}`,
              extensions: { code: options.detailErrorCode },
            },
          ],
        });
      }
      return json(graphqlData("job", driverJobDetail(state.status)));
    }

    // Employer job list (IW8-112)
    if (query.includes("myJobs")) {
      return json(graphqlData("myJobs", [driverJobDetail(state.status)]));
    }

    // Lifecycle mutations (IW8-111): publish / pause / resume / close
    const lifecycle: Record<string, JobStatus> = {
      publishJob: "PUBLISHED",
      pauseJob: "PAUSED",
      resumeJob: "PUBLISHED",
      closeJob: "CLOSED",
    };
    for (const [field, nextStatus] of Object.entries(lifecycle)) {
      if (query.includes(field)) {
        if (state.lifecycleErrorCode) {
          return json(
            graphqlData(field, {
              isSuccess: false,
              jobPostingId: null,
              status: null,
              eventType: null,
              organisationId: null,
              errorCode: state.lifecycleErrorCode,
              errorMessage: "The job cannot change state while required fields are incomplete.",
            }),
          );
        }
        state.status = nextStatus;
        return json(
          graphqlData(field, {
            isSuccess: true,
            jobPostingId: DRIVER_JOB_ID,
            status: nextStatus,
            eventType: field,
            organisationId: ORGANISATION_ID,
            errorCode: null,
            errorMessage: null,
          }),
        );
      }
    }

    return json({ data: {} });
  });

  return state;
}

async function signInAsEmployer(page: Page): Promise<void> {
  await seedEmployerContext(page, CALLER_USER_ACCOUNT_ID, false);
  await signInUsingEmailFixture(page, "employer");
}

/**
 * Router navigation that keeps the in-memory auth session alive (a full page
 * reload would re-trigger the auth guard and bounce back to OTP login).
 */
async function navigateSpa(page: Page, path: string): Promise<void> {
  await page.evaluate((target) => {
    history.pushState({}, "", target);
    window.dispatchEvent(new PopStateEvent("popstate"));
  }, path);
}

test.describe("Employer job authoring (IW8-114)", () => {
  test("keeps a dirty draft when an employer cancels leaving the mobile wizard", async ({
    page,
  }) => {
    await stubBackend(page);
    await page.setViewportSize({ width: 390, height: 844 });
    await signInAsEmployer(page);
    await page.getByRole("link", { name: "Start a draft" }).click();

    const title = page.getByLabel("Job title");
    const jobs = page.getByRole("link", { name: "Jobs", exact: true });
    await expect(title).toBeVisible();
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(
      390,
    );
    await title.fill("Unsaved fixture draft");

    const dismissed = page.waitForEvent("dialog").then(async (dialog) => {
      expect(dialog.type()).toBe("confirm");
      await dialog.dismiss();
    });
    await jobs.click();
    await dismissed;
    await expect(page).toHaveURL(/\/employer\/create-job$/);
    await expect(title).toHaveValue("Unsaved fixture draft");

    const accepted = page.waitForEvent("dialog").then((dialog) => dialog.accept());
    await jobs.click();
    await accepted;
    await expect(page.getByRole("heading", { name: "Job Postings" })).toBeVisible();
  });

  for (const width of [390, 1280]) {
    test(`authors a full Driver job draft through the wizard and saves it at ${width}px`, async ({ page }) => {
      await page.setViewportSize({ width, height: 900 });
      await stubBackend(page);
      await signInAsEmployer(page);

      await navigateSpa(page, "/employer/create-job");
      await expect(page.locator("h1")).toContainText(/Create Job Posting/i);

      await expect(page.locator(".subtitle")).toContainText(/Step 1 of 4: Role/i);
      await page.getByLabel("Job title").fill("Courier Driver - Nagpur Hub");
      await page.getByLabel("Find a role").fill("delivery driver");
      const searchRoles = page.waitForResponse((response) =>
        response.url().endsWith("/graphql") &&
        response.request().postDataJSON()?.operationName === "SearchJobDraftRoles",
      );
      await page.getByLabel("Find a role").press("Enter");
      await searchRoles;
      await page.getByLabel("Role", { exact: true }).selectOption({ label: "Courier Driver" });
      await page.getByLabel("Specialisation (optional)").selectOption({ label: DRIVER_SPECIALISATION.name });
      await page.getByLabel("Work context (optional)").selectOption({ label: DRIVER_WORK_CONTEXT.name });
      await page.getByRole("button", { name: "Show suggested skills" }).click();
      await expect(page.getByText("No suggested skills are available for this selection.")).toBeVisible();
      await expect.poll(() => page.locator("html").evaluate(
        (html) => html.scrollWidth <= html.clientWidth,
      )).toBe(true);
      await page.getByTestId("next-step-btn").click();
      await page.getByLabel("Number of vacancies").fill("4");
      await page.getByLabel("Fill urgency").selectOption("High");
      const search = page.getByLabel("Search locations");
      await search.fill("Sitabuldi");
      await page.getByRole("button", { name: "Search", exact: true }).click();
      await page.getByRole("button", { name: "Add Sitabuldi, Nagpur" }).click();
      await page.getByLabel("Location type").selectOption("PIN");
      await search.fill("440001");
      await page.getByRole("button", { name: "Search", exact: true }).click();
      await page.getByRole("button", { name: "Add 440001, Sitabuldi" }).click();
      await page.getByRole("button", { name: "Make 440001, Sitabuldi primary" }).click();
      const selected = page.getByRole("list", { name: "Selected work locations" });
      const primary = selected.getByRole("listitem").first();
      await expect(primary).toContainText("440001, Sitabuldi");
      await expect(primary).toContainText("Primary");
      await primary.getByLabel("Hiring radius (km, optional)").fill("12.25");
      await expect.poll(() => page.locator("html").evaluate(
        (html) => html.scrollWidth <= html.clientWidth,
      )).toBe(true);
      await page.getByTestId("next-step-btn").click();
      await page.getByTestId("job-description").fill("Light motor vehicle delivery driver required for last-mile parcel dispatch across Nagpur.");
      await page.getByTestId("go-to-preview").click();
      await expect(page.getByTestId("preview-title")).toContainText("Courier Driver");
      await expect(page.getByTestId("preview-description")).toContainText("last-mile parcel dispatch");
      await page.getByTestId("save-draft").click();
      await expect(page.getByRole("heading", { name: "Draft Saved" })).toBeVisible();
      await expect(page.getByTestId("draft-id")).toContainText(DRIVER_JOB_ID);
    });
  }

  test("lists the Driver draft and opens its structured job detail", async ({ page }) => {
    await stubBackend(page);
    await signInAsEmployer(page);

    await navigateSpa(page, "/employer/jobs");
    await expect(page.locator("h1")).toContainText(/Job Postings/i);

    const card = page.locator(".job-card").first();
    await expect(card).toContainText(/Courier Driver/i);
    // First badge is the lifecycle status; the card also carries a plan badge.
    await expect(card.locator(".badge").first()).toContainText("DRAFT");

    await card.getByRole("link", { name: "View full job details" }).click();

    const detail = page.locator(".structured-job");
    await expect(detail.locator("h1")).toContainText(/Courier Driver/i);
    // Seeded Driver taxonomy and compensation are rendered.
    await expect(detail).toContainText("Light Motor Vehicle");
    await expect(detail).toContainText("LMV Delivery");
    await expect(detail).toContainText("Nagpur");
    await expect(detail).toContainText("25,000");
  });

  test("publishes, pauses, resumes and closes a Driver job posting", async ({ page }) => {
    const state = await stubBackend(page);
    await signInAsEmployer(page);

    await navigateSpa(page, `/employer/jobs/${DRIVER_JOB_ID}`);

    const statusBadge = page.locator(".structured-job .badge").first();
    await expect(statusBadge).toHaveText("DRAFT");
    // A draft offers publish; transitions that do not apply are not rendered.
    await expect(page.getByRole("button", { name: "Publish job posting" })).toBeVisible();
    await expect(page.getByRole("button", { name: "Pause job posting" })).toHaveCount(0);

    // Publish -> PUBLISHED
    await page.getByRole("button", { name: "Publish job posting" }).click();
    await expect(statusBadge).toHaveText("PUBLISHED");
    await expect(page.locator(".alert-success")).toContainText(/published/i);
    expect(state.status).toBe("PUBLISHED");

    // Pause -> PAUSED
    await page.getByRole("button", { name: "Pause job posting" }).click();
    await expect(statusBadge).toHaveText("PAUSED");
    await expect(page.locator(".alert-success")).toContainText(/paused/i);
    expect(state.status).toBe("PAUSED");

    // Resume -> PUBLISHED
    await page.getByRole("button", { name: "Resume job posting" }).click();
    await expect(statusBadge).toHaveText("PUBLISHED");
    await expect(page.locator(".alert-success")).toContainText(/resumed/i);
    expect(state.status).toBe("PUBLISHED");

    // Close -> CLOSED, and no further lifecycle transition is offered.
    await page.getByRole("button", { name: "Close job posting" }).click();
    await expect(statusBadge).toHaveText("CLOSED");
    await expect(page.locator(".alert-success")).toContainText(/closed/i);
    expect(state.status).toBe("CLOSED");
    await expect(page.getByRole("button", { name: "Publish job posting" })).toHaveCount(0);
    await expect(page.getByRole("button", { name: "Close job posting" })).toHaveCount(0);
  });

  test("maps a forbidden publish to an actionable state without mutating the job", async ({
    page,
  }) => {
    const state = await stubBackend(page, { lifecycleErrorCode: "FORBIDDEN" });
    await signInAsEmployer(page);

    await navigateSpa(page, `/employer/jobs/${DRIVER_JOB_ID}`);

    const statusBadge = page.locator(".structured-job .badge").first();
    await expect(statusBadge).toHaveText("DRAFT");

    await page.getByRole("button", { name: "Publish job posting" }).click();

    // The rejection is handled: the job remains a draft, no success state is shown,
    // and the primary action returns to an enabled state so it can be retried.
    const publish = page.getByRole("button", { name: "Publish job posting" });
    await expect(statusBadge).toHaveText("DRAFT");
    await expect(page.locator(".alert-success")).toHaveCount(0);
    await expect(publish).toBeVisible();
    await expect(publish).toBeEnabled();
    expect(state.status).toBe("DRAFT");
  });

  test("shows an actionable error when the job detail read is denied", async ({ page }) => {
    await stubBackend(page, { detailErrorCode: "FORBIDDEN" });
    await signInAsEmployer(page);

    await navigateSpa(page, `/employer/jobs/${DRIVER_JOB_ID}`);

    const alert = page.locator('[role="alert"]').first();
    await expect(alert).toContainText(/Access Denied/i);
    await expect(alert).toContainText(/permission/i);
    await expect(page.locator(".structured-job")).toHaveCount(0);
  });

  test("keeps the lifecycle controls reachable on a 390px mobile viewport", async ({ page }) => {
    await stubBackend(page);
    await page.setViewportSize({ width: 390, height: 844 });
    await signInAsEmployer(page);

    await navigateSpa(page, `/employer/jobs/${DRIVER_JOB_ID}`);

    const publish = page.getByRole("button", { name: "Publish job posting" });
    await expect(publish).toBeVisible();

    const box = await publish.boundingBox();
    expect(box).not.toBeNull();
    // The primary control must sit inside the viewport, not be clipped off-screen.
    expect(box!.x).toBeGreaterThanOrEqual(0);
    expect(box!.x + box!.width).toBeLessThanOrEqual(390);
  });
});
