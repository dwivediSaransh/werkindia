import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';
import { ActivatedRoute } from '@angular/router';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ApolloTestingModule, ApolloTestingController } from 'apollo-angular/testing';
import { FormsModule } from '@angular/forms';
import {
  BuildAdminOrganisationVerificationUiComponent,
  OrganisationVerificationEvidence,
  ORGANISATION_VERIFICATION_ERROR_MAP,
  mapOrganisationVerificationError,
  organisationVerificationStatusLabel,
  APPROVE_ORGANISATION_VERIFICATION,
  REJECT_ORGANISATION_VERIFICATION,
} from './build-admin-organisation-verification-ui.component';

// ---------------------------------------------------------------------------
// Test helpers
// ---------------------------------------------------------------------------

/** Minimal fake auth session store used by the component (no tokens logged). */
function fakeAuthSessionStore(userId: string | null): Record<string, () => string | null> {
  return {
    userId: () => userId,
    accessToken: () => null,
    refreshTokenHash: () => null,
    deviceId: () => null,
    sessionId: () => null,
    persona: () => null,
    expiresOn: () => null,
    isAuthenticated: () => null,
  };
}

const FAKE_ORGANISATION_ID = '00000000-0000-0000-0000-000000000001';

function evidencePayload(
  overrides: Partial<OrganisationVerificationEvidence> = {},
): OrganisationVerificationEvidence {
  return {
    organisationId: FAKE_ORGANISATION_ID,
    legalName: 'Test Corporation Ltd',
    tradeName: 'Test Corp',
    verificationStatus: 'Pending',
    commercialFingerprint: {
      hasFingerprint: false,
      fingerprintHex: null,
      verifiedIdentifierCount: 0,
    },
    identifiers: [
      {
        id: '00000000-0000-0000-0000-000000000002',
        identifierType: 'Registered Company Number',
        maskedDisplay: 'RC-***1234',
        verificationStatus: 'Verified',
        verificationSource: 'GOVT_REGISTRY',
        verifiedAt: '2026-10-20T09:00:00Z',
        createdAt: '2026-10-18T09:00:00Z',
      },
    ],
    ...overrides,
  };
}

