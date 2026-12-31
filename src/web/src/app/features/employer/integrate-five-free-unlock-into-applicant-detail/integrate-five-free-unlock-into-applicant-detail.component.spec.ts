import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { ApolloTestingController, ApolloTestingModule } from 'apollo-angular/testing';
import { BehaviorSubject } from 'rxjs';
import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';
import { IntegrateFiveFreeUnlockIntoApplicantDetailComponent } from './integrate-five-free-unlock-into-applicant-detail.component';

describe('Applicant unlock detail', () => {
  const jobPostingId = '11111111-1111-1111-1111-111111111111';
  const candidateProfileId = '22222222-2222-2222-2222-222222222222';
  const variables = { jobPostingId, candidateProfileId };
  const params = new BehaviorSubject(
    convertToParamMap({ id: jobPostingId, candidateId: candidateProfileId }),
  );
  const locked = {
    displayName: 'Candidate 22222222',
    alreadyUnlocked: false,
    freeLimit: 5,
    freeUsed: 4,
    freeRemaining: 1,
  };
  let apollo: ApolloTestingController;

  beforeEach(() => {
    params.next(convertToParamMap({ id: jobPostingId, candidateId: candidateProfileId }));
    TestBed.configureTestingModule({
      imports: [ApolloTestingModule, IntegrateFiveFreeUnlockIntoApplicantDetailComponent],
      providers: [provideRouter([]), { provide: ActivatedRoute, useValue: { paramMap: params } }],
    });
    apollo = TestBed.inject(ApolloTestingController);
  });

  afterEach(() => apollo.verify());

  async function readBack(result: typeof locked) {
    const query = await vi.waitFor(() => apollo.expectOne('ApplicantUnlockAccess'));
    expect(query.operation.variables).toEqual(variables);
    query.flush({ data: { jobApplicantAccess: result } });
  }

  it('stays masked until the authoritative read-back confirms the fifth unlock', async () => {
    const fixture = TestBed.createComponent(IntegrateFiveFreeUnlockIntoApplicantDetailComponent);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('[data-testid="loading-skeleton"]')).toBeTruthy();
    await readBack(locked);
    await vi.waitFor(() => expect(fixture.componentInstance.loading()).toBe(false));
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Use one free unlock');

    const action = fixture.componentInstance.unlock();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('[data-testid="unlock-profile-btn"]').disabled).toBe(
      true,
    );
    await fixture.componentInstance.unlock();
    const mutation = apollo.expectOne('UnlockJobApplicant');
    expect(mutation.operation.variables).toEqual(variables);
    mutation.flush({
      data: {
        unlockJobApplicant: {
          success: true,
          freeLimit: 5,
          freeUsed: 5,
          freeRemaining: 0,
          paywallRequired: false,
          errorCode: null,
        },
      },
    });
    await readBack({
      ...locked,
      alreadyUnlocked: true,
      displayName: 'Fixture applicant',
      freeUsed: 5,
      freeRemaining: 0,
    });
    await action;
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Fixture applicant');
    expect(fixture.nativeElement.textContent).toContain('5 of 5 lifetime free unlocks used');
    expect(fixture.nativeElement.querySelector('a[href^="tel:"], a[href^="mailto:"]')).toBeNull();
    expect(fixture.nativeElement.querySelector('[data-testid="unlock-profile-btn"]')).toBeNull();
  });

  it('shows the confirmed sixth-applicant paywall without disclosing the profile', async () => {
    const fixture = TestBed.createComponent(IntegrateFiveFreeUnlockIntoApplicantDetailComponent);
    fixture.detectChanges();
    await readBack({ ...locked, freeUsed: 5, freeRemaining: 0 });
    await vi.waitFor(() => expect(fixture.componentInstance.loading()).toBe(false));
    const action = fixture.componentInstance.unlock();
    apollo.expectOne('UnlockJobApplicant').flush({
      data: {
        unlockJobApplicant: {
          success: false,
          freeLimit: 5,
          freeUsed: 5,
          freeRemaining: 0,
          paywallRequired: true,
          errorCode: 'PAYWALL_REQUIRED',
        },
      },
    });
    await action;
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain(locked.displayName);
    expect(fixture.nativeElement.querySelector('[data-testid="paywall-banner"]')).toBeTruthy();
    expect(fixture.nativeElement.querySelector('[data-testid="unlocked-badge"]')).toBeNull();
  });

  it('reopens an unlocked applicant with an exhausted quota and no mutation', async () => {
    const fixture = TestBed.createComponent(IntegrateFiveFreeUnlockIntoApplicantDetailComponent);
    fixture.detectChanges();
    await readBack({
      ...locked,
      alreadyUnlocked: true,
      displayName: 'Fixture applicant',
      freeUsed: 5,
      freeRemaining: 0,
    });
    await vi.waitFor(() => expect(fixture.componentInstance.loading()).toBe(false));
    fixture.detectChanges();
    await fixture.componentInstance.unlock();

    expect(fixture.nativeElement.textContent).toContain('Fixture applicant');
    expect(fixture.nativeElement.querySelector('[data-testid="unlocked-badge"]')).toBeTruthy();
    expect(fixture.nativeElement.querySelector('[data-testid="paywall-banner"]')).toBeNull();
    apollo.expectNone('UnlockJobApplicant');
  });

  it('clears previously displayed identity when navigation to a different applicant fails', async () => {
    const fixture = TestBed.createComponent(IntegrateFiveFreeUnlockIntoApplicantDetailComponent);
    fixture.detectChanges();
    await readBack({ ...locked, alreadyUnlocked: true, displayName: 'Fixture applicant' });
    await vi.waitFor(() => expect(fixture.componentInstance.loading()).toBe(false));

    params.next(convertToParamMap({ id: jobPostingId, candidateId: 'different-candidate' }));
    apollo.expectOne('ApplicantUnlockAccess').networkError(new Error('Fixture network error'));
    await vi.waitFor(() => expect(fixture.componentInstance.loading()).toBe(false));
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).not.toContain('Fixture applicant');
    expect(fixture.nativeElement.querySelector('[data-testid="error-state"]')).toBeTruthy();
  });
});
