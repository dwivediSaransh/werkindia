import { test, expect, type Page, type Route } from "@playwright/test";
import { seedEmployerContext } from "./support/session";

/**
 * IW8-209 E2E test suite: Employer Applicant & CRM Funnel.
 *
 * Browser coverage with isolated GraphQL fixtures:
 * 1. Applicants masked view for employer jobs.
 * 2. Five distinct free unlocks, sixth paywall and free reopen after reload.
 * 3. Recruiter candidate workspace: notes, tags, and talent pool stage updates.
 * 4. Interview scheduling, rescheduling, completion and cancellation.
 * 5. Structured Job Offer lifecycle: drafting compensation JSON, sending, and withdrawing offers.
 */

const EMPLOYER_ORG_ID = "00000000-0000-0000-0000-000000000001";
const JOB_ID = "11111111-1111-1111-1111-111111111111";
const APPLICATION_ID = "33333333-3333-3333-3333-333333333333";

const applicants = Array.from({ length: 10 }, (_, index) => ({
  id: index === 0 ? APPLICATION_ID : `33333333-3333-3333-3333-${String(index + 1).padStart(12, "0")}`,
  candidateProfileId: `22222222-2222-2222-2222-${String(index + 1).padStart(12, "0")}`,
  maskedName: `Candidate ${index + 1}`,
  fullName: `Fixture applicant ${index + 1}`,
}));

