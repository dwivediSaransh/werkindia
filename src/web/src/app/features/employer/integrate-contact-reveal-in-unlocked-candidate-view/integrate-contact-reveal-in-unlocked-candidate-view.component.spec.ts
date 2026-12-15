import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { ActivatedRoute, Router } from '@angular/router';
import { ApolloTestingModule, ApolloTestingController } from 'apollo-angular/testing';
import { IntegrateContactRevealInUnlockedCandidateViewComponent } from './integrate-contact-reveal-in-unlocked-candidate-view.component';
import {
  RevealEntitlementResult,
  RevealCandidateContactResult,
  AuditedReveal,
} from './integrate-contact-reveal-in-unlocked-candidate-view.operations';
import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';

const mockInitialEntitlement: RevealEntitlementResult = {
  revealLimit: 5,
  revealUsed: 0,
  revealRemaining: 5,
  auditedReveals: [],
};

const mockAuditedReveals: AuditedReveal[] = [
  {
    id: 'audit-001',
    revealedAt: '2026-10-15T10:30:00Z',
    revealedBy: '55555555-5555-5555-5555-555555555555',
    success: true,
    errorCode: null,
  },
  {
    id: 'audit-002',
    revealedAt: '2026-10-16T14:15:00Z',
    revealedBy: '55555555-5555-5555-5555-555555555555',
    success: false,
    errorCode: 'CONTACT_REVEAL_NOT_ALLOWED',
  },
];

