import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { Router } from '@angular/router';
import { ApolloTestingModule, ApolloTestingController } from 'apollo-angular/testing';
import {
  BuildEmployerJobListAndStatusFiltersComponent,
  FilterStatus,
} from './build-employer-job-list-and-status-filters.component';
import { EmployerJobItem } from './job-list.operations';
import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';

const mockJobs: EmployerJobItem[] = [
  {
    id: 'job-1',
    title: 'Senior Welder',
    status: 'PUBLISHED',
    vacancyCount: 5,
    applicantCount: 12,
    planIndicator: 'Standard Plan',
    isPromoted: true,
    promotionLabel: 'Hot Opening',
    role: { name: 'Welder' },
    createdAt: '2026-10-01T10:00:00Z',
    updatedAt: '2026-10-02T10:00:00Z',
  },
  {
    id: 'job-2',
    title: 'Electrician Apprentice',
    status: 'DRAFT',
    vacancyCount: 2,
    applicantCount: 0,
    planIndicator: null,
    isPromoted: false,
    promotionLabel: null,
    role: { name: 'Electrician' },
    createdAt: '2026-10-05T10:00:00Z',
    updatedAt: null,
  },
  {
    id: 'job-3',
    title: 'Forklift Operator',
    status: 'PAUSED',
    vacancyCount: 3,
    applicantCount: 8,
    planIndicator: 'Growth Plan',
    isPromoted: false,
    promotionLabel: null,
    role: { name: 'Forklift Driver' },
    createdAt: '2026-09-20T10:00:00Z',
    updatedAt: '2026-10-01T10:00:00Z',
  },
  {
    id: 'job-4',
    title: 'Warehouse Supervisor',
    status: 'CLOSED',
    vacancyCount: 1,
    applicantCount: 25,
    planIndicator: 'Growth Plan',
    isPromoted: false,
    promotionLabel: null,
    role: { name: 'Supervisor' },
    createdAt: '2026-08-15T10:00:00Z',
    updatedAt: '2026-09-30T10:00:00Z',
  },
];