async function stubEmployerApplicantCrmBackend(
  page: Page,
  options: { unlockedCount: number } = { unlockedCount: 5 },
) {
  const unlocked = new Set(applicants.slice(0, options.unlockedCount).map(item => item.candidateProfileId));
  const unlockAttempts: string[] = [];
  const quota = () => ({ freeLimit: 5, freeUsed: unlocked.size, freeRemaining: 5 - unlocked.size });
  const interviews = [{
    id: "interview-1",
    applicationId: APPLICATION_ID,
    organisationId: EMPLOYER_ORG_ID,
    interviewType: "VIDEO",
    scheduledStartAt: "2026-10-20T10:00:00.000Z",
    scheduledEndAt: "2026-10-20T11:00:00.000Z",
    timezone: "Asia/Kolkata",
    locationText: "https://example.test/interview",
    status: "SCHEDULED",
    outcome: null as string | null,
    notes: "Fixture interview",
    createdAt: "2026-10-14T20:00:00.000Z",
    updatedAt: null,
  }];

  await seedEmployerContext(page);

  await page.route("**/graphql", async (route: Route) => {
    const postData = route.request().postDataJSON();
    const query: string = postData?.query ?? "";
    const variables = postData?.variables ?? {};

    // 1. Query: Job Applicants
    if (postData?.operationName === "GetJobApplicants" || query.includes("jobApplicantsV7")) {
      return route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({
          data: {
            jobApplicantsV7: {
              organisationId: EMPLOYER_ORG_ID,
              edges: applicants.map((applicant, index) => ({
                cursor: String(index), applicationId: applicant.id,
                appliedAt: "2026-01-01T00:00:00Z", status: "Applied", requirementAnswers: [],
                candidate: { id: applicant.candidateProfileId, displayName: applicant.maskedName,
                  alreadyUnlocked: unlocked.has(applicant.candidateProfileId),
                  relationshipStage: "Screening", notesCount: 0, tags: [] },
              })),
              totalCount: 10,
              pageInfo: { hasNextPage: false, hasPreviousPage: false, startCursor: null, endCursor: null },
              accessStatus: { ...quota(), paywallActive: unlocked.size >= 5, paidAccessActive: false },
            },
          },
        }),
      });
    }

    if (postData?.operationName === "ApplicantUnlockAccess" || postData?.operationName === "UnlockJobApplicant") {
      const applicant = applicants.find(item => item.candidateProfileId === variables.candidateProfileId);
      expect(variables.jobPostingId).toBe(JOB_ID);
      if (!applicant) throw new Error("Unexpected candidate in applicant fixture.");
      const alreadyUnlocked = unlocked.has(applicant.candidateProfileId);
      if (postData.operationName === "ApplicantUnlockAccess") {
        return route.fulfill({
          json: { data: { jobApplicantAccess: {
            displayName: alreadyUnlocked ? applicant.fullName : applicant.maskedName, alreadyUnlocked,
            ...quota(),
          } } },
        });
      }
      unlockAttempts.push(applicant.candidateProfileId);
      const paywallRequired = !alreadyUnlocked && unlocked.size === 5;
      if (!paywallRequired) unlocked.add(applicant.candidateProfileId);
      return route.fulfill({
        json: { data: { unlockJobApplicant: {
          success: !paywallRequired, paywallRequired, errorCode: paywallRequired ? "PAYWALL_REQUIRED" : null,
          ...quota(),
        } } },
      });
    }

    if (postData?.operationName === "GetInterviews") {
      expect(variables).toEqual({ organisationId: EMPLOYER_ORG_ID, applicationId: APPLICATION_ID });
      return route.fulfill({ json: { data: { interviews } } });
    }
    if (postData?.operationName === "ScheduleInterview") {
      const input = variables.input;
      expect(input).toMatchObject({
        organisationId: EMPLOYER_ORG_ID,
        applicationId: APPLICATION_ID,
        startAt: "2026-10-21T10:00:00.000Z",
        timezone: "Asia/Kolkata",
      });
      const scheduled = {
        ...interviews[0], id: "interview-2", status: "SCHEDULED",
        scheduledStartAt: input.startAt, scheduledEndAt: input.endAt,
        locationText: input.locationText, interviewType: input.interviewType,
        outcome: null, notes: input.notes,
      };
      interviews.push(scheduled);
      return route.fulfill({ json: { data: { scheduleInterview: scheduled } } });
    }
    if (postData?.operationName === "RescheduleInterview") {
      expect(variables.input).toMatchObject({
        organisationId: EMPLOYER_ORG_ID,
        interviewId: "interview-1",
        startAt: "2026-10-20T11:00:00.000Z",
        timezone: "Asia/Kolkata",
      });
      Object.assign(interviews[0], {
        scheduledStartAt: variables.input.startAt, scheduledEndAt: variables.input.endAt, status: "RESCHEDULED",
      });
      return route.fulfill({ json: { data: { rescheduleInterview: interviews[0] } } });
    }
    if (postData?.operationName === "CompleteInterview") {
      expect(variables.input).toMatchObject({ organisationId: EMPLOYER_ORG_ID, interviewId: "interview-1", outcome: "PASSED" });
      Object.assign(interviews[0], { status: "COMPLETED", outcome: variables.input.outcome });
      return route.fulfill({ json: { data: { completeInterview: interviews[0] } } });
    }
    if (postData?.operationName === "CancelInterview") {
      expect(variables.input).toMatchObject({ organisationId: EMPLOYER_ORG_ID, interviewId: "interview-2", reason: "Fixture cancellation" });
      Object.assign(interviews[1], { status: "CANCELLED" });
      return route.fulfill({ json: { data: { cancelInterview: interviews[1] } } });
    }

    // 5. Query: Job Offers
    if (query.includes("GetJobOffers") || query.includes("jobOffers(")) {
      return route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({
          data: {
            jobOffers: [
              {
                __typename: "JobOffer",
                id: "offer-1",
                applicationId: APPLICATION_ID,
                organisationId: EMPLOYER_ORG_ID,
                createdByUserAccountId: "00000000-0000-0000-0000-000000000099",
                status: "DRAFT",
                offeredCompensationJson: JSON.stringify({ base: 650000, bonus: 50000, currency: "INR" }),
                proposedStartDate: "2026-12-01",
                expiresAt: "2026-11-20T00:00:00.000Z",
                sentAt: null,
                respondedAt: null,
                notes: "Offer includes transport allowance",
                createdAt: "2026-10-14T20:00:00.000Z",
                updatedAt: null,
              },
            ],
          },
        }),
      });
    }

    // 6. Mutation: Create Job Offer
    if (query.includes("CreateJobOffer") || query.includes("createJobOffer")) {
      return route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({
          data: {
            createJobOffer: {
              __typename: "JobOffer",
              id: "offer-created-2",
              applicationId: APPLICATION_ID,
              organisationId: EMPLOYER_ORG_ID,
              createdByUserAccountId: "00000000-0000-0000-0000-000000000099",
              status: "DRAFT",
              offeredCompensationJson: variables.input?.offeredCompensationJson,
              proposedStartDate: variables.input?.proposedStartDate,
              expiresAt: variables.input?.expiresAt,
              sentAt: null,
              respondedAt: null,
              notes: variables.input?.notes,
              createdAt: new Date().toISOString(),
              updatedAt: null,
            },
          },
        }),
      });
    }

    // 7. Mutation: Send Job Offer
    if (query.includes("SendJobOffer") || query.includes("sendJobOffer")) {
      return route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({
          data: {
            sendJobOffer: {
              __typename: "JobOffer",
              id: variables.input?.offerId ?? "offer-1",
              applicationId: APPLICATION_ID,
              organisationId: EMPLOYER_ORG_ID,
              createdByUserAccountId: "00000000-0000-0000-0000-000000000099",
              status: "SENT",
              offeredCompensationJson: JSON.stringify({ base: 650000, currency: "INR" }),
              proposedStartDate: "2026-12-01",
              expiresAt: variables.input?.expiresAt ?? "2026-11-20T00:00:00.000Z",
              sentAt: new Date().toISOString(),
              respondedAt: null,
              notes: "Sent offer to candidate",
              createdAt: "2026-10-14T20:00:00.000Z",
              updatedAt: new Date().toISOString(),
            },
          },
        }),
      });
    }

    if (query.includes("WithdrawJobOffer")) {
      return route.fulfill({
        json: {
          data: {
            withdrawJobOffer: {
              __typename: "JobOffer",
              id: variables.input?.offerId,
              status: "WITHDRAWN",
              offeredCompensationJson: JSON.stringify({ base: 650000, currency: "INR" }),
              proposedStartDate: null,
              expiresAt: null,
              sentAt: "2026-10-15T00:00:00.000Z",
              respondedAt: null,
              notes: null,
              createdAt: "2026-10-14T20:00:00.000Z",
            },
          },
        },
      });
    }

    // Default fallback
    return route.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({ data: {} }),
    });
  });
  return { unlockAttempts };
}

