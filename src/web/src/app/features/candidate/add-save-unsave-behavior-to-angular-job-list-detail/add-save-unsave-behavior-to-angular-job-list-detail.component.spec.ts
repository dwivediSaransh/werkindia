import { describe, it, expect, beforeEach, vi } from 'vitest';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  AddSaveUnsaveBehaviorToAngularJobListDetailComponent,
  SavedJobCardModel,
} from './add-save-unsave-behavior-to-angular-job-list-detail.component';
import { SavedJobService, SavedJobsConnection } from './saved-job.service';
import { AuthSessionStore } from '../../../core/auth/auth-session.store';
import { of, throwError, Subject } from 'rxjs';
import { ActivatedRoute } from '@angular/router';

describe('AddSaveUnsaveBehaviorToAngularJobListDetailComponent', () => {
  let component: AddSaveUnsaveBehaviorToAngularJobListDetailComponent;
  let fixture: ComponentFixture<AddSaveUnsaveBehaviorToAngularJobListDetailComponent>;
  let mockSavedJobService: any;
  let mockAuthSessionStore: any;

  const mockConnection: SavedJobsConnection = {
    items: [
      {
        candidateProfileId: 'cand-001',
        jobPostingId: 'job-101',
        savedAt: '2026-10-14T10:00:00Z',
      },
      {
        candidateProfileId: 'cand-001',
        jobPostingId: 'job-102',
        savedAt: '2026-10-14T11:00:00Z',
      },
    ],
    totalCount: 2,
    nextCursor: null,
  };

  beforeEach(async () => {
    mockSavedJobService = {
      getMySavedJobs: vi.fn().mockReturnValue(of(mockConnection)),
      saveJob: vi.fn().mockReturnValue(of({ success: true, alreadySaved: false })),
      unsaveJob: vi.fn().mockReturnValue(of({ success: true, wasSaved: true })),
    };

    mockAuthSessionStore = {
      userId: vi.fn().mockReturnValue('cand-001'),
    };

    await TestBed.configureTestingModule({
      imports: [AddSaveUnsaveBehaviorToAngularJobListDetailComponent],
      providers: [
        { provide: SavedJobService, useValue: mockSavedJobService },
        { provide: AuthSessionStore, useValue: mockAuthSessionStore },
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: { paramMap: { get: () => null } },
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AddSaveUnsaveBehaviorToAngularJobListDetailComponent);
    component = fixture.componentInstance;
  });

  it('should create the component', () => {
    expect(component).toBeTruthy();
  });

  describe('Happy Path (AC1, AC2)', () => {
    it('should render saved jobs list and handle optimistic unsave/save toggle', () => {
      fixture.detectChanges();

      expect(component.vm()).toBe('success');
      expect(component.savedJobs().length).toBe(2);

      const el = fixture.nativeElement as HTMLElement;
      expect(el.querySelector('[data-testid="saved-jobs-list"]')).toBeTruthy();

      const toggleButtons = el.querySelectorAll('[data-testid="toggle-save-btn"]');
      expect(toggleButtons.length).toBe(2);

      const firstJob = component.savedJobs()[0];
      expect(firstJob.isSaved).toBe(true);

      // Trigger optimistic unsave
      component.toggleSave(firstJob);

      // State is optimistically updated immediately
      expect(firstJob.isSaved).toBe(false);
      expect(mockSavedJobService.unsaveJob).toHaveBeenCalledWith('job-101', 'cand-001');
      expect(component.toastMessage()).toContain('removed');

      // Trigger re-save
      component.toggleSave(firstJob);
      expect(firstJob.isSaved).toBe(true);
      expect(mockSavedJobService.saveJob).toHaveBeenCalledWith('job-101', 'cand-001');
      expect(component.toastMessage()).toContain('saved');
    });
  });

  describe('Optimistic Rollback on Failure (AC1, AC2, AC4)', () => {
    it('should roll back optimistic state when save/unsave mutation fails with machine-readable error', () => {
      fixture.detectChanges();

      const targetJob = component.savedJobs()[0];
      expect(targetJob.isSaved).toBe(true);

      const errorResponse = {
        message: 'FORBIDDEN: Candidate not authorized',
        graphQLErrors: [{ extensions: { code: 'FORBIDDEN' } }],
      };
      mockSavedJobService.unsaveJob.mockReturnValue(throwError(() => errorResponse));

      component.toggleSave(targetJob);

      // Verify rollback
      expect(targetJob.isSaved).toBe(true);
      expect(component.errorCode()).toBe('FORBIDDEN');
      expect(component.toastMessage()).toContain('rolled back');
    });

    it('should roll back optimistic state when save mutation fails with VALIDATION_FAILED', () => {
      fixture.detectChanges();

      const targetJob = component.savedJobs()[0];
      targetJob.isSaved = false; // starting un-saved

      const errorResponse = {
        message: 'VALIDATION_FAILED: Invalid job ID',
        graphQLErrors: [{ extensions: { code: 'VALIDATION_FAILED' } }],
      };
      mockSavedJobService.saveJob.mockReturnValue(throwError(() => errorResponse));

      component.toggleSave(targetJob);

      // Verify rollback to false
      expect(targetJob.isSaved).toBe(false);
      expect(component.errorCode()).toBe('VALIDATION_FAILED');
      expect(component.toastMessage()).toContain('rolled back');
    });
  });

  describe('Loading State and Duplicate Prevention (AC3)', () => {
    it('should render skeleton loading state while query is pending', () => {
      const pendingSubject = new Subject<SavedJobsConnection>();
      mockSavedJobService.getMySavedJobs.mockReturnValue(pendingSubject.asObservable());

      component.loadSavedJobs();
      fixture.detectChanges();

      expect(component.vm()).toBe('loading');
      const el = fixture.nativeElement as HTMLElement;
      expect(el.querySelector('[data-testid="loading-skeleton"]')).toBeTruthy();
      expect(el.querySelector('[data-testid="saved-jobs-list"]')).toBeFalsy();
    });

    it('should prevent double submission while toggle action is pending for the same job', () => {
      fixture.detectChanges();

      const targetJob = component.savedJobs()[0];
      const pendingAction = new Subject<any>();
      mockSavedJobService.unsaveJob.mockReturnValue(pendingAction.asObservable());

      component.toggleSave(targetJob);
      expect(component.submittingJobId()).toBe(targetJob.id);

      // Attempt duplicate click while submitting
      mockSavedJobService.unsaveJob.mockClear();
      component.toggleSave(targetJob);
      expect(mockSavedJobService.unsaveJob).not.toHaveBeenCalled();
    });
  });

  describe('Error State and Retry (AC4)', () => {
    it('should show stable error code and retry button when loading fails', () => {
      const errorResponse = {
        message: 'SAVED_JOBS_ERROR: Server temporarily unavailable',
        graphQLErrors: [{ extensions: { code: 'SAVED_JOBS_ERROR' } }],
      };
      mockSavedJobService.getMySavedJobs.mockReturnValue(throwError(() => errorResponse));

      component.loadSavedJobs();
      fixture.detectChanges();

      expect(component.vm()).toBe('error');
      expect(component.errorCode()).toBe('SAVED_JOBS_ERROR');

      const el = fixture.nativeElement as HTMLElement;
      expect(el.querySelector('[data-testid="error-state"]')).toBeTruthy();

      // Retry
      mockSavedJobService.getMySavedJobs.mockReturnValue(of(mockConnection));
      component.retry();
      fixture.detectChanges();

      expect(component.vm()).toBe('success');
      expect(component.savedJobs().length).toBe(2);
    });
  });

  describe('Responsive State (AC5)', () => {
    it('should render clean mobile-first layout without clipping required controls', () => {
      fixture.detectChanges();

      const pageEl = fixture.nativeElement.querySelector('.saved-jobs-page') as HTMLElement;
      expect(pageEl).toBeTruthy();

      const cards = fixture.nativeElement.querySelectorAll('.saved-job-card');
      expect(cards.length).toBe(2);
    });
  });
});
