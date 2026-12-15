import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Apollo } from 'apollo-angular';
import { of, throwError } from 'rxjs';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import { BuildCandidateProfileCompletionShellComponent } from './build-candidate-profile-completion-shell.component';
import { CandidateProfileGqlService } from '../services/candidate-profile-gql.service';

describe('Candidate profile integration shell', () => {
  const profile = {
    profileId: 'synthetic-profile',
    displayName: 'Test Candidate',
    occupations: [],
    educations: [],
    skills: [],
    credentials: [],
    assets: [],
    discoverabilityStatus: 'APPLIED_JOBS_ONLY',
  };
  const payload = { isSuccess: true, profile, completionScore: 37 };
  let service: {
    watchMeCandidateProfile: ReturnType<typeof vi.fn>;
    load: ReturnType<typeof vi.fn>;
  };
  let mutate: ReturnType<typeof vi.fn>;
  beforeEach(() => {
    service = {
      watchMeCandidateProfile: vi.fn(() =>
        of({ loading: false, dataState: 'complete', data: { meCandidateProfile: payload } }),
      ),
      load: vi.fn(() => of({ data: { meCandidateProfile: payload } })),
    };
    mutate = vi.fn(() => of({ data: { startMyCandidateProfile: profile.profileId } }));
    TestBed.configureTestingModule({
      imports: [BuildCandidateProfileCompletionShellComponent],
      providers: [
        provideRouter([]),
        { provide: CandidateProfileGqlService, useValue: service },
        { provide: Apollo, useValue: { mutate } },
      ],
    });
  });
  it('uses the server profile envelope and completion score', async () => {
    const fixture = TestBed.createComponent(BuildCandidateProfileCompletionShellComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    expect(fixture.componentInstance.vm().profile?.profileId).toBe(profile.profileId);
    expect(fixture.nativeElement.textContent).toContain('37%');
    expect(
      fixture.nativeElement.querySelector('a[href="/candidate/profile/occupations"]'),
    ).toBeTruthy();
  });
  it('allows a new candidate to start a profile using their name', async () => {
    service.watchMeCandidateProfile.mockReturnValue(
      of({
        loading: false,
        dataState: 'complete',
        data: {
          meCandidateProfile: { isSuccess: false, errorCode: 'CANDIDATE_PROFILE_NOT_FOUND' },
        },
      }),
    );
    const fixture = TestBed.createComponent(BuildCandidateProfileCompletionShellComponent);
    const component = fixture.componentInstance;
    expect(component.vm().state).toBe('empty');
    component.name.set('Test Candidate');
    await component.saveBasics();
    expect(mutate.mock.calls[0][0].variables).toEqual({ displayName: 'Test Candidate' });
    expect(component.vm().state).toBe('success');
  });
  it('shows a retry action after a transport error', () => {
    service.watchMeCandidateProfile.mockReturnValue(throwError(() => new Error('network')));
    const fixture = TestBed.createComponent(BuildCandidateProfileCompletionShellComponent);
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Try again');
  });
});