async function stubCandidateRelationship(page: Page, candidateProfileId: string) {
  const relationshipId = "44444444-4444-4444-4444-444444444444";
  const tagId = "55555555-5555-5555-5555-555555555555";
  const createdAt = "2026-10-14T20:00:00.000Z";
  const tag = { id: tagId, organisationId: EMPLOYER_ORG_ID, name: "Weekend availability", createdAt };
  const notes: {
    id: string;
    relationshipId: string;
    note: string;
    authorUserAccountId: string;
    createdAt: string;
  }[] = [];
  const relationship = {
    id: relationshipId,
    organisationId: EMPLOYER_ORG_ID,
    candidateProfileId,
    stage: "SCREENING",
    source: "APPLICATION",
    ownerUserAccountId: null,
    firstInteractionAt: createdAt,
    lastInteractionAt: createdAt,
    doNotContact: false,
    notes,
    tags: [] as (typeof tag)[],
    linkedJobIds: [JOB_ID],
  };

  await page.route("**/graphql", async (route) => {
    const { operationName, variables } = route.request().postDataJSON();
    const reply = (field: string, value: unknown) =>
      route.fulfill({ json: { data: { [field]: value } } });

    switch (operationName) {
      case "EmployerCandidateRelationship":
        expect(variables).toEqual({ organisationId: EMPLOYER_ORG_ID, candidateProfileId });
        return reply("employerCandidateRelationship", relationship);
      case "EmployerCandidateTags":
        expect(variables).toEqual({ organisationId: EMPLOYER_ORG_ID });
        return reply("employerCandidateTags", [tag]);
      case "UpsertEmployerCandidateStage":
        expect(variables.input).toEqual({
          organisationId: EMPLOYER_ORG_ID,
          candidateProfileId,
          stage: "INTERVIEWING",
          source: "APPLICATION",
        });
        relationship.stage = variables.input.stage;
        return reply("upsertEmployerCandidateStage", relationship);
      case "AddEmployerCandidateNote": {
        expect(variables.relationshipId).toBe(relationship.id);
        const note = {
          id: "66666666-6666-6666-6666-666666666666",
          relationshipId,
          note: variables.note,
          authorUserAccountId: "00000000-0000-0000-0000-000000000099",
          createdAt,
        };
        relationship.notes.push(note);
        return reply("addEmployerCandidateNote", note);
      }
      case "TagEmployerCandidate":
        expect(variables).toEqual({ relationshipId, tagId });
        relationship.tags.push(tag);
        return reply("tagEmployerCandidate", relationship);
      default:
        return route.fallback();
    }
  });
}

