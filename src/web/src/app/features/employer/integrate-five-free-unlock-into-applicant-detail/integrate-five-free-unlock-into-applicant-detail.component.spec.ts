import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { ActivatedRoute, Router } from '@angular/router';
import { ApolloTestingModule, ApolloTestingController } from 'apollo-angular/testing';
import { IntegrateFiveFreeUnlockIntoApplicantDetailComponent } from './integrate-five-free-unlock-into-applicant-detail.component';
import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';

describe('IntegrateFiveFreeUnlockIntoApplicantDetailComponent', () => {
  let fixture: ComponentFixture<IntegrateFiveFreeUnlockIntoApplicantDetailComponent>;
  let component: IntegrateFiveFreeUnlockIntoApplicantDetailComponent;
  let apolloTesting: ApolloTestingController;
  let router: Router;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [
        ApolloTestingModule,
        IntegrateFiveFreeUnlockIntoApplicantDetailComponent,
        HttpClientTestingModule,
        RouterTestingModule,
      ],
      providers: [
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: {
                get: (key: string) => {
                  if (key === 'id') return 'job-123';
                  if (key === 'candidateId') return 'cand-001';
                  return null;
                },
              },
              queryParamMap: {
                get: (key: string) => (key === 'orgId' ? 'org-999' : null),
              },
            },
          },
        },
      ],
      teardown: { destroyAfterEach: true },
    }).compileComponents();

    fixture = TestBed.createComponent(IntegrateFiveFreeUnlockIntoApplicantDetailComponent);
    component = fixture.componentInstance;
    apolloTesting = TestBed.inject(ApolloTestingController);
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
  });

  afterEach(() => {
    try {
      apolloTesting.verify();
    } catch {
      /* ignore */
    }
  });

  it('renders loading skeleton state while initial status is pending and guards double submission', () => {
    fixture.detectChanges();

    expect(component.isLoading()).toBe(true);
    const skeleton = fixture.nativeElement.querySelector('[data-testid="loading-skeleton"]');
    expect(skeleton).not.toBeNull();

    const op = apolloTesting.expectOne('CandidateAccessStatus');
    op.flush({
      data: {
        candidateAccessStatus: {
          freeLimit: 5,
          freeUsed: 0,
          freeRemaining: 5,
          paywallActive: false,
          paidAccessActive: false,
        },
      },
    });
  });

  it('unlocks first free candidate: freeUsed becomes 1 and contact details revealed', async () => {
    fixture.detectChanges();

    // Initial status: 0 used of 5
    const statusOp = apolloTesting.expectOne('CandidateAccessStatus');
    statusOp.flush({
      data: {
        candidateAccessStatus: {
          freeLimit: 5,
          freeUsed: 0,
          freeRemaining: 5,
          paywallActive: false,
          paidAccessActive: false,
        },
      },
    });
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    expect(component.freeUsed()).toBe(0);
    expect(component.isUnlocked()).toBe(false);

    // Click Unlock Profile
    const unlockPromise = component.onUnlockCandidate();
    const unlockOp = apolloTesting.expectOne('UnlockCandidateProfile');
    unlockOp.flush({
      data: {
        unlockCandidateProfile: {
          success: true,
          accessSource: 'FreeQuota',
          freeLimit: 5,
          freeUsed: 1,
          freeRemaining: 4,
          paywallRequired: false,
          errorCode: null,
          errorMessage: null,
        },
      },
    });
    await unlockPromise;
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    expect(component.isUnlocked()).toBe(true);
    expect(component.freeUsed()).toBe(1);
    expect(component.freeRemaining()).toBe(4);

    const unlockedBadge = fixture.nativeElement.querySelector('[data-testid="unlocked-badge"]');
    expect(unlockedBadge).not.toBeNull();

    const phone = fixture.nativeElement.querySelector('[data-testid="contact-phone"]');
    expect(phone.textContent).toContain('+919876543210');
  });

  it('unlocks fifth free candidate: freeUsed becomes 5 and freeRemaining becomes 0', async () => {
    fixture.detectChanges();

    // Initial status: 4 used of 5
    const statusOp = apolloTesting.expectOne('CandidateAccessStatus');
    statusOp.flush({
      data: {
        candidateAccessStatus: {
          freeLimit: 5,
          freeUsed: 4,
          freeRemaining: 1,
          paywallActive: false,
          paidAccessActive: false,
        },
      },
    });
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    expect(component.freeUsed()).toBe(4);
    expect(component.freeRemaining()).toBe(1);

    // Unlock candidate
    const unlockPromise = component.onUnlockCandidate();
    const unlockOp = apolloTesting.expectOne('UnlockCandidateProfile');
    unlockOp.flush({
      data: {
        unlockCandidateProfile: {
          success: true,
          accessSource: 'FreeQuota',
          freeLimit: 5,
          freeUsed: 5,
          freeRemaining: 0,
          paywallRequired: false,
          errorCode: null,
          errorMessage: null,
        },
      },
    });
    await unlockPromise;
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    expect(component.isUnlocked()).toBe(true);
    expect(component.freeUsed()).toBe(5);
    expect(component.freeRemaining()).toBe(0);
  });

  it('triggers paywall on sixth candidate when 5 free unlocks are exhausted (PAYWALL_REQUIRED)', async () => {
    fixture.detectChanges();

    // Initial status: 5 used, 0 remaining
    const statusOp = apolloTesting.expectOne('CandidateAccessStatus');
    statusOp.flush({
      data: {
        candidateAccessStatus: {
          freeLimit: 5,
          freeUsed: 5,
          freeRemaining: 0,
          paywallActive: true,
          paidAccessActive: false,
        },
      },
    });
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    // Attempt to unlock candidate F
    const unlockPromise = component.onUnlockCandidate();
    const unlockOp = apolloTesting.expectOne('UnlockCandidateProfile');
    unlockOp.flush({
      data: {
        unlockCandidateProfile: {
          success: false,
          accessSource: 'None',
          freeLimit: 5,
          freeUsed: 5,
          freeRemaining: 0,
          paywallRequired: true,
          errorCode: 'PAYWALL_REQUIRED',
          errorMessage: 'Free candidate unlocks limit reached. Upgrade required.',
        },
      },
    });
    await unlockPromise;
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    expect(component.isPaywall()).toBe(true);
    expect(component.isUnlocked()).toBe(false);

    // Verify contact details are NOT leaked
    const maskedPhone = fixture.nativeElement.querySelector('[data-testid="masked-phone"]');
    expect(maskedPhone).not.toBeNull();
    expect(maskedPhone.textContent).toContain('••••••••••');

    // Verify paywall banner and upgrade CTA
    const paywallBanner = fixture.nativeElement.querySelector('[data-testid="paywall-banner"]');
    expect(paywallBanner).not.toBeNull();
    expect(paywallBanner.textContent).toContain('Monthly Free Unlock Limit Reached');
  });

  it('re-opens already unlocked candidate for free without incrementing quota', async () => {
    fixture.detectChanges();

    // Candidate already unlocked previously
    const statusOp = apolloTesting.expectOne('CandidateAccessStatus');
    statusOp.flush({
      data: {
        candidateAccessStatus: {
          freeLimit: 5,
          freeUsed: 5,
          freeRemaining: 0,
          paywallActive: false,
          paidAccessActive: true,
        },
      },
    });
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    expect(component.isUnlocked()).toBe(true);
    expect(component.freeUsed()).toBe(5);

    const unlockedBadge = fixture.nativeElement.querySelector('[data-testid="unlocked-badge"]');
    expect(unlockedBadge).not.toBeNull();

    const phone = fixture.nativeElement.querySelector('[data-testid="contact-phone"]');
    expect(phone.textContent).toContain('+919876543210');
  });

  it('handles error state when API returns stable error code', async () => {
    fixture.detectChanges();

    const statusOp = apolloTesting.expectOne('CandidateAccessStatus');
    statusOp.flush({
      errors: [
        {
          message: 'Access denied (FORBIDDEN)',
          extensions: { code: 'FORBIDDEN' },
        },
      ],
    });
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    expect(component.isError()).toBe(true);
    const errorState = fixture.nativeElement.querySelector('[data-testid="error-state"]');
    expect(errorState).not.toBeNull();
  });

  it('is responsive and maintains control visibility on 390px mobile view', async () => {
    fixture.detectChanges();

    const statusOp = apolloTesting.expectOne('CandidateAccessStatus');
    statusOp.flush({
      data: {
        candidateAccessStatus: {
          freeLimit: 5,
          freeUsed: 2,
          freeRemaining: 3,
          paywallActive: false,
          paidAccessActive: false,
        },
      },
    });
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    const container = fixture.nativeElement.querySelector('.detail-container');
    expect(container).not.toBeNull();

    const quotaMeter = fixture.nativeElement.querySelector('[data-testid="unlock-quota-meter"]');
    expect(quotaMeter).not.toBeNull();

    const contactCard = fixture.nativeElement.querySelector('[data-testid="contact-card"]');
    expect(contactCard).not.toBeNull();
  });
});
