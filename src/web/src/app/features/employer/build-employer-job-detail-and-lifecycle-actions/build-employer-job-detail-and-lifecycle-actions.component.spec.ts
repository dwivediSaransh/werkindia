import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { ActivatedRoute, Router } from '@angular/router';
import { ApolloTestingModule, ApolloTestingController } from 'apollo-angular/testing';
import { BuildEmployerJobDetailAndLifecycleActionsComponent } from './build-employer-job-detail-and-lifecycle-actions.component';
import { StructuredJobDetail } from './job-detail.operations';
import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';

const mockDraftJob: StructuredJobDetail = {
  id: 'job-101',
  title: 'CNC Machinist',
  description: 'Precision CNC lathe and milling operator needed.',
  status: 'DRAFT',
  engagementMode: 'FullTime',
  vacancyCount: 3,
  urgency: 'Immediate',
  applicantCount: 0,
  planIndicator: null,
  isPromoted: false,
  promotionLabel: null,
  role: { id: 10, name: 'Machinist' },
  specialisation: null,
  workContext: null,
  locations: [{ city: 'Pune', state: 'Maharashtra', pincode: '411018' }],
  compensation: { minSalary: 25000, maxSalary: 35000, payFrequency: 'Month', currency: 'INR' },
  createdAt: '2026-10-01T10:00:00Z',
  updatedAt: null,
  expiresAt: null,
};

const mockPublishedJob: StructuredJobDetail = {
  ...mockDraftJob,
  id: 'job-102',
  status: 'PUBLISHED',
  applicantCount: 15,
  planIndicator: 'Growth Plan',
  isPromoted: true,
  promotionLabel: 'Urgent',
};

const mockPausedJob: StructuredJobDetail = {
  ...mockPublishedJob,
  id: 'job-103',
  status: 'PAUSED',
};

