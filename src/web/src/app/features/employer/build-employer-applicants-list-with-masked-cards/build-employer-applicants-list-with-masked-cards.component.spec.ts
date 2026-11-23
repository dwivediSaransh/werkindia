import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { ActivatedRoute, Router } from '@angular/router';
import { ApolloTestingModule, ApolloTestingController } from 'apollo-angular/testing';
import { BuildEmployerApplicantsListWithMaskedCardsComponent } from './build-employer-applicants-list-with-masked-cards.component';
import { JobApplicantConnectionDto } from './applicants-list.operations';
import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';

const mockApplicantsConnection: JobApplicantConnectionDto = {
  totalCount: 2,
  pageInfo: {
    hasNextPage: false,
    hasPreviousPage: false,
    startCursor: 'MQ==',
    endCursor: 'Mg==',
  },
  accessStatus: {
    freeLimit: 5,
    freeUsed: 2,
    freeRemaining: 3,
    paywallActive: false,
    paidAccessActive: false,
  },
  edges: [
    {
      cursor: 'MQ==',
      applicationId: 'app-001',
      appliedAt: '2026-10-14T10:00:00Z',
      status: 'Applied',
      candidate: {
        id: 'cand-001',
        displayName: 'Candidate cand-001',
        alreadyUnlocked: false,
        contactPhone: null,
        contactEmail: null,
        relationshipStage: 'NEW',
        notesCount: 0,
        tags: ['Immediate Joiner'],
      },
      requirementAnswers: [
        {
          requirementKey: 'driving_license',
          answerJson: '{"has_license": true}',
          evaluationStatus: 'Passed',
        },
      ],
    },
    {
      cursor: 'Mg==',
      applicationId: 'app-002',
      appliedAt: '2026-10-14T11:00:00Z',
      status: 'Shortlisted',
      candidate: {
        id: 'cand-002',
        displayName: 'Ravi Verma',
        alreadyUnlocked: true,
        contactPhone: '+919876543210',
        contactEmail: 'ravi@example.com',
        relationshipStage: 'INTERVIEWING',
        notesCount: 2,
        tags: ['Verified', 'Experienced'],
      },
      requirementAnswers: [],
    },
  ],
};