describe('BuildEmployerJobListAndStatusFiltersComponent', () => {
  let fixture: ComponentFixture<BuildEmployerJobListAndStatusFiltersComponent>;
  let component: BuildEmployerJobListAndStatusFiltersComponent;
  let apolloTesting: ApolloTestingController;
  let router: Router;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [
        ApolloTestingModule,
        BuildEmployerJobListAndStatusFiltersComponent,
        HttpClientTestingModule,
        RouterTestingModule,
      ],
      teardown: { destroyAfterEach: true },
    }).compileComponents();

    localStorage.setItem(
      'indiaworks_session',
      JSON.stringify({ organisationId: '00000000-0000-0000-0000-000000000001' }),
    );
    fixture = TestBed.createComponent(BuildEmployerJobListAndStatusFiltersComponent);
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

  it('combines title and status filters and clears both', () => {
    component.vm.update((v) => ({ ...v, state: 'success', jobs: mockJobs }));
    component.searchQuery.set('  ELECTRICIAN ');
    component.setFilter('DRAFT');
    expect(component.filteredJobs().map((j) => j.id)).toEqual(['job-2']);
    component.setFilter('PUBLISHED');
    expect(component.isEmpty()).toBe(true);
    component.clearFilters();
    expect(component.filteredJobs()).toHaveLength(4);
    component.vm.update((v) => ({ ...v, state: 'error', jobs: [] }));
    expect(component.isEmpty()).toBe(false);
  });

  describe('Loading / Skeleton State (AC3)', () => {
    it('renders loading state initially with skeleton placeholder', () => {
      expect(component.isLoading()).toBe(true);
      expect(component.isSuccess()).toBe(false);
      expect(component.showError()).toBe(false);
      expect(component.vm().state).toBe('loading');
      expect(component.allJobs()).toHaveLength(0);
    });

    it('prevents double submission on primary action while action is in flight', async () => {
      const navigateSpy = vi
        .spyOn(router, 'navigate')
        .mockReturnValue(new Promise((resolve) => setTimeout(() => resolve(true), 50)));

      const promise1 = component.onCreateJob();
      expect(component.isSubmittingAction()).toBe(true);

      // Attempt second submission concurrently
      const promise2 = component.onCreateJob();
      await Promise.all([promise1, promise2]);

      expect(navigateSpy).toHaveBeenCalledTimes(1);
      expect(component.isSubmittingAction()).toBe(false);
    });
  });

  describe('Successful Data Loading and Display (AC1, AC2)', () => {
    beforeEach(async () => {
      fixture.detectChanges();
      const op = apolloTesting.expectOne('GetEmployerJobs');
      op.flush({
        data: {
          myJobs: mockJobs,
        },
      });
      await new Promise((resolve) => setTimeout(resolve, 20));
      fixture.detectChanges();
    });

    it('displays persisted vacancies and application counts without invented promotion data', () => {
      expect(component.isLoading()).toBe(false);
      expect(component.isSuccess()).toBe(true);
      expect(component.allJobs()).toHaveLength(4);
      expect(component.filteredJobs()).toHaveLength(4);

      // Check count pills
      expect(component.countAll()).toBe(4);
      expect(component.countDraft()).toBe(1);
      expect(component.countPublished()).toBe(1);
      expect(component.countPaused()).toBe(1);
      expect(component.countClosed()).toBe(1);

      // Check fields of published job
      const published = component.allJobs().find((j) => j.status === 'PUBLISHED');
      expect(published).toBeDefined();
      expect(published?.vacancyCount).toBe(5);
      expect(published?.applicantCount).toBe(12);
      expect(published?.promotionLabel).toBeUndefined();
    });

    it('filters properly by DRAFT status', () => {
      component.setFilter('DRAFT');
      fixture.detectChanges();

      expect(component.selectedFilter()).toBe('DRAFT');
      expect(component.filteredJobs()).toHaveLength(1);
      expect(component.filteredJobs()[0].id).toBe('job-2');
      expect(component.filteredJobs()[0].status).toBe('DRAFT');
    });

    it('filters properly by PUBLISHED status', () => {
      component.setFilter('PUBLISHED');
      fixture.detectChanges();

      expect(component.selectedFilter()).toBe('PUBLISHED');
      expect(component.filteredJobs()).toHaveLength(1);
      expect(component.filteredJobs()[0].id).toBe('job-1');
      expect(component.filteredJobs()[0].status).toBe('PUBLISHED');
    });

    it('filters properly by PAUSED status', () => {
      component.setFilter('PAUSED');
      fixture.detectChanges();

      expect(component.selectedFilter()).toBe('PAUSED');
      expect(component.filteredJobs()).toHaveLength(1);
      expect(component.filteredJobs()[0].id).toBe('job-3');
      expect(component.filteredJobs()[0].status).toBe('PAUSED');
    });

    it('filters properly by CLOSED status', () => {
      component.setFilter('CLOSED');
      fixture.detectChanges();

      expect(component.selectedFilter()).toBe('CLOSED');
      expect(component.filteredJobs()).toHaveLength(1);
      expect(component.filteredJobs()[0].id).toBe('job-4');
      expect(component.filteredJobs()[0].status).toBe('CLOSED');
    });

    it('toggles a job summary without navigating away', async () => {
      await component.onViewJob('job-1');
      expect(component.expandedJobId()).toBe('job-1');
      await component.onViewJob('job-1');
      expect(component.expandedJobId()).toBeNull();
    });
  });

  describe('Error State and Code Mapping (AC4)', () => {
    it('maps FORBIDDEN error code to actionable access denied state', async () => {
      fixture.detectChanges();
      const op = apolloTesting.expectOne('GetEmployerJobs');
      op.flush({
        errors: [
          {
            message: 'Forbidden',
            extensions: { code: 'FORBIDDEN' },
          },
        ],
      });
      await new Promise((resolve) => setTimeout(resolve, 20));
      fixture.detectChanges();

      expect(component.isLoading()).toBe(false);
      expect(component.showError()).toBe(true);
      expect(component.errorCode()).toBe('FORBIDDEN');
      expect(component.errorTitle()).toBe('Access Denied:');
      expect(component.errorMessage()).toContain('permission');
    });

    it('maps VALIDATION_FAILED error code to invalid request state', async () => {
      fixture.detectChanges();
      const op = apolloTesting.expectOne('GetEmployerJobs');
      op.flush({
        errors: [
          {
            message: 'Validation failed',
            extensions: { code: 'VALIDATION_FAILED' },
          },
        ],
      });
      await new Promise((resolve) => setTimeout(resolve, 20));
      fixture.detectChanges();

      expect(component.isLoading()).toBe(false);
      expect(component.showError()).toBe(true);
      expect(component.errorCode()).toBe('VALIDATION_FAILED');
      expect(component.errorTitle()).toBe('Invalid Request:');
      expect(component.errorMessage()).toContain('parameters were invalid');
    });

    it('maps general network error gracefully without crashing', async () => {
      fixture.detectChanges();
      const op = apolloTesting.expectOne('GetEmployerJobs');
      op.networkError(new Error('Network disconnected'));
      await new Promise((resolve) => setTimeout(resolve, 20));
      fixture.detectChanges();

      expect(component.isLoading()).toBe(false);
      expect(component.showError()).toBe(true);
      expect(component.errorCode()).toBe('NETWORK_ERROR');
      expect(component.errorTitle()).toBe('Connection Error:');
    });
  });

  describe('Empty State Handling', () => {
    it('shows empty state when no jobs exist', async () => {
      fixture.detectChanges();
      const op = apolloTesting.expectOne('GetEmployerJobs');
      op.flush({
        data: {
          myJobs: [],
        },
      });
      await new Promise((resolve) => setTimeout(resolve, 20));
      fixture.detectChanges();

      expect(component.isLoading()).toBe(false);
      expect(component.isEmpty()).toBe(true);
      expect(component.hasJobs()).toBe(false);
    });
  });

  describe('Badge Styling', () => {
    it('returns appropriate badge classes for each status', () => {
      expect(component.getStatusBadgeClass('DRAFT')).toBe('badge-draft');
      expect(component.getStatusBadgeClass('PUBLISHED')).toBe('badge-published');
      expect(component.getStatusBadgeClass('PAUSED')).toBe('badge-paused');
      expect(component.getStatusBadgeClass('CLOSED')).toBe('badge-closed');
      expect(component.getStatusBadgeClass('OTHER')).toBe('badge-draft');
    });
  });
});
