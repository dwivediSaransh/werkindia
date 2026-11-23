import { describe, it, expect, beforeEach, vi } from 'vitest';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { BuildCandidateApplicationConfirmationFlowComponent } from './build-candidate-application-confirmation-flow.component';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { ActivatedRoute } from '@angular/router';
import { Apollo } from 'apollo-angular';
import { of, throwError } from 'rxjs';

describe('BuildCandidateApplicationConfirmationFlowComponent', () => {
  let component: BuildCandidateApplicationConfirmationFlowComponent;
  let fixture: ComponentFixture<BuildCandidateApplicationConfirmationFlowComponent>;
  let apolloMock: { mutate: any };

  beforeEach(async () => {
    apolloMock = {
      mutate: vi.fn().mockReturnValue(
        of({
          data: {
            prepareJobApplication: {
              success: true,
              isReady: true,
              hasAlreadyApplied: false,
              errorCode: null,
              errorMessage: null,
              hardBlocks: [],
              warnings: [],
              missingFields: [],
              requiredJustInTimeFields: [],
              jobTitle: 'Software Engineer',
              organisationId: '123e4567-e89b-12d3-a456-426614174000',
            },
          },
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [BuildCandidateApplicationConfirmationFlowComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: {
                get: (key: string) => (key === 'jobId' ? 'job-123' : null),
              },
            },
          },
        },
        {
          provide: Apollo,
          useValue: apolloMock,
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildCandidateApplicationConfirmationFlowComponent);
    component = fixture.componentInstance;
  });

  it('should create and initialize in ready state when job is open and ready', () => {
    fixture.detectChanges();
    expect(component).toBeTruthy();
    expect(component.vm()).toBe('ready');
    expect(component.jobTitle()).toBe('Software Engineer');
  });

  it('should handle soft mismatch with warnings and remain in ready state', () => {
    apolloMock.mutate.mockReturnValue(
      of({
        data: {
          prepareJobApplication: {
            success: true,
            isReady: true,
            hasAlreadyApplied: false,
            errorCode: null,
            errorMessage: null,
            hardBlocks: [],
            warnings: ['Candidate lacks preferred 2 years experience'],
            missingFields: [],
            requiredJustInTimeFields: [],
            jobTitle: 'Software Engineer',
            organisationId: '123e4567-e89b-12d3-a456-426614174000',
          },
        },
      }),
    );

    fixture.detectChanges();
    expect(component.vm()).toBe('ready');
    expect(component.warnings().length).toBe(1);
  });

  it('should show error when hard blocks are present', () => {
    apolloMock.mutate.mockReturnValue(
      of({
        data: {
          prepareJobApplication: {
            success: true,
            isReady: false,
            hasAlreadyApplied: false,
            errorCode: null,
            errorMessage: null,
            hardBlocks: ['Heavy Vehicle License required'],
            warnings: [],
            missingFields: [],
            requiredJustInTimeFields: [],
            jobTitle: 'Driver',
            organisationId: '123e4567-e89b-12d3-a456-426614174000',
          },
        },
      }),
    );

    fixture.detectChanges();
    expect(component.vm()).toBe('error');
    expect(component.errorCode()).toBe('HARD_REQUIREMENT_MISSING');
  });

  it('should show error when candidate has already applied', () => {
    apolloMock.mutate.mockReturnValue(
      of({
        data: {
          prepareJobApplication: {
            success: true,
            isReady: true,
            hasAlreadyApplied: true,
            errorCode: null,
            errorMessage: null,
            hardBlocks: [],
            warnings: [],
            missingFields: [],
            requiredJustInTimeFields: [],
            jobTitle: 'Software Engineer',
            organisationId: '123e4567-e89b-12d3-a456-426614174000',
          },
        },
      }),
    );

    fixture.detectChanges();
    expect(component.vm()).toBe('error');
    expect(component.errorCode()).toBe('ALREADY_APPLIED');
  });

  it('should transition to missing-fields when required fields are missing', () => {
    apolloMock.mutate.mockReturnValue(
      of({
        data: {
          prepareJobApplication: {
            success: true,
            isReady: false,
            hasAlreadyApplied: false,
            errorCode: null,
            errorMessage: null,
            hardBlocks: [],
            warnings: [],
            missingFields: ['experience_years'],
            requiredJustInTimeFields: ['experience_years'],
            jobTitle: 'Electrician',
            organisationId: '123e4567-e89b-12d3-a456-426614174000',
          },
        },
      }),
    );

    fixture.detectChanges();
    expect(component.vm()).toBe('missing-fields');
    expect(component.missingFields().length).toBe(1);
  });

  it('should submit application and transition to success state', () => {
    fixture.detectChanges();
    apolloMock.mutate.mockReturnValue(
      of({
        data: {
          applyToJob: {
            success: true,
            applicationId: 'app-999',
            status: 'APPLIED',
            isDuplicate: false,
            errorCode: null,
            errorMessage: null,
          },
        },
      }),
    );

    component.onSubmit();
    expect(component.vm()).toBe('success');
    expect(component.actionMessage()).toContain('successfully');
  });

  it('should handle submission errors deterministically (e.g. JOB_NOT_OPEN)', () => {
    fixture.detectChanges();
    apolloMock.mutate.mockReturnValue(
      of({
        data: {
          applyToJob: {
            success: false,
            applicationId: null,
            status: null,
            isDuplicate: false,
            errorCode: 'JOB_NOT_OPEN',
            errorMessage: 'Job is no longer accepting applications',
          },
        },
      }),
    );

    component.onSubmit();
    expect(component.vm()).toBe('error');
    expect(component.errorCode()).toBe('JOB_NOT_OPEN');
  });
});
