import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import { provideRouter } from '@angular/router';
import { Apollo } from 'apollo-angular';
import { BuildCandidateProfileCompletionShellComponent } from './build-candidate-profile-completion-shell/build-candidate-profile-completion-shell.component';
import { BuildCandidateOccupationAndExperienceEditorComponent } from './build-candidate-occupation-and-experience-editor/build-candidate-occupation-and-experience-editor.component';
import { BuildCandidateEducationSkillsAndLanguagesEditorComponent } from './build-candidate-education-skills-and-languages-editor/build-candidate-education-skills-and-languages-editor.component';
import { BuildCandidateCredentialsAssetsAndWorkPreferenceEditorComponent } from './build-candidate-credentials-assets-and-work-preference-editor/build-candidate-credentials-assets-and-work-preference-editor.component';
import { BuildCandidatePrivacyDiscoverabilityControlsComponent } from './build-candidate-privacy-discoverability-controls/build-candidate-privacy-discoverability-controls.component';
import { TaxonomyLookupService } from './create-angular-taxonomy-lookup-service-and-cached-selectors/taxonomy-lookup.service';
import { CandidateProfileGqlService } from './services/candidate-profile-gql.service';

describe('Candidate Progressive Profile Journey (IW8-132 E2E/Integration)', () => {
  let mockApollo: any;
  let mockTaxonomyService: any;
  let mockProfileGqlService: any;

  beforeEach(() => {
    mockApollo = {
      watchQuery: vi.fn().mockReturnValue({
        valueChanges: of({
          data: {
            meCandidateProfile: {
              isSuccess: true,
              completionScore: 25,
              profile: {
                profileId: 'prof-100',
                displayName: 'Asha Sharma',
                profileStatus: 'Active',
                discoverabilityStatus: 'AppliedJobsOnly',
                occupations: [],
                skills: [],
              },
            },
          },
        }),
      }),
      mutate: vi.fn().mockReturnValue(
        of({
          data: {
            updateCandidateBasicsAndPreferences: { isSuccess: true },
            updateCandidateStructuredCollections: { isSuccess: true },
            updateCandidateCredentialsAssetsAndPrivacy: { isSuccess: true },
          },
        }),
      ),
    };

    mockTaxonomyService = {
      roles: vi.fn().mockReturnValue({
        data: [{ id: 1, canonicalName: 'Driver', isActive: true }],
        stale: false,
        loading: false,
      }),
      specialisations: vi.fn().mockReturnValue({ data: [], stale: false, loading: false }),
      activeRoles: vi.fn().mockReturnValue([{ id: 1, canonicalName: 'Driver', isActive: true }]),
      specialisationsByRole: vi.fn().mockReturnValue(() => []),
      skills: vi.fn().mockReturnValue({
        data: [{ id: 10, name: 'Driving', isActive: true }],
        stale: false,
        loading: false,
      }),
      activeSkills: vi.fn().mockReturnValue([{ id: 10, name: 'Driving', isActive: true }]),
      refreshRoles: vi.fn().mockResolvedValue(undefined),
      refreshSpecialisations: vi.fn().mockResolvedValue(undefined),
      refreshSkills: vi.fn().mockResolvedValue(undefined),
    };

    mockProfileGqlService = {
      watchMeCandidateProfile: vi.fn().mockReturnValue(
        of({
          data: {
            meCandidateProfile: {
              isSuccess: true,
              completionScore: 10,
              profile: {
                profileId: 'prof-100',
                displayName: 'Test Candidate',
                occupations: [],
                educations: [],
                skills: [],
                credentials: [],
                assets: [],
                discoverabilityStatus: 'APPLIED_JOBS_ONLY',
              },
            },
          },
          loading: false,
          dataState: 'complete',
        }),
      ),
    };

    TestBed.configureTestingModule({
      imports: [
        BuildCandidateProfileCompletionShellComponent,
        BuildCandidateOccupationAndExperienceEditorComponent,
        BuildCandidateEducationSkillsAndLanguagesEditorComponent,
        BuildCandidateCredentialsAssetsAndWorkPreferenceEditorComponent,
        BuildCandidatePrivacyDiscoverabilityControlsComponent,
      ],
      providers: [
        provideRouter([]),
        { provide: Apollo, useValue: mockApollo },
        { provide: TaxonomyLookupService, useValue: mockTaxonomyService },
        { provide: CandidateProfileGqlService, useValue: mockProfileGqlService },
      ],
    });
  });

  it('Progressive Journey: OTP candidate starts with empty shell, adds occupations, education, credentials and sets privacy', async () => {
    // Step 1: Candidate renders Profile Completion Shell with empty / initial state
    const shellFixture = TestBed.createComponent(BuildCandidateProfileCompletionShellComponent);
    shellFixture.detectChanges();
    await shellFixture.whenStable();
    expect(shellFixture.nativeElement).toBeTruthy();

    // Step 2: Candidate edits occupations and experience
    const occFixture = TestBed.createComponent(
      BuildCandidateOccupationAndExperienceEditorComponent,
    );
    occFixture.detectChanges();
    await occFixture.whenStable();
    const occComponent = occFixture.componentInstance;
    occComponent.selectPrimaryRole(1);
    occComponent.setExperienceYears(2);
    await occComponent.onSave();
    expect(occComponent.vm().state).toBe('success');

    // Step 3: Candidate adds education and skills
    const eduFixture = TestBed.createComponent(
      BuildCandidateEducationSkillsAndLanguagesEditorComponent,
    );
    eduFixture.detectChanges();
    await eduFixture.whenStable();
    const eduComponent = eduFixture.componentInstance;
    eduComponent.selectEducationLevel('HIGH_SCHOOL');
    await eduComponent.saveEducation();
    expect(eduComponent.vm().education.state).toBe('success');

    // Step 4: Candidate adds work preferences and credentials
    const prefFixture = TestBed.createComponent(
      BuildCandidateCredentialsAssetsAndWorkPreferenceEditorComponent,
    );
    prefFixture.detectChanges();
    await prefFixture.whenStable();
    const prefComponent = prefFixture.componentInstance;
    prefComponent.setPreferredWorkType('FULL_TIME');
    prefComponent.setWillingToRelocate(true);
    await prefComponent.onSave();
    expect(prefComponent.vm().state).toBe('success');

    // Step 5: Candidate explicitly changes discoverability for verified employers
    const privacyFixture = TestBed.createComponent(
      BuildCandidatePrivacyDiscoverabilityControlsComponent,
    );
    privacyFixture.detectChanges();
    await privacyFixture.whenStable();
    const privacyComponent = privacyFixture.componentInstance;
    privacyComponent.setDiscoverability(true);
    privacyComponent.setNotificationConsent(true);
    await privacyComponent.onSave();
    expect(privacyComponent.vm().state).toBe('success');
  });
});