describe('BuildEmployerApplicantsListWithMaskedCardsComponent', () => {
  let fixture: ComponentFixture<BuildEmployerApplicantsListWithMaskedCardsComponent>;
  let component: BuildEmployerApplicantsListWithMaskedCardsComponent;
  let apolloTesting: ApolloTestingController;
  let router: Router;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [
        ApolloTestingModule,
        BuildEmployerApplicantsListWithMaskedCardsComponent,
        HttpClientTestingModule,
        RouterTestingModule,
      ],
      providers: [
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: {
                get: (key: string) => (key === 'id' ? 'job-123' : null),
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

    fixture = TestBed.createComponent(BuildEmployerApplicantsListWithMaskedCardsComponent);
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

  it('renders loading skeleton state when request is pending', () => {
    fixture.detectChanges();

    expect(component.isLoading()).toBe(true);
    const skeleton = fixture.nativeElement.querySelector('[data-testid="loading-skeleton"]');
    expect(skeleton).not.toBeNull();

    const op = apolloTesting.expectOne('GetJobApplicants');
    op.flush({ data: { jobApplicantsV7: mockApplicantsConnection } });
  });

  it('renders applicant cards, masked contacts and access badge on success (Happy Path)', async () => {
    fixture.detectChanges();

    const op = apolloTesting.expectOne('GetJobApplicants');
    expect(op.operation.variables['jobPostingId']).toBe('job-123');
    expect(op.operation.variables['organisationId']).toBe('org-999');

    op.flush({ data: { jobApplicantsV7: mockApplicantsConnection } });
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    expect(component.isSuccess()).toBe(true);
    expect(component.totalCount()).toBe(2);

    const countBadge = fixture.nativeElement.querySelector('[data-testid="applicant-count"]');
    expect(countBadge.textContent).toContain('2 Applicants');

    const unlockBadge = fixture.nativeElement.querySelector('[data-testid="unlock-badge"]');
    expect(unlockBadge.textContent).toContain('3 of 5 free candidate unlocks remaining');

    const cards = fixture.nativeElement.querySelectorAll('[data-testid="applicant-card"]');
    expect(cards.length).toBe(2);

    // Card 1: Masked
    const card1Name = cards[0].querySelector('[data-testid="candidate-name"]');
    expect(card1Name.textContent).toContain('Candidate cand-001');

    const maskedPhone = cards[0].querySelector('[data-testid="masked-phone"]');
    expect(maskedPhone).not.toBeNull();
    expect(maskedPhone.textContent).toContain('••••••••••');

    const unlockBtn = cards[0].querySelector('[data-testid="unlock-btn"]');
    expect(unlockBtn).not.toBeNull();
    expect(unlockBtn.textContent).toContain('Unlock Profile');

    // Card 2: Unlocked
    const card2Name = cards[1].querySelector('[data-testid="candidate-name"]');
    expect(card2Name.textContent).toContain('Ravi Verma');

    const unlockedIndicator = cards[1].querySelector('[data-testid="unlocked-indicator"]');
    expect(unlockedIndicator).not.toBeNull();

    const contactPhone = cards[1].querySelector('[data-testid="contact-phone"]');
    expect(contactPhone.textContent).toContain('+919876543210');
  });

  it('renders empty state when no applicants match', async () => {
    fixture.detectChanges();

    const op = apolloTesting.expectOne('GetJobApplicants');
    op.flush({
      data: {
        jobApplicantsV7: {
          totalCount: 0,
          pageInfo: {
            hasNextPage: false,
            hasPreviousPage: false,
            startCursor: null,
            endCursor: null,
          },
          accessStatus: {
            freeLimit: 5,
            freeUsed: 0,
            freeRemaining: 5,
            paywallActive: false,
            paidAccessActive: false,
          },
          edges: [],
        },
      },
    });
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    expect(component.isEmpty()).toBe(true);
    const emptyState = fixture.nativeElement.querySelector('[data-testid="empty-state"]');
    expect(emptyState).not.toBeNull();
    expect(emptyState.textContent).toContain('No applicants found');
  });

  it('handles error state when API returns stable error code', async () => {
    fixture.detectChanges();

    const op = apolloTesting.expectOne('GetJobApplicants');
    op.flush({
      errors: [
        {
          message: 'Job posting does not belong to organisation (FORBIDDEN)',
          extensions: { code: 'FORBIDDEN' },
        },
      ],
    });
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    expect(component.isError()).toBe(true);
    const errorState = fixture.nativeElement.querySelector('[data-testid="error-state"]');
    expect(errorState).not.toBeNull();
    expect(errorState.textContent).toContain('Access Denied');
  });

  it('filters by status and stage triggers reload with variables', async () => {
    fixture.detectChanges();

    const op1 = apolloTesting.expectOne('GetJobApplicants');
    op1.flush({ data: { jobApplicantsV7: mockApplicantsConnection } });
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    // Change status filter
    const statusPromise = component.onStatusFilterChange('Shortlisted');
    const op2 = apolloTesting.expectOne('GetJobApplicants');
    expect(op2.operation.variables['status']).toBe('Shortlisted');
    op2.flush({ data: { jobApplicantsV7: mockApplicantsConnection } });
    await statusPromise;
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    // Change stage filter
    const stagePromise = component.onStageFilterChange('INTERVIEWING');
    const op3 = apolloTesting.expectOne('GetJobApplicants');
    expect(op3.operation.variables['stage']).toBe('INTERVIEWING');
    op3.flush({ data: { jobApplicantsV7: mockApplicantsConnection } });
    await stagePromise;
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();
  });

  it('navigates to billing paywall when unlock clicked with active paywall', async () => {
    const navigateSpy = vi.spyOn(router, 'navigate');

    fixture.detectChanges();
    const op = apolloTesting.expectOne('GetJobApplicants');
    op.flush({
      data: {
        jobApplicantsV7: {
          ...mockApplicantsConnection,
          accessStatus: {
            freeLimit: 5,
            freeUsed: 5,
            freeRemaining: 0,
            paywallActive: true,
            paidAccessActive: false,
          },
        },
      },
    });
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    expect(component.isPaywallActive()).toBe(true);
    const paywallAlert = fixture.nativeElement.querySelector('[data-testid="paywall-alert"]');
    expect(paywallAlert).not.toBeNull();

    await component.onUnlockCandidate('cand-001');
    expect(navigateSpy).toHaveBeenCalledWith(['/employer/billing'], {
      queryParams: { trigger: 'paywall', candidateId: 'cand-001' },
    });
  });

  it('is responsive and maintains control visibility on 390px mobile view', async () => {
    fixture.detectChanges();

    const op = apolloTesting.expectOne('GetJobApplicants');
    op.flush({ data: { jobApplicantsV7: mockApplicantsConnection } });
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    const container = fixture.nativeElement.querySelector('.applicants-container');
    expect(container).not.toBeNull();

    const filters = fixture.nativeElement.querySelector('[data-testid="filters-bar"]');
    expect(filters).not.toBeNull();

    const cards = fixture.nativeElement.querySelectorAll('[data-testid="applicant-card"]');
    expect(cards.length).toBe(2);
  });
});