test.describe("Employer Applicant & CRM Funnel", () => {
  test("1. Shows masked applicant cards by default", async ({ page }) => {
    await stubEmployerApplicantCrmBackend(page, { unlockedCount: 2 });
    await page.goto(`/employer/jobs/${JOB_ID}/applicants`);

    // Verify applicants list loads and masked card elements exist
    const list = page.locator('[data-testid="applicants-grid"]');
    await expect(list).toBeVisible({ timeout: 10_000 });

    const maskedCards = page.getByTestId("applicant-card");
    await expect(maskedCards).toHaveCount(10);
    const first = maskedCards.nth(2);
    await expect(first.getByTestId("masked-contacts")).toBeVisible();
    await expect(first.getByTestId("contact-phone")).toHaveCount(0);
    await expect(first.getByTestId("contact-email")).toHaveCount(0);
  });

  test("2. Opens five distinct applicants, shows the sixth paywall and reopens the first for free", async ({ page }) => {
    const { unlockAttempts } = await stubEmployerApplicantCrmBackend(page, { unlockedCount: 0 });
    await page.setViewportSize({ width: 390, height: 844 });
    await page.goto(`/employer/jobs/${JOB_ID}/applicants`);

    const cards = page.getByTestId("applicant-card");
    const quotaStatus = page.getByTestId("quota-status");
    const headline = page.getByTestId("candidate-headline");
    await expect(cards).toHaveCount(10);
    await expect(page.getByTestId("unlocked-indicator")).toHaveCount(0);

    for (let index = 0; index < 5; index++) {
      const applicant = applicants[index];
      await cards.nth(index).getByRole("button", { name: "Unlock profile" }).click();
      await expect(headline).toHaveText(applicant.maskedName);
      await expect(quotaStatus).toContainText(`${index} of 5 lifetime free unlocks used`);
      const unlockButton = page.getByTestId("unlock-profile-btn");
      await expect(unlockButton).toBeInViewport();
      await unlockButton.click();
      await expect(page.getByTestId("unlocked-badge")).toBeVisible();
      await expect(headline).toHaveText(applicant.fullName);
      await expect(quotaStatus).toContainText(`${index + 1} of 5 lifetime free unlocks used`);
      await expect(page.locator('a[href^="tel:"], a[href^="mailto:"]')).toHaveCount(0);
      await page.getByRole("link", { name: "Back to applicants" }).click();
    }

    await expect(page.getByTestId("unlocked-indicator")).toHaveCount(5);
    await cards.nth(5).getByRole("button", { name: "Unlock profile" }).click();
    await page.getByTestId("unlock-profile-btn").click();
    await expect(page.getByTestId("paywall-banner")).toBeVisible();
    await expect(headline).toHaveText(applicants[5].maskedName);
    await expect(quotaStatus).toContainText("5 of 5 lifetime free unlocks used");
    await page.getByTestId("upgrade-btn").click();
    await expect(page).toHaveURL(/\/employer\/billing(?:\?|$)/);

    await page.goto(`/employer/jobs/${JOB_ID}/applicants`);
    await cards.first().getByRole("button", { name: "Open profile" }).click();
    await expect(headline).toHaveText(applicants[0].fullName);
    await page.reload();
    await expect(headline).toHaveText(applicants[0].fullName);
    await expect(quotaStatus).toContainText("5 of 5 lifetime free unlocks used");
    await expect(page.getByTestId("unlock-profile-btn")).toHaveCount(0);
    await expect(page.getByTestId("paywall-banner")).toHaveCount(0);
    expect(unlockAttempts).toEqual(applicants.slice(0, 6).map(item => item.candidateProfileId));
  });

  test("3. Persists interview schedule, reschedule, completion and cancellation after reload", async ({ page }) => {
    await stubEmployerApplicantCrmBackend(page);
    await page.setViewportSize({ width: 390, height: 844 });
    await page.goto(`/employer/jobs/${JOB_ID}/applicants`);
    const interviewRequest = page.waitForRequest(
      (request) =>
        request.url().endsWith("/graphql") &&
        request.postDataJSON()?.operationName === "GetInterviews",
    );
    await page.getByTestId("applicant-card").first().getByRole("link", { name: "Interviews" }).click();
    await expect(page).toHaveURL(
      `/employer/interviews/${APPLICATION_ID}?organisationId=${EMPLOYER_ORG_ID}`,
    );
    const { query, variables } = (await interviewRequest).postDataJSON();
    expect(query).toMatch(/\$organisationId:\s*UUID!/);
    expect(query).toMatch(/\$applicationId:\s*UUID!/);
    expect(variables).toEqual({
      organisationId: EMPLOYER_ORG_ID,
      applicationId: APPLICATION_ID,
    });

    const workspace = page.locator('[data-testid="interview-workspace"]');
    await expect(workspace).toBeVisible({ timeout: 10_000 });

    const interviewCard = page.locator('[data-testid^="interview-card-"]').first();
    await expect(interviewCard).toBeVisible();
    await expect(page.locator('[data-testid^="interview-status-"]').first()).toContainText("SCHEDULED");
    await expect(interviewCard).toContainText("2026-10-20 15:30");
    await interviewCard.getByRole("button", { name: "Reschedule" }).click();
    await expect(page.getByTestId("reschedule-start-input")).toHaveValue("2026-10-20T15:30");
    await expect(page.getByTestId("submit-reschedule-btn")).toBeVisible();
    await page.setViewportSize({ width: 1280, height: 800 });
    await expect(page.getByTestId("submit-reschedule-btn")).toBeInViewport();
    await page.getByTestId("reschedule-start-input").fill("2026-10-20T16:30");
    await page.getByTestId("reschedule-end-input").fill("2026-10-20T17:30");
    await page.getByTestId("submit-reschedule-btn").click();
    const firstStatus = page.getByTestId("interview-status-interview-1");
    await expect(firstStatus).toHaveText("RESCHEDULED");
    await interviewCard.getByRole("button", { name: "Mark Complete" }).click();
    await page.getByTestId("complete-outcome-select").selectOption("PASSED");
    await page.getByTestId("submit-complete-btn").click();
    await expect(firstStatus).toHaveText("COMPLETED");

    await page.getByTestId("schedule-interview-btn").click();
    await page.getByTestId("schedule-start-input").fill("2026-10-21T15:30");
    await page.getByTestId("schedule-end-input").fill("2026-10-21T16:30");
    await page.getByTestId("submit-schedule-btn").click();
    const secondCard = page.getByTestId("interview-card-interview-2");
    await expect(secondCard).toBeVisible();
    await secondCard.getByRole("button", { name: "Cancel" }).click();
    await page.getByTestId("cancel-reason-input").fill("Fixture cancellation");
    await page.getByTestId("submit-cancel-btn").click();

    await expect(page.getByTestId("interview-status-interview-2")).toHaveText("CANCELLED");
    await page.reload();
    await expect(firstStatus).toHaveText("COMPLETED");
    await expect(page.getByTestId("interview-outcome-interview-1")).toContainText("PASSED");
    await expect(page.getByTestId("interview-status-interview-2")).toHaveText("CANCELLED");

  });

  test("4. Job Offer workspace opens from an applicant and supports the offer lifecycle", async ({ page }) => {
    await stubEmployerApplicantCrmBackend(page);
    await page.goto(`/employer/jobs/${JOB_ID}/applicants`);
    const offersRequest = page.waitForRequest(
      (request) =>
        request.url().endsWith("/graphql") &&
        request.postDataJSON()?.operationName === "GetJobOffers",
    );
    await page.getByRole("link", { name: "Offers", exact: true }).first().click();
    await expect(page).toHaveURL(
      `/employer/offers/${APPLICATION_ID}?organisationId=${EMPLOYER_ORG_ID}`,
    );
    expect((await offersRequest).postDataJSON().variables).toEqual({
      organisationId: EMPLOYER_ORG_ID,
      applicationId: APPLICATION_ID,
    });

    const workspace = page.locator('[data-testid="offers-workspace"]');
    await expect(workspace).toBeVisible({ timeout: 10_000 });

    await page.getByTestId("create-offer-button").click();
    await expect(page.getByTestId("confirm-create-offer-button")).toBeDisabled();
    await page.getByTestId("input-base-salary").fill("650000");
    await page.getByTestId("confirm-create-offer-button").click();

    const offerCard = page.locator('[data-offer-id="offer-created-2"]');
    const status = offerCard.getByTestId("offer-status-badge");
    await expect(status).toHaveText("DRAFT");
    await expect(offerCard.getByTestId("offer-compensation")).toContainText("Base: ₹6,50,000");

    await offerCard.getByTestId("send-offer-button").click();
    await page.getByTestId("confirm-send-offer-button").click();
    await expect(page.getByTestId("send-offer-modal")).toBeHidden();
    await expect(status).toHaveText("SENT");

    await offerCard.getByTestId("withdraw-offer-button").click();
    await page.getByTestId("confirm-withdraw-offer-button").click();
    await expect(status).toHaveText("WITHDRAWN");
  });

  test("5. Responsive check at mobile 390px viewport", async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await stubEmployerApplicantCrmBackend(page);
    await page.goto(`/employer/offers/${APPLICATION_ID}`);

    const workspace = page.locator('[data-testid="offers-workspace"]');
    await expect(workspace).toBeVisible({ timeout: 10_000 });

    const createBtn = page.locator('[data-testid="create-offer-button"]');
    await expect(createBtn).toBeEnabled();
    await createBtn.press("Enter");
    const dialog = page.getByRole("dialog", { name: "Create Job Offer" });
    await expect(dialog).toBeVisible();
    await expect(dialog.getByRole("button", { name: "Close" })).toBeFocused();
    const submit = page.getByTestId("confirm-create-offer-button");
    await submit.scrollIntoViewIfNeeded();
    await expect(submit).toBeInViewport();
    await page.keyboard.press("Escape");
    await expect(dialog).toBeHidden();
    await expect(createBtn).toBeFocused();
  });

  test("6. Saves an employer note, tag and stage and reads them back after reload", async ({ page }) => {
    const candidateProfileId = applicants[0].candidateProfileId;
    await stubEmployerApplicantCrmBackend(page);
    await stubCandidateRelationship(page, candidateProfileId);
    await page.goto(`/employer/candidates/${candidateProfileId}`);

    const notes = page.getByTestId("notes-section");
    await expect(notes.getByTestId("empty-notes")).toBeVisible();
    await notes.getByTestId("new-note-input").fill("Confirmed weekend availability");
    await notes.getByTestId("add-note-btn").click();
    await expect(notes.getByTestId("note-item")).toHaveText(/Confirmed weekend availability/);

    const tags = page.getByTestId("tags-section");
    await tags.getByTestId("tag-select").selectOption({ label: "Weekend availability" });
    await tags.getByTestId("assign-tag-btn").click();
    await expect(tags.getByTestId("tag-badge")).toContainText("Weekend availability");

    const stage = page.getByTestId("stage-selector");
    await stage.getByTestId("stage-select").selectOption("INTERVIEWING");
    await stage.getByTestId("stage-update-btn").click();
    await expect(stage.getByText("Current stage: INTERVIEWING")).toBeVisible();

    await page.reload();
    await expect(notes.getByTestId("note-item")).toContainText("Confirmed weekend availability");
    await expect(tags.getByTestId("tag-badge")).toContainText("Weekend availability");
    await expect(stage.getByTestId("stage-select")).toHaveValue("INTERVIEWING");
  });
});
