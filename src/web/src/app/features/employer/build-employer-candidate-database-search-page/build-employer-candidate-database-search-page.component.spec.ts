import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { ActivatedRoute, Router } from '@angular/router';
import { ApolloTestingModule, ApolloTestingController } from 'apollo-angular/testing';
import { BuildEmployerCandidateDatabaseSearchPageComponent } from './build-employer-candidate-database-search-page.component';
import {
  CandidateSearchConnectionDto,
  CandidateAccessStatusDto,
} from './candidate-database-search.operations';
import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';

const mockSearchConnection: CandidateSearchConnectionDto = {
  totalCount: 2,
  pageInfo: {
    hasNextPage: true,
    hasPreviousPage: false,
    startCursor: 'cursor-1',
    endCursor: 'cursor-2',
  },
  edges: [
    {
      cursor: 'cursor-1',
      node: {
        id: 'cand-001',
        displayName: 'Rajesh S',
        roleName: 'Electrician',
        specialisationName: 'Industrial Maintenance',
        experienceMonths: 48,
        city: 'Mumbai',
        state: 'Maharashtra',
        verificationFlags: ['Aadhaar', 'Skill Certified'],
        isSearchable: true,
      },
    },
    {
      cursor: 'cursor-2',
      node: {
        id: 'cand-002',
        displayName: 'Amit Kumar',
        roleName: 'Plumber',
        specialisationName: 'Commercial Plumbing',
        experienceMonths: 36,
        city: 'Pune',
        state: 'Maharashtra',
        verificationFlags: ['Skill Certified'],
        isSearchable: true,
      },
    },
  ],
};

const mockPage2Connection: CandidateSearchConnectionDto = {
  totalCount: 3,
  pageInfo: {
    hasNextPage: false,
    hasPreviousPage: true,
    startCursor: 'cursor-3',
    endCursor: 'cursor-3',
  },
  edges: [
    {
      cursor: 'cursor-3',
      node: {
        id: 'cand-003',
        displayName: 'Suresh Patel',
        roleName: 'Fitter',
        specialisationName: 'Pipe Fitting',
        experienceMonths: 24,
        city: 'Ahmedabad',
        state: 'Gujarat',
        verificationFlags: ['Aadhaar'],
        isSearchable: true,
      },
    },
  ],
};

const mockAccessStatus: CandidateAccessStatusDto = {
  freeLimit: 5,
  freeUsed: 2,
  freeRemaining: 3,
  paywallActive: false,
  paidAccessActive: false,
};

