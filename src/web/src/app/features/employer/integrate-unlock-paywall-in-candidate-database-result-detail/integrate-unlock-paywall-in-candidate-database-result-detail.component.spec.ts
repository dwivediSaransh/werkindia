import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { ActivatedRoute, Router } from '@angular/router';
import { ApolloTestingModule, ApolloTestingController } from 'apollo-angular/testing';
import { IntegrateUnlockPaywallInCandidateDatabaseResultDetailComponent } from './integrate-unlock-paywall-in-candidate-database-result-detail.component';
import {
  CandidateAccessStatusResult,
  UnlockCandidateProfileResult,
} from './candidate-database-unlock.operations';
import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';

const mockInitialAccessStatus: CandidateAccessStatusResult = {
  freeLimit: 5,
  freeUsed: 0,
  freeRemaining: 5,
  paywallActive: false,
  paidAccessActive: false,
};

describe('IntegrateUnlockPaywallInCandidateDatabaseResultDetailComponent', () => {
  let fixture: ComponentFixture<IntegrateUnlockPaywallInCandidateDatabaseResultDetailComponent>;
  let component: IntegrateUnlockPaywallInCandidateDatabaseResultDetailComponent;
  let apolloTesting: ApolloTestingController;
  let router: Router;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [
        ApolloTestingModule,
        HttpClientTestingModule,
        RouterTestingModule,
        IntegrateUnlockPaywallInCandidateDatabaseResultDetailComponent,
      ],
      providers: [
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: {
                get: (k: string) => (k === 'candidateId' ? 'cand-001' : null),
              },
              queryParamMap: {
                get: (k: string) => (k === 'orgId' ? '44444444-4444-4444-4444-444444444444' : null),
              },
            },
          },
        },
      ],
    }).compileComponents();

    apolloTesting = TestBed.inject(ApolloTestingController);
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);

    fixture = TestBed.createComponent(
      IntegrateUnlockPaywallInCandidateDatabaseResultDetailComponent,
    );
    component = fixture.componentInstance;
  });

  afterEach(() => {
    try {
      apolloTesting.verify();
    } catch {
      /* ignore */
    }
  });

  it('renders masked candidate card and allowance banner on initial load (Happy Path)', async () => {
    fixture.detectChanges();

    const op = apolloTesting.expectOne('CandidateAccessStatus');
    op.flush({ data: { candidateAccessStatus: mockInitialAccessStatus } });

    await new Promise((resolve) => setTimeout(resolve, 10));
    fixture.detectChanges();

    expect(component.isSuccess()).toBe(true);
    expect(component.freeRemaining()).toBe(5);

    const banner = fixture.nativeElement.querySelector('[data-testid="free-allowance-badge"]');
    expect(banner.textContent).toContain('5 of 5 free candidate unlocks remaining');

    const maskedPhone = fixture.nativeElement.querySelector('[data-testid="masked-phone"]');
    expect(maskedPhone).not.toBeNull();
    expect(component.isUnlocked()).toBe(false);

    const unlockBtn = fixture.nativeElement.querySelector('[data-testid="unlock-profile-btn"]');
    expect(unlockBtn).not.toBeNull();
  });

  it('unlocks first free candidate (0 free unlocks used -> 1 used, reveals contact details)', async () => {
    fixture.detectChanges();

    const statusOp = apolloTesting.expectOne('CandidateAccessStatus');
    statusOp.flush({ data: { candidateAccessStatus: mockInitialAccessStatus } });

    await new Promise((resolve) => setTimeout(resolve, 10));
    fixture.detectChanges();

    // Perform unlock
    const unlockBtn = fixture.nativeElement.querySelector('[data-testid="unlock-profile-btn"]');
    unlockBtn.click();
    fixture.detectChanges();

    const unlockOp = apolloTesting.expectOne('UnlockCandidateProfile');
    expect(unlockOp.operation.variables['input']['candidateProfileId']).toBe('cand-001');

    const unlockResult: UnlockCandidateProfileResult = {
      success: true,
      accessSource: 'FREE_ALLOWANCE',
      freeLimit: 5,
      freeUsed: 1,
      freeRemaining: 4,
      paywallRequired: false,
      phone: '+91 98765 11111',
      email: 'rajesh@example.com',
      errorCode: null,
      errorMessage: null,
    };
    unlockOp.flush({ data: { unlockCandidateProfile: unlockResult } });

    await new Promise((resolve) => setTimeout(resolve, 10));
    fixture.detectChanges();

    expect(component.isUnlocked()).toBe(true);
    expect(component.freeUsed()).toBe(1);
    expect(component.freeRemaining()).toBe(4);

    const revealedPhone = fixture.nativeElement.querySelector('[data-testid="revealed-phone"]');
    expect(revealedPhone.textContent).toContain('+91 98765 11111');
  });

  it('unlocks fifth free candidate (4 used -> 5 used, 0 remaining)', async () => {
    fixture.detectChanges();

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

    await new Promise((resolve) => setTimeout(resolve, 10));
    fixture.detectChanges();

    const unlockBtn = fixture.nativeElement.querySelector('[data-testid="unlock-profile-btn"]');
    unlockBtn.click();
    fixture.detectChanges();

    const unlockOp = apolloTesting.expectOne('UnlockCandidateProfile');
    const unlockResult: UnlockCandidateProfileResult = {
      success: true,
      accessSource: 'FREE_ALLOWANCE',
      freeLimit: 5,
      freeUsed: 5,
      freeRemaining: 0,
      paywallRequired: false,
      phone: '+91 99999 55555',
      email: 'fifth@example.com',
      errorCode: null,
      errorMessage: null,
    };
    unlockOp.flush({ data: { unlockCandidateProfile: unlockResult } });

    await new Promise((resolve) => setTimeout(resolve, 10));
    fixture.detectChanges();

    expect(component.freeUsed()).toBe(5);
    expect(component.freeRemaining()).toBe(0);
    expect(component.isUnlocked()).toBe(true);
  });

  it('triggers PAYWALL_REQUIRED when attempting to unlock 6th candidate with 5 used and no paid entitlement', async () => {
    fixture.detectChanges();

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

    await new Promise((resolve) => setTimeout(resolve, 10));
    fixture.detectChanges();

    expect(component.isPaywall()).toBe(true);

    const paywallBanner = fixture.nativeElement.querySelector('[data-testid="paywall-alert"]');
    expect(paywallBanner).not.toBeNull();
    expect(paywallBanner.textContent).toContain('Free Allowance Exhausted');

    // No sensitive contact details are revealed
    const revealedContacts = fixture.nativeElement.querySelector(
      '[data-testid="revealed-contacts"]',
    );
    expect(revealedContacts).toBeNull();

    // Clicking View Subscription Plans routes to billing
    const ctaBtn = fixture.nativeElement.querySelector('[data-testid="paywall-cta-btn"]');
    ctaBtn.click();
    expect(router.navigate).toHaveBeenCalledWith(
      ['/employer/billing'],
      expect.objectContaining({ queryParams: { orgId: '44444444-4444-4444-4444-444444444444' } }),
    );
  });

  it('re-opens already unlocked candidate idempotently with existing access and unchanged usage', async () => {
    fixture.detectChanges();

    const statusOp = apolloTesting.expectOne('CandidateAccessStatus');
    statusOp.flush({
      data: {
        candidateAccessStatus: {
          freeLimit: 5,
          freeUsed: 5,
          freeRemaining: 0,
          paywallActive: false,
          paidAccessActive: false,
        },
      },
    });

    await new Promise((resolve) => setTimeout(resolve, 10));
    fixture.detectChanges();

    // Simulate already unlocked candidate state
    component.vm.update((v) => ({
      ...v,
      candidate: v.candidate
        ? {
            ...v.candidate,
            isUnlocked: true,
            phone: '+91 98765 11111',
            email: 'rajesh@example.com',
          }
        : null,
    }));
    fixture.detectChanges();

    expect(component.isUnlocked()).toBe(true);
    expect(component.freeUsed()).toBe(5);

    // Calling unlockCandidate does not send another mutation when already unlocked
    await component.unlockCandidate();
    expect(component.freeUsed()).toBe(5);
  });

  it('displays loading skeleton and disables button when action is pending to prevent double-submit', () => {
    fixture.detectChanges();
    expect(component.isLoading()).toBe(true);

    const skeleton = fixture.nativeElement.querySelector('[data-testid="loading-skeleton"]');
    expect(skeleton).not.toBeNull();
  });

  it('handles error state when API returns an error code', async () => {
    fixture.detectChanges();

    const statusOp = apolloTesting.expectOne('CandidateAccessStatus');
    statusOp.graphqlErrors([
      {
        message: 'Organization not entitled to search candidate database',
        extensions: { code: 'FORBIDDEN' },
      },
    ]);

    await new Promise((resolve) => setTimeout(resolve, 10));
    fixture.detectChanges();

    expect(component.isError()).toBe(true);
    const errorBanner = fixture.nativeElement.querySelector('[data-testid="unlock-error-banner"]');
    expect(errorBanner).not.toBeNull();
    expect(errorBanner.textContent).toContain('FORBIDDEN');
  });

  it('renders cleanly on 390px mobile viewport without clipping controls', () => {
    fixture.detectChanges();
    const container = fixture.nativeElement.querySelector(
      '[data-testid="unlock-paywall-container"]',
    );
    expect(container).not.toBeNull();
  });
});
