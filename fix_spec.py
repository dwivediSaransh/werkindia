import re

path = "src/web/src/app/features/employer/build-employer-billing-and-subscription-page/build-employer-billing-and-subscription-page.component.spec.ts"
with open(path, 'r') as f:
    content = f.read()

# Fix 1: "handles loading error gracefully" - add delay after flush
old1 = """      // Flush with error for plans
      plansObs.flush({
        errors: [{ message: 'GRAPHQL_ERROR: Failed to fetch plans' }],
      });
      subscriptionObs.flush({ data: { getSubscription: null } });
      usageObs.flush({ data: { getUsage: null } });

      await fixture.whenStable();
      fixture.detectChanges();"""
new1 = """      // Flush with error for plans
      plansObs.flush({
        errors: [{ message: 'GRAPHQL_ERROR: Failed to fetch plans' }],
      });
      subscriptionObs.flush({ data: { getSubscription: null } });
      usageObs.flush({ data: { getUsage: null } });

      // Wait for Promise.all rejection and catch handler
      await new Promise(resolve => setTimeout(resolve, 50));
      fixture.detectChanges();"""
content = content.replace(old1, new1)

# Fix 2: "creates checkout session" - call onUpgradeToPlan first, then expectOne
old2 = """    it('creates checkout session and redirects to checkout URL', async () => {
      // Mock the checkout session creation
      const checkoutObs = apolloTesting.expectOne('CreateCheckoutSession');
      checkoutObs.flush({
        data: {
          createCheckoutSession: {
            checkoutUrl: 'https://checkout.example.com/session_123',
            sessionId: 'sess_123',
            providerSessionId: 'prov_123',
            success: true,
            errorCode: null,
            errorMessage: null,
          },
        },
      });

      // Call the method
      await component.onUpgradeToPlan('plan-1');"""
new2 = """    it('creates checkout session and redirects to checkout URL', async () => {
      // Start the upgrade (it will wait for the mutation response)
      const upgradePromise = component.onUpgradeToPlan('plan-1');

      // Expect and flush the mutation
      const checkoutObs = apolloTesting.expectOne('CreateCheckoutSession');
      checkoutObs.flush({
        data: {
          createCheckoutSession: {
            checkoutUrl: 'https://checkout.example.com/session_123',
            sessionId: 'sess_123',
            providerSessionId: 'prov_123',
            success: true,
            errorCode: null,
            errorMessage: null,
          },
        },
      });

      await upgradePromise;"""
content = content.replace(old2, new2)

# Fix 3: "handles upgrade error gracefully" - call onUpgradeToPlan first, then expectOne
old3 = """    it('handles upgrade error gracefully', async () => {
      // Mock the checkout session creation with error
      const checkoutObs = apolloTesting.expectOne('CreateCheckoutSession');
      checkoutObs.flush({
        errors: [{ message: 'GRAPHQL_ERROR: Invalid plan code' }],
      });

      // Call the method
      await component.onUpgradeToPlan('invalid-plan');"""
new3 = """    it('handles upgrade error gracefully', async () => {
      // Start the upgrade (it will wait for the mutation response)
      const upgradePromise = component.onUpgradeToPlan('invalid-plan');

      // Expect and flush the mutation with error
      const checkoutObs = apolloTesting.expectOne('CreateCheckoutSession');
      checkoutObs.flush({
        errors: [{ message: 'GRAPHQL_ERROR: Invalid plan code' }],
      });

      await upgradePromise;"""
content = content.replace(old3, new3)

# Fix 4: "changes plan and reloads data" - call onChangePlan first, then expectOne
old4 = """    it('changes plan and reloads data', async () => {
      // Mock the change plan mutation
      const changePlanObs = apolloTesting.expectOne('ChangePlan');
      changePlanObs.flush({
        data: {
          changePlan: {
            id: 'sub-1',
            planId: 'plan-2',
            planCode: 'YEARLY',
            planName: 'Yearly Plan',
            status: 'Active',
            currentPeriodStart: '2024-02-01T00:00:00Z',
            currentPeriodEnd: '2025-01-31T23:59:59Z',
            cancelAtPeriodEnd: false,
            createdAt: '2024-02-01T00:00:00Z',
          },
        },
      });

      // Also mock the subsequent data reload calls
      const plansReloadObs = apolloTesting.expectOne('GetPlans');
      const subscriptionReloadObs = apolloTesting.expectOne('GetSubscription');
      const usageReloadObs = apolloTesting.expectOne('GetUsage');

      // Flush the change plan mutation
      await component.onChangePlan();"""
new4 = """    it('changes plan and reloads data', async () => {
      // Start the plan change (it will wait for the mutation response)
      const changePlanPromise = component.onChangePlan();

      // Expect and flush the change plan mutation
      const changePlanObs = apolloTesting.expectOne('ChangePlan');
      changePlanObs.flush({
        data: {
          changePlan: {
            id: 'sub-1',
            planId: 'plan-2',
            planCode: 'YEARLY',
            planName: 'Yearly Plan',
            status: 'Active',
            currentPeriodStart: '2024-02-01T00:00:00Z',
            currentPeriodEnd: '2025-01-31T23:59:59Z',
            cancelAtPeriodEnd: false,
            createdAt: '2024-02-01T00:00:00Z',
          },
        },
      });

      // Expect and flush the subsequent data reload calls
      const plansReloadObs = apolloTesting.expectOne('GetPlans');
      const subscriptionReloadObs = apolloTesting.expectOne('GetSubscription');
      const usageReloadObs = apolloTesting.expectOne('GetUsage');

      await changePlanPromise;"""
content = content.replace(old4, new4)

# Fix 5: "cancels subscription and reloads data" - call onCancelSubscription first, then expectOne
old5 = """    it('cancels subscription and reloads data', async () => {
      // Mock window.confirm to return true
      vi.spyOn(window, 'confirm').mockReturnValue(true);

      // Mock the cancel subscription mutation
      const cancelObs = apolloTesting.expectOne('CancelSubscription');
      cancelObs.flush({
        data: {
          cancelSubscription: true,
        },
      });

      // Also mock the subsequent data reload calls
      const plansReloadObs = apolloTesting.expectOne('GetPlans');
      const subscriptionReloadObs = apolloTesting.expectOne('GetSubscription');
      const usageReloadObs = apolloTesting.expectOne('GetUsage');

      // Flush the cancel operation
      await component.onCancelSubscription();"""
new5 = """    it('cancels subscription and reloads data', async () => {
      // Mock window.confirm to return true
      vi.spyOn(window, 'confirm').mockReturnValue(true);

      // Start the cancellation (it will wait for the mutation response)
      const cancelPromise = component.onCancelSubscription();

      // Expect and flush the cancel subscription mutation
      const cancelObs = apolloTesting.expectOne('CancelSubscription');
      cancelObs.flush({
        data: {
          cancelSubscription: true,
        },
      });

      // Expect and flush the subsequent data reload calls
      const plansReloadObs = apolloTesting.expectOne('GetPlans');
      const subscriptionReloadObs = apolloTesting.expectOne('GetSubscription');
      const usageReloadObs = apolloTesting.expectOne('GetUsage');

      await cancelPromise;"""
content = content.replace(old5, new5)

with open(path, 'w') as f:
    f.write(content)

print("Test file updated successfully")