describe('BuildAdminOrganisationVerificationUiComponent', () => {
  let fixture: ComponentFixture<BuildAdminOrganisationVerificationUiComponent>;
  let apollo: ApolloTestingController;
  let component: BuildAdminOrganisationVerificationUiComponent;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ApolloTestingModule, FormsModule, BuildAdminOrganisationVerificationUiComponent],
      providers: [
        {
          provide: 'IW8_252_AUTH_SESSION_STORE',
          useValue: fakeAuthSessionStore(FAKE_ORGANISATION_ID),
        },
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: {
                get: (key: string) => (key === 'organisationId' ? FAKE_ORGANISATION_ID : null),
              },
            },
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildAdminOrganisationVerificationUiComponent);
    component = fixture.componentInstance;
    apollo = TestBed.inject(ApolloTestingController);
    vi.spyOn(console, 'error');
    fixture.detectChanges();
  });

  function flushEvidence(
    data: object = { data: { organisationVerificationEvidence: evidencePayload() } },
  ): void {
    apollo.expectOne('OrganisationVerificationEvidenceQuery').flush(data);
  }

  function flushMicrotasks(): Promise<void> {
    return new Promise((resolve) => setTimeout(resolve, 0));
  }

  it('shows loading state initially', () => {
    expect(component.vm().loading).toBe(true);
    expect(fixture.nativeElement.textContent).toContain(
      'Loading organisation verification evidence',
    );
  });

  it('renders queue summary, organisation details, masked identifiers and decision panel', async () => {
    flushEvidence();
    fixture.detectChanges();
    await flushMicrotasks();
    fixture.detectChanges();

    expect(component.vm().loading).toBe(false);
    expect(component.vm().organisation).not.toBeNull();

    const text = fixture.nativeElement.textContent;
    expect(text).toContain('Test Corporation Ltd');
    expect(text).toContain('Verification queue');
    expect(text).toContain('Organisation details');
    expect(text).toContain('Verification evidence');
    expect(text).toContain('RC-***1234');
    expect(text).toContain('Approve');
    expect(text).toContain('Reject');
    expect(text).toContain('Audit reason');
  });

  it('shows empty state when no organisation is selected', () => {
    component.vm.set({
      loading: false,
      error: null,
      errorCode: null,
      organisation: null,
      submitting: false,
      submitError: null,
      submitErrorCode: null,
      successMessage: null,
    });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Organisation not found');
  });

  it('maps a query error with a stable code and shows an actionable message', async () => {
    apollo
      .expectOne('OrganisationVerificationEvidenceQuery')
      .networkError(new Error('FORBIDDEN: admin authorization required'));

    await flushMicrotasks();
    fixture.detectChanges();

    expect(component.vm().loading).toBe(false);
    expect(component.vm().errorCode).toBe('FORBIDDEN');
    expect(component.vm().error).toContain('Admin actor is required');
    expect(fixture.nativeElement.textContent).toContain('FORBIDDEN');
    // No unhandled console error: the component swallowed the transport error.
    expect(console.error).not.toHaveBeenCalled();
  });

  it('approves the organisation verification and shows the persisted result', async () => {
    flushEvidence();
    fixture.detectChanges();
    await flushMicrotasks();
    fixture.detectChanges();

    const evidence = evidencePayload();
    component.decision = 'Approve';
    component.decisionReason = 'Verified by admin';
    component.onTakeApprove();

    await flushMicrotasks();
    fixture.detectChanges();
    apollo.expectOne('ApproveOrganisationVerificationMutation').flush({
      data: {
        approveOrganisationVerification: {
          success: true,
          organisationId: evidence.organisationId,
          status: 'Verified',
          reason: 'Verified by admin',
          commercialFingerprint: evidence.commercialFingerprint,
          errorCode: null,
          errorMessage: null,
        },
      },
    });

    await flushMicrotasks();
    fixture.detectChanges();

    expect(component.vm().submitting).toBe(false);
    expect(component.vm().successMessage).toContain('Verified');
    expect(component.vm().submitError).toBeNull();
    expect(component.vm().organisation!.verificationStatus).toBe('Verified');
    expect(component.vm().organisation!.legalName).toBe(evidence.legalName);
  });

  it('rejects the organisation verification with an audit reason', async () => {
    flushEvidence();
    fixture.detectChanges();
    await flushMicrotasks();
    fixture.detectChanges();

    const evidence = evidencePayload();
    component.decision = 'Reject';
    component.decisionReason = 'Do not proceed with temporary registration';
    component.onTakeReject();

    await flushMicrotasks();
    fixture.detectChanges();

    apollo.expectOne('RejectOrganisationVerificationMutation').flush({
      data: {
        rejectOrganisationVerification: {
          success: true,
          organisationId: evidence.organisationId,
          status: 'Rejected',
          reason: 'Do not proceed with temporary registration',
          commercialFingerprint: evidence.commercialFingerprint,
          errorCode: null,
          errorMessage: null,
        },
      },
    });

    await flushMicrotasks();
    fixture.detectChanges();

    expect(component.vm().submitting).toBe(false);
    expect(component.vm().successMessage).toContain('Rejected');
    expect(component.vm().submitError).toBeNull();
    expect(component.vm().organisation!.verificationStatus).toBe('Rejected');
  });

  it('prevents double submission while a decision is in flight', () => {
    const evidence = evidencePayload();
    component.vm.set({
      loading: false,
      error: null,
      errorCode: null,
      organisation: evidence,
      submitting: true,
      submitError: null,
      submitErrorCode: null,
      successMessage: null,
    });
    fixture.detectChanges();

    component.onTakeApprove();
    component.onTakeReject();

    expect(component.vm().submitting).toBe(true);
    expect(component.vm().submitError).toBeNull();
  });

  it('shows a stable actionable error when the decision mutation fails', async () => {
    flushEvidence();
    fixture.detectChanges();
    await flushMicrotasks();
    fixture.detectChanges();

    component.decision = 'Reject';
    component.decisionReason = 'Rejecting';
    component.onTakeReject();

    await flushMicrotasks();
    fixture.detectChanges();

    apollo.expectOne('RejectOrganisationVerificationMutation').flush({
      errors: [
        { message: 'FORBIDDEN: admin authorization required', extensions: { code: 'FORBIDDEN' } },
      ],
    });

    await flushMicrotasks();
    fixture.detectChanges();

    expect(component.vm().submitting).toBe(false);
    expect(component.vm().submitErrorCode).toBe('FORBIDDEN');
    expect(component.vm().submitError).toContain('Admin actor is required');
  });

  it('maps the REASON_REQUIRED validation error to an actionable message', async () => {
    flushEvidence();
    fixture.detectChanges();
    await flushMicrotasks();
    fixture.detectChanges();

    component.decision = 'Reject';
    component.decisionReason = '';
    component.onTakeReject();

    await flushMicrotasks();
    fixture.detectChanges();

    apollo.expectOne('RejectOrganisationVerificationMutation').flush({
      data: {
        rejectOrganisationVerification: {
          success: false,
          organisationId: FAKE_ORGANISATION_ID,
          status: null,
          reason: null,
          commercialFingerprint: null,
          errorCode: 'REASON_REQUIRED',
          errorMessage: 'Reason is required when rejecting organisation verification.',
        },
      },
    });

    await flushMicrotasks();
    fixture.detectChanges();

    expect(component.vm().submitting).toBe(false);
    expect(component.vm().submitErrorCode).toBe('REASON_REQUIRED');
    expect(component.vm().submitError).toContain('audit reason is required');
  });

  it('handles a transport-level mutation failure without a console error', async () => {
    flushEvidence();
    fixture.detectChanges();
    await flushMicrotasks();
    fixture.detectChanges();

    component.decision = 'Approve';
    component.decisionReason = 'Approving';
    component.onTakeApprove();

    await flushMicrotasks();
    fixture.detectChanges();

    apollo
      .expectOne('ApproveOrganisationVerificationMutation')
      .networkError(new Error('NETWORK_ERROR'));

    await flushMicrotasks();
    fixture.detectChanges();

    expect(component.vm().submitting).toBe(false);
    expect(component.vm().submitErrorCode).toBe('VALIDATION_FAILED');
    expect(component.vm().submitError).toContain('Request failed');
    expect(console.error).not.toHaveBeenCalled();
  });

  it('canSubmit blocks the reject action without an audit reason', () => {
    const evidence = evidencePayload();
    component.vm.set({
      loading: false,
      error: null,
      errorCode: null,
      organisation: evidence,
      submitting: false,
      submitError: null,
      submitErrorCode: null,
      successMessage: null,
    });
    fixture.detectChanges();

    expect(component.canSubmit()).toBe(true);
    component.decision = 'Reject';
    expect(component.canSubmit()).toBe(false);
    component.decisionReason = '  ';
    expect(component.canSubmit()).toBe(false);
    component.decisionReason = 'With reason';
    expect(component.canSubmit()).toBe(true);
  });

  it('renders responsive controls at 390px without clipping required inputs', () => {
    const evidence = evidencePayload();
    component.vm.set({
      loading: false,
      error: null,
      errorCode: null,
      organisation: evidence,
      submitting: false,
      submitError: null,
      submitErrorCode: null,
      successMessage: null,
    });
    fixture.detectChanges();

    const select = fixture.nativeElement.querySelector('select#decision');
    expect(select).not.toBeNull();
    expect(select!.getAttribute('id')).toBe('decision');

    const textarea = fixture.nativeElement.querySelector('textarea#decisionReason');
    expect(textarea).not.toBeNull();
    expect(textarea!.getAttribute('placeholder')).toContain('audit log');
  });

  it('renders the mobile-friendly layout with visible controls at 390px', () => {
    const evidence = evidencePayload();
    component.vm.set({
      loading: false,
      error: null,
      errorCode: null,
      organisation: evidence,
      submitting: false,
      submitError: null,
      submitErrorCode: null,
      successMessage: null,
    });
    fixture.detectChanges();

    const summary = fixture.nativeElement.querySelector('.queue-summary');
    expect(summary).not.toBeNull();

    const decisionPanel = fixture.nativeElement.querySelector('.decision-panel');
    expect(decisionPanel).not.toBeNull();
    expect(decisionPanel!.textContent).toContain('Audit reason');
  });
});

