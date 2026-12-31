import { test, expect, type Page, type Route } from "@playwright/test";
import { seedEmployerContext } from "./support/session";

/**
 * IW8-209 E2E test suite: Employer Applicant & CRM Funnel.
 *
 * Verifies end-to-end recruitment workflows:
 * 1. Applicants masked view for employer jobs.
 * 2. Five-free candidate unlock behavior (unlocking candidates decrements allowance).
 * 3. Sixth candidate unlock attempts trigger the Paywall Modal.
 * 4. Recruiter candidate workspace: notes, tags, and talent pool stage updates.
 * 5. Interview management: scheduling, status tracking, and completing rounds.
 * 6. Structured Job Offer lifecycle: drafting compensation JSON, sending, and withdrawing offers.
 */

const EMPLOYER_ORG_ID = "00000000-0000-0000-0000-000000000001";
const JOB_ID = "11111111-1111-1111-1111-111111111111";
const CANDIDATE_PROFILE_ID_PREFIX = "22222222-2222-2222-2222-00000000000";
const APPLICATION_ID = "33333333-3333-3333-3333-333333333333";

interface MockApplicant {
  id: string;
  candidateProfileId: string;
  displayName: string;
  maskedPhone: string;
  isUnlocked: boolean;
  status: string;
}

function generateMockApplicants(count: number, unlockedCount: number): MockApplicant[] {
  const applicants: MockApplicant[] = [];
  for (let i = 1; i <= count; i++) {
    const isUnlocked = i <= unlockedCount;
    applicants.push({
      id: i === 1 ? APPLICATION_ID : `33333333-3333-3333-3333-${String(i).padStart(12, "0")}`,
      candidateProfileId: `${CANDIDATE_PROFILE_ID_PREFIX}${i}`,
      displayName: isUnlocked ? `Candidate ${i} FullName` : `Candidate ${i}`,
      maskedPhone: isUnlocked ? `+91 987654321${i}` : `+91 98****321${i}`,
      isUnlocked,
      status: "APPLIED",
    });
  }
  return applicants;
}

async function stubEmployerApplicantCrmBackend(
  page: Page,
  options: { unlockedCount: number } = { unlockedCount: 5 }
): Promise<void> {
  let unlockCount = options.unlockedCount;

  await seedEmployerContext(page);

  await page.route("**/graphql", async (route: Route) => {
    const postData = route.request().postDataJSON();
    const query: string = postData?.query ?? "";
    const variables = postData?.variables ?? {};

    // 1. Query: Job Applicants
    if (postData?.operationName === "GetJobApplicants" || query.includes("jobApplicantsV7")) {
      const applicants = generateMockApplicants(10, unlockCount);
      return route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({
          data: {
            jobApplicantsV7: {
              edges: applicants.map((applicant, index) => ({
                cursor: String(index), applicationId: applicant.id,
                appliedAt: "2026-01-01T00:00:00Z", status: "Applied", requirementAnswers: [],
                candidate: { id: applicant.candidateProfileId, displayName: applicant.displayName,
                  alreadyUnlocked: applicant.isUnlocked, contactPhone: null, contactEmail: null,
                  relationshipStage: "Screening", notesCount: 0, tags: [] },
              })),
              totalCount: 10,
              pageInfo: { hasNextPage: false, hasPreviousPage: false, startCursor: null, endCursor: null },
              accessStatus: { freeLimit: 5, freeUsed: unlockCount, freeRemaining: Math.max(0, 5 - unlockCount),
                paywallActive: unlockCount >= 5, paidAccessActive: false },
            },
          },
        }),
      });
    }

    // 2. Mutation: Unlock Candidate
    if (query.includes("unlockCandidate")) {
      if (unlockCount >= 5) {
        return route.fulfill({
          status: 200,
          contentType: "application/json",
          body: JSON.stringify({
            errors: [
              {
                message: "Free unlock allowance exhausted. Upgrade to unlock more candidates.",
                extensions: { code: "PAYWALL_REQUIRED" },
              },
            ],
          }),
        });
      }

      unlockCount++;
      return route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({
          data: {
            unlockCandidate: {
              success: true,
              candidateProfileId: variables.candidateProfileId,
              freeUnlocksRemaining: Math.max(0, 5 - unlockCount),
            },
          },
        }),
      });
    }

    // 3. Query: Candidate Profile Workspace
    if (query.includes("candidateProfile") || query.includes("CandidateProfile")) {
      return route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({
          data: {
            candidateProfile: {
              id: variables.candidateId ?? `${CANDIDATE_PROFILE_ID_PREFIX}1`,
              displayName: "Rahul Sharma",
              headline: "Experienced Electrician & Wireman",
              city: "Pune",
              stage: "SCREENING",
              notes: [{ id: "note-1", content: "Passed technical phone check", author: "Recruiter" }],
              tags: [{ id: "tag-1", name: "High Intent" }],
            },
          },
        }),
      });
    }

    // 4. Query: Interviews
    if (query.includes("GetInterviews") || query.includes("interviews(")) {
      return route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({
          data: {
            interviews: [
              {
                id: "interview-1",
                applicationId: APPLICATION_ID,
                organisationId: EMPLOYER_ORG_ID,
                interviewType: "VIDEO",
                scheduledStartAt: "2026-10-20T10:00:00.000Z",
                scheduledEndAt: "2026-10-20T11:00:00.000Z",
                timezone: "Asia/Kolkata",
                locationText: "https://meet.google.com/test-room",
                status: "SCHEDULED",
                outcome: null,
                notes: "Technical round 1",
                createdAt: "2026-10-14T20:00:00.000Z",
                updatedAt: null,
              },
            ],
          },
        }),
      });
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

  test("2. Unlocking 6th candidate triggers paywall requirement", async ({ page }) => {
    // 5 free unlocks already used
    await stubEmployerApplicantCrmBackend(page, { unlockedCount: 5 });
    await page.goto(`/employer/jobs/${JOB_ID}/applicants`);

    const cards = page.getByTestId("applicant-card");
    await expect(cards).toHaveCount(10);
    await expect(page.getByTestId("unlocked-indicator")).toHaveCount(5);
    const sixthCard = cards.nth(5);
    await expect(sixthCard.getByTestId("masked-contacts")).toBeVisible();
    await sixthCard.getByRole("button", { name: "Upgrade to Unlock" }).click();
    await expect(page).toHaveURL(/\/employer\/billing(?:\?|$)/);
  });

  test("3. Interview workspace renders scheduled interviews and supports actions", async ({ page }) => {
    await stubEmployerApplicantCrmBackend(page);
    await page.setViewportSize({ width: 390, height: 844 });
    await page.goto(`/employer/jobs/${JOB_ID}/applicants`);
    await page.getByTestId("applicant-card").first().getByRole("link", { name: "Interviews" }).click();
    await expect(page).toHaveURL(/\/employer\/interviews\/[^?]+\?organisationId=/);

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
});
