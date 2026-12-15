import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Apollo } from 'apollo-angular';
import { of, throwError } from 'rxjs';
import {
  MarketplaceReportsAndBlockReviewComponent,
  REPORT_MARKETPLACE_TARGET,
  BLOCK_CANDIDATE,
} from './marketplace-reports-and-block-review.component';

declare const vi: any;

describe('MarketplaceReportsAndBlockReviewComponent', () => {
  let component: MarketplaceReportsAndBlockReviewComponent;
  let fixture: ComponentFixture<MarketplaceReportsAndBlockReviewComponent>;
  let mockApollo: any;

  beforeEach(async () => {
    mockApollo = {
      mutate: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [MarketplaceReportsAndBlockReviewComponent],
      providers: [{ provide: Apollo, useValue: mockApollo }],
    }).compileComponents();

    fixture = TestBed.createComponent(MarketplaceReportsAndBlockReviewComponent);
    component = fixture.componentInstance;
  });

  it('should initialize and load mock queue items', () => {
    fixture.detectChanges();
    expect(component.vm().loading).toBe(false);
    expect(component.vm().reports.length).toBeGreaterThan(0);
    expect(component.vm().blocks.length).toBeGreaterThan(0);
  });

  it('should validate required fields before submitting a report', async () => {
    component.newReportTargetId = '';
    component.newReportReasonCode = '';

    await component.onReportSubmit();

    expect(component.vm().errorCode).toBe('VALIDATION_FAILED');
    expect(component.vm().error).toContain('Target ID and Reason Code are required');
    expect(mockApollo.mutate).not.toHaveBeenCalled();
  });

  it('should successfully submit a marketplace report and update the queue', async () => {
    mockApollo.mutate.mockReturnValue(
      of({
        data: {
          reportMarketplaceTarget: {
            isSuccess: true,
            status: 'Submitted',
            errorCode: null,
            errorMessage: null,
          },
        },
      }),
    );

    component.newReportTargetType = 'Organisation';
    component.newReportTargetId = '00000000-1111-2222-3333-444444444444';
    component.newReportReasonCode = 'HARASSMENT';
    component.newReportDetails = 'Employer demanded inappropriate off-platform payment.';

    await component.onReportSubmit();

    expect(mockApollo.mutate).toHaveBeenCalled();
    expect(component.vm().submitting).toBe(false);
    expect(component.vm().errorCode).toBe(null);
    expect(component.vm().successMessage).toContain('Report successfully submitted');
    expect(component.vm().reports[0].targetId).toBe('00000000-1111-2222-3333-444444444444');
    expect(component.vm().reports[0].reasonCode).toBe('HARASSMENT');
    expect(component.newReportTargetId).toBe('');
  });

  it('should handle report submission GraphQL error with stable code', async () => {
    const errorResponse = {
      graphQLErrors: [{ extensions: { code: 'FORBIDDEN' } }],
      message: 'Not authorized to report this target.',
    };
    mockApollo.mutate.mockReturnValue(throwError(() => errorResponse));

    component.newReportTargetType = 'Candidate';
    component.newReportTargetId = 'cand-123';
    component.newReportReasonCode = 'SPAM';

    await component.onReportSubmit();

    expect(component.vm().submitting).toBe(false);
    expect(component.vm().errorCode).toBe('FORBIDDEN');
    expect(component.vm().error).toBe('Not authorized to report this target.');
  });

  it('should toggle an existing block from Active to Inactive', async () => {
    mockApollo.mutate.mockReturnValue(
      of({
        data: {
          blockCandidate: {
            isSuccess: true,
            organisationId: 'org-1',
            candidateProfileId: 'cand-1',
            status: 'Inactive',
          },
        },
      }),
    );

    const activeBlock = {
      organisationId: 'org-1',
      candidateProfileId: 'cand-1',
      status: 'Active' as const,
      reason: 'Safety concern',
      updatedAt: '2026-10-24T00:00:00Z',
    };
    component.vm.update((s) => ({ ...s, blocks: [activeBlock] }));

    await component.onToggleBlock(activeBlock);

    expect(mockApollo.mutate).toHaveBeenCalled();
    const updated = component.vm().blocks.find((b) => b.organisationId === 'org-1');
    expect(updated?.status).toBe('Inactive');
    expect(component.vm().successMessage).toContain('Candidate block successfully unblocked');
  });

  it('should enforce a new block and add it to blocks list', async () => {
    mockApollo.mutate.mockReturnValue(
      of({
        data: {
          blockCandidate: {
            isSuccess: true,
            organisationId: 'org-2',
            candidateProfileId: 'cand-2',
            status: 'Active',
          },
        },
      }),
    );

    component.newBlockOrgId = 'org-2';
    component.newBlockCandidateId = 'cand-2';
    component.newBlockReason = 'Unsolicited harassment';

    await component.onApplyBlock('Block');

    expect(mockApollo.mutate).toHaveBeenCalled();
    expect(
      component.vm().blocks.some((b) => b.organisationId === 'org-2' && b.status === 'Active'),
    ).toBe(true);
    expect(component.vm().successMessage).toContain('Candidate block successfully blocked');
  });

  it('should mask identifiers properly for privacy', () => {
    expect(component.maskId('12345678-abcd-ef01-2345-6789abcdef01')).toBe('12345678…');
    expect(component.maskId('short')).toBe('short');
    expect(component.maskId('')).toBe('—');
  });
});