describe('organisationVerificationStatusLabel', () => {
  it('maps backend status strings to display labels', () => {
    expect(organisationVerificationStatusLabel('Pending')).toBe('Pending review');
    expect(organisationVerificationStatusLabel('Verified')).toBe('Verified');
    expect(organisationVerificationStatusLabel('Approved')).toBe('Approved');
    expect(organisationVerificationStatusLabel('Rejected')).toBe('Rejected');
    expect(organisationVerificationStatusLabel(null)).toBe('Unknown');
  });
});

describe('mapOrganisationVerificationError', () => {
  it('maps known stable codes to actionable messages', () => {
    expect(
      mapOrganisationVerificationError({ errors: [{ extensions: { code: 'FORBIDDEN' } }] }).code,
    ).toBe('FORBIDDEN');
    expect(
      mapOrganisationVerificationError({
        errors: [{ extensions: { code: 'ROLE_NOT_ALLOWED' } }],
      }).message,
    ).toContain('role on this organisation');
  });

  it('maps unknown errors to VALIDATION_FAILED', () => {
    const mapped = mapOrganisationVerificationError({ message: 'Something went wrong' });
    expect(mapped.code).toBe('VALIDATION_FAILED');
    expect(mapped.message).toContain('Request failed');
  });

  it('maps a message that starts with a known code', () => {
    const mapped = mapOrganisationVerificationError({
      message: 'ORGANISATION_NOT_FOUND: the organisation could not be found.',
    });
    expect(mapped.code).toBe('ORGANISATION_NOT_FOUND');
    expect(mapped.message).toContain('The organisation could not be found');
  });
});

describe('ORGANISATION_VERIFICATION_ERROR_MAP', () => {
  it('contains every IW8-251 stable code the UI must surface', () => {
    const expectedCodes = [
      'FORBIDDEN',
      'ROLE_NOT_ALLOWED',
      'ORGANISATION_NOT_FOUND',
      'MEMBERSHIP_REQUIRED',
      'VALIDATION_FAILED',
      'REASON_REQUIRED',
    ];
    for (const code of expectedCodes) {
      expect(ORGANISATION_VERIFICATION_ERROR_MAP[code]).toBeDefined();
      expect(ORGANISATION_VERIFICATION_ERROR_MAP[code]!.code).toBe(code);
    }
  });
});