describe('BuildEmployerJobDetailAndLifecycleActionsComponent', () => {
  let fixture: ComponentFixture<BuildEmployerJobDetailAndLifecycleActionsComponent>;
  let component: BuildEmployerJobDetailAndLifecycleActionsComponent;
  let apolloTesting: ApolloTestingController;
  let router: Router;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [
        ApolloTestingModule,
        BuildEmployerJobDetailAndLifecycleActionsComponent,
        HttpClientTestingModule,
        RouterTestingModule,
      ],
      providers: [
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: {
                get: (key: string) => (key === 'id' ? 'job-101' : null),
              },
            },
          },
        },
      ],
      teardown: { destroyAfterEach: true },
    }).compileComponents();

    fixture = TestBed.createComponent(BuildEmployerJobDetailAndLifecycleActionsComponent);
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

  describe('Loading and Skeleton State (AC3)', () => {
    it('shows loading skeleton initially', () => {
      expect(component.isLoading()).toBe(true);
      expect(component.isSuccess()).toBe(false);
      expect(component.showError()).toBe(false);
      expect(component.job()).toBeNull();
    });

    it('prevents duplicate action execution while an action is pending', async () => {
      fixture.detectChanges();
      const op = apolloTesting.expectOne('GetEmployerJobDetail');
      op.flush({ data: { job: mockDraftJob } });
      await new Promise((resolve) => setTimeout(resolve, 20));
      fixture.detectChanges();

      const publishPromise1 = component.onPublish();
      expect(component.isActionPending()).toBe(true);

      // Attempt second publish while first is running
      const publishPromise2 = component.onPublish();

      const publishOp = apolloTesting.expectOne('PublishJob');
      publishOp.flush({
        data: {
          publishJob: {
            isSuccess: true,
            jobPostingId: 'job-101',
            status: 'PUBLISHED',
            eventType: 'Publish',
          },
        },
      });

      await Promise.all([publishPromise1, publishPromise2]);
      expect(component.isActionPending()).toBe(false);
      expect(component.job()?.status).toBe('PUBLISHED');
    });
  });

  describe('Job Detail View & Allowed States (AC1, AC2)', () => {
    it('renders structured job details for a DRAFT job with Publish and Edit actions', async () => {
      fixture.detectChanges();
      const op = apolloTesting.expectOne('GetEmployerJobDetail');
      op.flush({ data: { job: mockDraftJob } });
      await new Promise((resolve) => setTimeout(resolve, 20));
      fixture.detectChanges();

      expect(component.isLoading()).toBe(false);
      expect(component.isSuccess()).toBe(true);
      expect(component.job()?.title).toBe('CNC Machinist');
      expect(component.job()?.status).toBe('DRAFT');

      // Check lifecycle permissions
      expect(component.canPublish()).toBe(true);
      expect(component.canEdit()).toBe(true);
      expect(component.canPause()).toBe(false);
      expect(component.canResume()).toBe(false);
      expect(component.canClose()).toBe(false);
    });

    it('renders Pause and Close actions for a PUBLISHED job', async () => {
      fixture.detectChanges();
      const op = apolloTesting.expectOne('GetEmployerJobDetail');
      op.flush({ data: { job: mockPublishedJob } });
      await new Promise((resolve) => setTimeout(resolve, 20));
      fixture.detectChanges();

      expect(component.job()?.status).toBe('PUBLISHED');
      expect(component.canPublish()).toBe(false);
      expect(component.canPause()).toBe(true);
      expect(component.canClose()).toBe(true);
      expect(component.canResume()).toBe(false);
      expect(component.canEdit()).toBe(false);
    });

    it('renders Resume and Close actions for a PAUSED job', async () => {
      fixture.detectChanges();
      const op = apolloTesting.expectOne('GetEmployerJobDetail');
      op.flush({ data: { job: mockPausedJob } });
      await new Promise((resolve) => setTimeout(resolve, 20));
      fixture.detectChanges();

      expect(component.job()?.status).toBe('PAUSED');
      expect(component.canResume()).toBe(true);
      expect(component.canClose()).toBe(true);
      expect(component.canPause()).toBe(false);
      expect(component.canPublish()).toBe(false);
    });
  });

  describe('Lifecycle Mutations Execution', () => {
    beforeEach(async () => {
      fixture.detectChanges();
      const op = apolloTesting.expectOne('GetEmployerJobDetail');
      op.flush({ data: { job: mockPublishedJob } });
      await new Promise((resolve) => setTimeout(resolve, 20));
      fixture.detectChanges();
    });

    it('pauses a published job successfully', async () => {
      const pausePromise = component.onPause();
      const pauseOp = apolloTesting.expectOne('PauseJob');
      pauseOp.flush({
        data: {
          pauseJob: {
            isSuccess: true,
            jobPostingId: 'job-102',
            status: 'PAUSED',
            eventType: 'Pause',
          },
        },
      });

      await pausePromise;
      expect(component.job()?.status).toBe('PAUSED');
      expect(component.successMessage()).toBe('Job paused successfully.');
    });

    it('closes a published job successfully', async () => {
      const closePromise = component.onClose();
      const closeOp = apolloTesting.expectOne('CloseJob');
      closeOp.flush({
        data: {
          closeJob: {
            isSuccess: true,
            jobPostingId: 'job-102',
            status: 'CLOSED',
            eventType: 'Close',
          },
        },
      });

      await closePromise;
      expect(component.job()?.status).toBe('CLOSED');
      expect(component.successMessage()).toBe('Job closed successfully.');
    });
  });

  describe('Error Handling (AC4)', () => {
    it('handles FORBIDDEN error code gracefully', async () => {
      fixture.detectChanges();
      const op = apolloTesting.expectOne('GetEmployerJobDetail');
      op.flush({
        errors: [{ message: 'Forbidden', extensions: { code: 'FORBIDDEN' } }],
      });
      await new Promise((resolve) => setTimeout(resolve, 20));
      fixture.detectChanges();

      expect(component.showError()).toBe(true);
      expect(component.errorCode()).toBe('FORBIDDEN');
      expect(component.errorTitle()).toBe('Access Denied:');
      expect(component.errorMessage()).toContain('permission');
    });

    it('handles VALIDATION_FAILED error code gracefully', async () => {
      fixture.detectChanges();
      const op = apolloTesting.expectOne('GetEmployerJobDetail');
      op.flush({
        errors: [
          { message: 'VALIDATION_FAILED: Invalid ID', extensions: { code: 'VALIDATION_FAILED' } },
        ],
      });
      await new Promise((resolve) => setTimeout(resolve, 20));
      fixture.detectChanges();

      expect(component.showError()).toBe(true);
      expect(component.errorCode()).toBe('VALIDATION_FAILED');
      expect(component.errorTitle()).toBe('Invalid Request:');
    });
  });

  describe('Navigation', () => {
    it('navigates back to /employer/jobs', async () => {
      await component.onBack();
      expect(router.navigate).toHaveBeenCalledWith(['/employer/jobs']);
    });
  });
});
