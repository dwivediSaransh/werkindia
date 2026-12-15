import { describe, it, expect, beforeEach, vi } from 'vitest';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  BuildCandidateApplicationsListAndTimelineUiComponent,
  CandidateApplicationItem,
  ApplicationDetail,
} from './build-candidate-applications-list-and-timeline-ui.component';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { ActivatedRoute, RouterModule } from '@angular/router';
import { Apollo } from 'apollo-angular';
import { of, throwError } from 'rxjs';

describe('BuildCandidateApplicationsListAndTimelineUiComponent', () => {
  let component: BuildCandidateApplicationsListAndTimelineUiComponent;
  let fixture: ComponentFixture<BuildCandidateApplicationsListAndTimelineUiComponent>;
  let apolloMock: { query: any };

  const mockApplications: CandidateApplicationItem[] = [
    {
      id: 'app-001',
      jobPostingId: 'job-101',
      jobTitle: 'Plumber',
      status: 'APPLIED',
      appliedAt: '2026-10-14T10:00:00Z',
      lastStatusAt: '2026-10-14T10:00:00Z',
      source: 'JobFeed',
    },
    {
      id: 'app-002',
      jobPostingId: 'job-102',
      jobTitle: 'Electrician',
      status: 'SHORTLISTED',
      appliedAt: '2026-10-13T10:00:00Z',
      lastStatusAt: '2026-10-14T11:00:00Z',
      source: 'DirectShare',
    },
  ];

  const mockTimelineDetail: ApplicationDetail = {
    found: true,
    applicationId: 'app-001',
    candidateProfileId: '00000000-0000-0000-0000-000000000001',
    jobPostingId: 'job-101',
    jobTitle: 'Plumber',
    status: 'APPLIED',
    appliedAt: '2026-10-14T10:00:00Z',
    lastStatusAt: '2026-10-14T10:00:00Z',
    timeline: [
      {
        id: 'evt-001',
        eventType: 'APPLIED',
        actorType: 'Candidate',
        actorUserAccountId: 'usr-1',
        occurredAt: '2026-10-14T10:00:00Z',
        detailsJson: '{}',
      },
    ],
    requirementAnswers: [
      {
        id: 'ans-001',
        requirementType: 'Experience',
        requirementKey: 'years_experience',
        answerJson: '3',
        evaluationStatus: 'PASSED',
      },
    ],
  };

  beforeEach(async () => {
    apolloMock = {
      query: vi.fn().mockImplementation((options: { query: any; variables: any }) => {
        if (options.variables?.applicationId) {
          return of({ data: { applicationTimeline: mockTimelineDetail } });
        }
        return of({
          data: {
            myApplications: {
              items: mockApplications,
              totalCount: 2,
              skip: 0,
              take: 50,
            },
          },
        });
      }),
    };

    await TestBed.configureTestingModule({
      imports: [BuildCandidateApplicationsListAndTimelineUiComponent, RouterModule.forRoot([])],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: { paramMap: { get: () => null } },
          },
        },
        {
          provide: Apollo,
          useValue: apolloMock,
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildCandidateApplicationsListAndTimelineUiComponent);
    component = fixture.componentInstance;
  });

  it('should create and load candidate applications', () => {
    fixture.detectChanges();
    expect(component).toBeTruthy();
    expect(component.applications().length).toBe(2);
    expect(component.filteredApplications().length).toBe(2);
  });

  it('should filter applications by status tabs', () => {
    fixture.detectChanges();
    component.selectTab('APPLIED');
    expect(component.filteredApplications().length).toBe(1);
    expect(component.filteredApplications()[0].jobTitle).toBe('Plumber');

    component.selectTab('SHORTLISTED');
    expect(component.filteredApplications().length).toBe(1);
    expect(component.filteredApplications()[0].jobTitle).toBe('Electrician');

    component.selectTab('REJECTED');
    expect(component.filteredApplications().length).toBe(0);
  });

  it('should open and load timeline modal on viewTimeline', () => {
    fixture.detectChanges();
    component.viewTimeline('app-001');
    expect(component.selectedApplication()).toBeTruthy();
    expect(component.selectedApplication()?.jobTitle).toBe('Plumber');
    expect(component.selectedApplication()?.timeline.length).toBe(1);
  });

  it('should close timeline modal on closeTimeline', () => {
    fixture.detectChanges();
    component.viewTimeline('app-001');
    expect(component.selectedApplication()).toBeTruthy();

    component.closeTimeline();
    expect(component.selectedApplication()).toBeNull();
  });

  it('should handle empty applications state', () => {
    apolloMock.query.mockReturnValue(
      of({
        data: {
          myApplications: {
            items: [],
            totalCount: 0,
            skip: 0,
            take: 50,
          },
        },
      }),
    );

    fixture.detectChanges();
    expect(component.applications().length).toBe(0);
    expect(component.filteredApplications().length).toBe(0);
  });

  it('should handle API query failure with error message', () => {
    apolloMock.query.mockReturnValue(throwError(() => new Error('Network error')));
    fixture.detectChanges();
    expect(component.errorMessage()).toBe('Network error');
    expect(component.errorCode()).toBe('FETCH_FAILED');
  });

  it('should map status to corresponding chip CSS class', () => {
    expect(component.getStatusClass('APPLIED')).toBe('chip-applied');
    expect(component.getStatusClass('SHORTLISTED')).toBe('chip-shortlisted');
    expect(component.getStatusClass('REJECTED')).toBe('chip-rejected');
    expect(component.getStatusClass('UNKNOWN')).toBe('chip-default');
  });
});
