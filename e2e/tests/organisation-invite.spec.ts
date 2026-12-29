import { expect, test, type Page } from "@playwright/test";
import { seedEmployerContext } from "./support/session";

const id = "22222222-2222-4222-8222-222222222222";
const orgId = "00000000-0000-0000-0000-000000000001";

async function stubTeam(page: Page, allowed = true) {
  await seedEmployerContext(page);
  let pending = true;
  let invites = 0;
  let accepts = 0;
  await page.route("**/graphql", async (route) => {
    const body = route.request().postDataJSON();
    const query: string = body?.query ?? "";
    const json = (data: unknown) => route.fulfill({ json: data });
    if (query.includes("pendingInvitations")) {
      if (!allowed) return json({ errors: [{ message: "Only Owners and Admins may list pending invitations.", extensions: { code: "ROLE_NOT_ALLOWED" } }] });
      return json({ data: { pendingInvitations: pending ? [{
        id, organisationId: orgId, invitedByUserAccountId: "00000000-0000-0000-0000-000000000098",
        inviteeIdentifierType: "Email", role: "Viewer",
        status: "Pending", expiresAt: new Date(Date.now() + 60000).toISOString(),
        createdAt: "2026-01-01T12:00:00Z",
      }] : [] } });
    }
    if (query.includes("inviteMember(")) {
      const input = body.variables.input;
      expect(input).toMatchObject({ organisationId: orgId, role: "Viewer", inviteeIdentifierType: "Email" });
      expect(input.inviteeIdentifierHash).toHaveLength(32);
      expect(JSON.stringify(input)).not.toContain("@");
      invites++;
      return json({ data: { inviteMember: { isSuccess: true, invitationId: id, errorCode: null, errorMessage: null } } });
    }
    if (query.includes("revokeInvitation(")) {
      expect(body.variables.input.invitationId).toBe(id);
      pending = false;
      return json({ data: { revokeInvitation: { isSuccess: true, errorCode: null, errorMessage: null } } });
    }
    if (query.includes("acceptInvitation(")) {
      expect(body.variables.input).toMatchObject({ invitationId: id, acceptedByUserAccountId: "00000000-0000-0000-0000-000000000099" });
      accepts++;
      return json({ data: { acceptInvitation: { isSuccess: true, errorCode: null } } });
    }
    return json({ data: {} });
  });
  return { invites: () => invites, accepts: () => accepts };
}

async function openInvite(page: Page) {
  await page.goto("/employer/team-invitation");
  await expect(page.getByRole("heading", { name: "Manage Team" })).toBeVisible();
  await page.getByRole("button", { name: /Invite Member/ }).click();
  await page.getByLabel("Identifier type").selectOption("Email");
}

test.describe("IndiaWorks Organisation Invitation Flow", () => {
  test("owner creates a shareable invitation for a team member", async ({ page }) => {
    const fixture = await stubTeam(page);
    await openInvite(page);
    await page.getByLabel("Identifier value").fill("newmember@example.invalid");
    await page.getByRole("combobox", { name: /^Role/ }).selectOption("Viewer");
    await page.getByRole("button", { name: "Send invitation" }).click();
    await expect(page.getByRole("heading", { name: "Invitation created" })).toBeVisible();
    await expect(page.getByRole("link", { name: "Open invitation link" })).toHaveAttribute("href", `/employer/accept-invitation/${id}`);
    expect(fixture.invites()).toBe(1);
  });

  test("owner sees pending invitations without recipient contacts or credential material", async ({ page }) => {
    await stubTeam(page);
    await page.goto("/employer/team-invitation");
    await expect(page.getByRole("heading", { name: "Pending invitations" })).toBeVisible();
    const invitation = page.locator(".invitation-item");
    await expect(invitation).toHaveCount(1);
    await expect(invitation).toContainText("Role: Viewer");
    await expect(invitation).toContainText("Email");
    await expect(invitation).not.toContainText(/@|token|hash/i);
  });

  test("owner can revoke a pending invitation", async ({ page }) => {
    await stubTeam(page);
    await page.goto("/employer/team-invitation");
    await page.getByRole("button", { name: "Revoke", exact: true }).click();
    await expect(page.getByRole("alertdialog")).toBeVisible();
    await page.getByRole("button", { name: "Revoke invitation" }).click();
    await expect(page.getByText("No pending invitations.")).toBeVisible();
    await expect(page.getByRole("status")).toContainText("Invitation revoked.");
  });

  test("recruiter cannot access invite functionality", async ({ page }) => {
    await stubTeam(page, false);
    await page.goto("/employer/team-invitation");
    await expect(page.getByRole("heading", { name: "Manage Team" })).toBeVisible();
    await expect(page.getByRole("alert")).toContainText(/Owners and Admins/);
    await expect(page.getByRole("button", { name: /Invite Member/ })).toHaveCount(0);
  });

  test("invitee accepts using the verified account on the invitation", async ({ page }) => {
    const fixture = await stubTeam(page);
    await page.goto(`/employer/accept-invitation/${id}`);
    await expect(page.getByRole("heading", { name: "Join organisation" })).toBeVisible();
    await page.getByRole("button", { name: "Accept invitation" }).click();
    await expect(page).toHaveURL(/\/employer\?invitation=accepted$/);
    expect(fixture.accepts()).toBe(1);
  });

  test("invitation form rejects missing and invalid email input", async ({ page }) => {
    const fixture = await stubTeam(page);
    await openInvite(page);
    const send = page.getByRole("button", { name: "Send invitation" });
    await expect(send).toBeDisabled();
    await page.getByLabel("Identifier value").fill("not-an-email");
    await expect(page.getByRole("alert")).toContainText(/valid email address/);
    await expect(send).toBeDisabled();
    expect(fixture.invites()).toBe(0);
  });

  test("role selector allows delegated roles and excludes Owner", async ({ page }) => {
    await stubTeam(page);
    await openInvite(page);
    await expect(page.getByRole("combobox", { name: /^Role/ }).locator("option"))
      .toHaveText(["Admin", "Recruiter", "Viewer", "Billing Admin"]);
  });

  test("team invitation form is reachable on mobile", async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await stubTeam(page);
    await openInvite(page);
    for (const control of [
      page.getByLabel("Identifier value"), page.getByRole("combobox", { name: /^Role/ }),
      page.getByRole("button", { name: "Send invitation" }),
    ]) {
      await expect(control).toBeVisible();
      const box = await control.boundingBox();
      expect(box).not.toBeNull();
      expect(box!.x).toBeGreaterThanOrEqual(0);
      expect(box!.x + box!.width).toBeLessThanOrEqual(390.5);
    }
  });
});