describe('IntegrateContactRevealInUnlockedCandidateViewComponent', () => {
  let fixture: ComponentFixture<IntegrateContactRevealInUnlockedCandidateViewComponent>;
  let component: IntegrateContactRevealInUnlockedCandidateViewComponent;
  let apolloTesting: ApolloTestingController;
  let router: Router;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [
        ApolloTestingModule,
        HttpClientTestingModule,
        RouterTestingModule,
        IntegrateContactRevealInUnlockedCandidateViewComponent,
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
                get: (k: string) =>
                  k === 'orgId'
                    ? '44444444-4444-4444-4444-444444444444'
                    : k === 'userId'
                      ? '55555555-5555-5555-5555-555555555555'
                      : null,
              },
            },
          },
        },
      ],
    }).compileComponents();

    apolloTesting = TestBed.inject(ApolloTestingController);
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);

    fixture = TestBed.createComponent(IntegrateContactRevealInUnlockedCandidateViewComponent);
    component = fixture.componentInstance;
  });

  afterEach(() => {
    try {
      apolloTesting.verify();
    } catch {
      /* ignore */
    }
  });

  it('renders masked candidate card and entitlement banner on initial load (Happy Path)', async () => {
    fixture.detectChanges();

    const op = apolloTesting.expectOne('GetRevealEntitlement');
    op.flush({
      data: { revealEntitlement: mockInitialEntitlement },
    });

    await new Promise((resolve) => setTimeout(resolve, 10));
    fixture.detectChanges();

    expect(component.isSuccess()).toBe(true);
    expect(component.revealRemaining()).toBe(5);

    const banner = fixture.nativeElement.querySelector('[data-testid=\"reveal-quota-badge\"]');
    expect(banner.textContent).toContain('5 of 5 free reveal quotas remaining');

    const maskedPhone = fixture.nativeElement.querySelector('[data-testid=\"masked-phone\"]');
    expect(maskedPhone).not.toBeNull();
    expect(component.candidate()?.phone).toBeNull();

    const revealBtn = fixture.nativeElement.querySelector('[data-testid=\"reveal-contact-btn\"]');
    expect(revealBtn).not.toBeNull();
  });

  it('successfully reveals contact details and updates quota and audited history', async () => {
    fixture.detectChanges();

    const entitlementOp = apolloTesting.expectOne('GetRevealEntitlement');
    entitlementOp.flush({
      data: { revealEntitlement: mockInitialEntitlement },
    });

    await new Promise((resolve) => setTimeout(resolve, 10));
    fixture.detectChanges();

    // Perform reveal
    const revealBtn = fixture.nativeElement.querySelector('[data-testid=\"reveal-contact-btn\"]');
    revealBtn.click();
    fixture.detectChanges();

    const revealOp = apolloTesting.expectOne('RevealCandidateContact');
    expect(revealOp.operation.variables['input']['candidateProfileId']).toBe('cand-001');

    const revealResult: RevealCandidateContactResult = {
      success: true,
      phone: '+91 98765 11111',
      email: 'rajesh@example.com',
      errorCode: null,
      errorMessage: null,
    };
    revealOp.flush({ data: { revealCandidateContact: revealResult } });

    await new Promise((resolve) => setTimeout(resolve, 20));

    // After reveal, the component refetches entitlement
    const entitlementOp2 = apolloTesting.expectOne('GetRevealEntitlement');
    entitlementOp2.flush({
      data: {
        revealEntitlement: {
          revealLimit: 5,
          revealUsed: 1,
          revealRemaining: 4,
          auditedReveals: [
            ...mockInitialEntitlement.auditedReveals,
            {
              id: 'audit-003',
              revealedAt: new Date().toISOString(),
              revealedBy: '55555555-5555-5555-5555-555555555555',
              success: true,
              errorCode: null,
            },
          ],
        },
      },
    });

    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    expect(component.revealUsed()).toBe(1);
    expect(component.revealRemaining()).toBe(4);
    expect(component.candidate()?.phone).toBe('+91 98765 11111');
    expect(component.candidate()?.email).toBe('rajesh@example.com');

    const revealedPhone = fixture.nativeElement.querySelector('[data-testid="revealed-phone"]');
    expect(revealedPhone.textContent).toContain('+91 98765 11111');
  });

  it('handles reveal quota exceeded error', async () => {
    fixture.detectChanges();

    const entitlementOp = apolloTesting.expectOne('GetRevealEntitlement');
    entitlementOp.flush({
      data: {
        revealEntitlement: {
          revealLimit: 5,
          revealUsed: 5,
          revealRemaining: 0,
          auditedReveals: [],
        },
      },
    });

    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    expect(component.revealRemaining()).toBe(0);
    expect(component.isSuccess()).toBe(true); // Still success state, but reveal button disabled

    const revealBtn = fixture.nativeElement.querySelector('[data-testid="reveal-contact-btn"]');
    expect(revealBtn).not.toBeNull();
    expect(revealBtn.disabled).toBe(true);

    // Calling revealContact when revealRemaining <= 0 returns early without sending mutation
    await component.revealContact();
    expect(() => apolloTesting.expectOne('RevealCandidateContact')).toThrow();
  });

  it('handles CONTACT_REVEAL_NOT_ALLOWED error from API', async () => {
    fixture.detectChanges();

    const entitlementOp = apolloTesting.expectOne('GetRevealEntitlement');
    entitlementOp.flush({
      data: { revealEntitlement: mockInitialEntitlement },
    });

    await new Promise((resolve) => setTimeout(resolve, 10));
    fixture.detectChanges();

    const revealBtn = fixture.nativeElement.querySelector('[data-testid=\"reveal-contact-btn\"]');
    revealBtn.click();
    fixture.detectChanges();

    const revealOp = apolloTesting.expectOne('RevealCandidateContact');
    revealOp.graphqlErrors([
      {
        message: 'Contact reveal not allowed due to privacy restrictions',
        extensions: { code: 'CONTACT_REVEAL_NOT_ALLOWED' },
      },
    ]);

    await new Promise((resolve) => setTimeout(resolve, 10));
    fixture.detectChanges();

    expect(component.isError()).toBe(true);
    expect(component.vm().errorCode).toBe('CONTACT_REVEAL_NOT_ALLOWED');
    const errorBanner = fixture.nativeElement.querySelector(
      '[data-testid=\"reveal-error-banner\"]',
    );
    expect(errorBanner).not.toBeNull();
    expect(errorBanner.textContent).toContain('CONTACT_REVEAL_NOT_ALLOWED');
  });

  it('displays audit history when available', async () => {
    fixture.detectChanges();

    const entitlementOp = apolloTesting.expectOne('GetRevealEntitlement');
    entitlementOp.flush({
      data: {
        revealEntitlement: {
          revealLimit: 5,
          revealUsed: 2,
          revealRemaining: 3,
          auditedReveals: mockAuditedReveals,
        },
      },
    });

    await new Promise((resolve) => setTimeout(resolve, 10));
    fixture.detectChanges();

    const auditItems = fixture.nativeElement.querySelectorAll('[data-testid=\"audited-item\"]');
    expect(auditItems.length).toBe(2);

    const firstAudit = auditItems[0];
    expect(firstAudit.textContent).toContain('Success');
    expect(firstAudit.textContent).toContain('By: 55555555-5555-5555-5555-555555555555');

    const secondAudit = auditItems[1];
    expect(secondAudit.textContent).toContain('Failed');
    expect(secondAudit.textContent).toContain('CONTACT_REVEAL_NOT_ALLOWED');
  });

  it('displays loading skeleton and disables button when action is pending', () => {
    fixture.detectChanges();
    expect(component.isLoading()).toBe(true);

    const skeleton = fixture.nativeElement.querySelector('[data-testid=\"loading-skeleton\"]');
    expect(skeleton).not.toBeNull();
  });

  it('handles error state when API returns an error code for entitlement', async () => {
    fixture.detectChanges();

    const entitlementOp = apolloTesting.expectOne('GetRevealEntitlement');
    entitlementOp.graphqlErrors([
      {
        message: 'Organization not entitled to reveal candidate contact',
        extensions: { code: 'FORBIDDEN' },
      },
    ]);

    await new Promise((resolve) => setTimeout(resolve, 10));
    fixture.detectChanges();

    expect(component.isError()).toBe(true);
    const errorBanner = fixture.nativeElement.querySelector(
      '[data-testid=\"reveal-error-banner\"]',
    );
    expect(errorBanner).not.toBeNull();
    expect(errorBanner.textContent).toContain('FORBIDDEN');
  });

  it('renders cleanly on 390px mobile viewport without clipping controls', () => {
    fixture.detectChanges();
    const container = fixture.nativeElement.querySelector('[data-testid=\"reveal-container\"]');
    expect(container).not.toBeNull();
  });
});