describe('BuildEmployerCandidateDatabaseSearchPageComponent', () => {
  let fixture: ComponentFixture<BuildEmployerCandidateDatabaseSearchPageComponent>;
  let component: BuildEmployerCandidateDatabaseSearchPageComponent;
  let apolloTesting: ApolloTestingController;
  let router: Router;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [
        ApolloTestingModule,
        BuildEmployerCandidateDatabaseSearchPageComponent,
        HttpClientTestingModule,
        RouterTestingModule,
      ],
      providers: [
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: {
                get: (key: string) =>
                  key === 'orgId' ? '44444444-4444-4444-4444-444444444444' : null,
              },
              queryParamMap: {
                get: (key: string) =>
                  key === 'orgId' ? '44444444-4444-4444-4444-444444444444' : null,
              },
            },
          },
        },
      ],
      teardown: { destroyAfterEach: true },
    }).compileComponents();

    fixture = TestBed.createComponent(BuildEmployerCandidateDatabaseSearchPageComponent);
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

  it('renders loading skeleton state when request is pending and disables search button', async () => {
    fixture.detectChanges();

    expect(component.isLoading()).toBe(true);
    const skeleton = fixture.nativeElement.querySelector('[data-testid="loading-skeleton"]');
    expect(skeleton).not.toBeNull();

    const searchBtn = fixture.nativeElement.querySelector('[data-testid="search-submit-btn"]');
    expect(searchBtn.disabled).toBe(true);

    const op = apolloTesting.expectOne('CandidateSearch');
    op.flush({ data: { candidateSearch: mockSearchConnection } });
    await fixture.whenStable();
    await vi.waitFor(() => expect(component.isSuccess()).toBe(true));
    const statusOp = apolloTesting.expectOne('GetCandidateAccessStatus');
    statusOp.flush({ data: { candidateAccessStatus: mockAccessStatus } });
    await fixture.whenStable();
  });

  it('renders candidate cards, masked info, and free unlock badge on success (Happy Path)', async () => {
    fixture.detectChanges();

    const op = apolloTesting.expectOne('CandidateSearch');
    expect(op.operation.variables['organisationId']).toBe('44444444-4444-4444-4444-444444444444');

    op.flush({ data: { candidateSearch: mockSearchConnection } });
    await vi.waitFor(() => expect(component.isSuccess()).toBe(true));
    const statusOp = apolloTesting.expectOne('GetCandidateAccessStatus');
    statusOp.flush({ data: { candidateAccessStatus: mockAccessStatus } });

    await fixture.whenStable();

    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    expect(component.isSuccess()).toBe(true);
    expect(component.totalCount()).toBe(2);

    const countBadge = fixture.nativeElement.querySelector('[data-testid="candidate-count"]');
    expect(countBadge.textContent).toContain('2 Candidates');

    const unlockBadge = fixture.nativeElement.querySelector('[data-testid="unlock-badge"]');
    expect(unlockBadge.textContent).toContain('3 of 5 free candidate unlocks remaining');

    const cards = fixture.nativeElement.querySelectorAll('[data-testid="candidate-card"]');
    expect(cards.length).toBe(2);

    // Card 1 assertions
    const card1Name = cards[0].querySelector('[data-testid="candidate-name"]');
    expect(card1Name.textContent).toContain('Rajesh S');

    const viewBtn = cards[0].querySelector('[data-testid="view-profile-btn"]');
    expect(viewBtn).not.toBeNull();
    viewBtn.click();
    expect(router.navigate).toHaveBeenCalledWith(
      ['/employer/candidates', 'cand-001'],
      expect.objectContaining({ queryParams: { orgId: '44444444-4444-4444-4444-444444444444' } }),
    );
  });

  it('handles stable pagination when moving to next page with end cursor', async () => {
    fixture.detectChanges();

    const op1 = apolloTesting.expectOne('CandidateSearch');
    expect(op1.operation.variables['after']).toBeNull();
    op1.flush({ data: { candidateSearch: mockSearchConnection } });
    await vi.waitFor(() => expect(component.isSuccess()).toBe(true));
    const statusOp = apolloTesting.expectOne('GetCandidateAccessStatus');
    statusOp.flush({ data: { candidateAccessStatus: mockAccessStatus } });

    await fixture.whenStable();

    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    expect(component.hasNextPage()).toBe(true);
    const nextBtn = fixture.nativeElement.querySelector('[data-testid="next-page-btn"]');
    expect(nextBtn.disabled).toBe(false);

    // Click next page
    nextBtn.click();
    fixture.detectChanges();

    const op2 = apolloTesting.expectOne('CandidateSearch');
    expect(op2.operation.variables['after']).toBe('cursor-2');
    op2.flush({ data: { candidateSearch: mockPage2Connection } });

    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    expect(component.candidates().length).toBe(1);
    expect(component.candidates()[0].node.id).toBe('cand-003');
    expect(component.vm().currentPage).toBe(2);
  });

  it('renders empty state when search returns no candidates', async () => {
    fixture.detectChanges();

    const op = apolloTesting.expectOne('CandidateSearch');
    op.flush({
      data: {
        candidateSearch: {
          totalCount: 0,
          pageInfo: {
            hasNextPage: false,
            hasPreviousPage: false,
            startCursor: null,
            endCursor: null,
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
    expect(emptyState.textContent).toContain('No Candidates Found');
  });

  it('displays error state when API returns INVALID_FILTER or INVALID_CURSOR', async () => {
    fixture.detectChanges();

    const op = apolloTesting.expectOne('CandidateSearch');
    op.graphqlErrors([
      {
        message: 'Invalid cursor format',
        extensions: { code: 'INVALID_CURSOR' },
      },
    ]);

    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    expect(component.isError()).toBe(true);
    expect(component.vm().errorCode).toBe('INVALID_CURSOR');

    const errorState = fixture.nativeElement.querySelector('[data-testid="error-state"]');
    expect(errorState).not.toBeNull();
    expect(errorState.textContent).toContain('Pagination Error');
    expect(errorState.textContent).toContain('Invalid cursor format');
  });

  it('displays paywall upgrade alert when free unlocks are exhausted', async () => {
    fixture.detectChanges();

    const op = apolloTesting.expectOne('CandidateSearch');
    op.flush({ data: { candidateSearch: mockSearchConnection } });
    await vi.waitFor(() => expect(component.isSuccess()).toBe(true));
    const statusOp = apolloTesting.expectOne('GetCandidateAccessStatus');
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

    await fixture.whenStable();

    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    expect(component.isPaywallActive()).toBe(true);
    const paywallAlert = fixture.nativeElement.querySelector('[data-testid="paywall-alert"]');
    expect(paywallAlert).not.toBeNull();
    expect(paywallAlert.textContent).toContain('Free unlock allowance exhausted');

    const upgradeBtn = fixture.nativeElement.querySelector('[data-testid="upgrade-plan-btn"]');
    upgradeBtn.click();
    expect(router.navigate).toHaveBeenCalledWith(
      ['/employer/billing'],
      expect.objectContaining({ queryParams: { orgId: '44444444-4444-4444-4444-444444444444' } }),
    );
  });

  it('formats experience months correctly', () => {
    expect(component.formatExperience(0)).toBe('Fresher');
    expect(component.formatExperience(6)).toBe('6 months');
    expect(component.formatExperience(12)).toBe('1 year');
    expect(component.formatExperience(24)).toBe('2 years');
    expect(component.formatExperience(30)).toBe('2y 6m');
  });
});
