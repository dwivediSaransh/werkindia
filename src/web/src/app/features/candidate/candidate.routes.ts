import { Routes } from '@angular/router';
import { JobPortalComponent } from '../job-portal/job-portal.component';
import { JobDetailComponent } from './pages/job-detail/job-detail.component';
import { BuildCandidateMobileOtpLoginScreenComponent } from './build-candidate-mobile-otp-login-screen/build-candidate-mobile-otp-login-screen.component';
import { BuildCandidateProfileCompletionShellComponent } from './build-candidate-profile-completion-shell/build-candidate-profile-completion-shell.component';
import { BuildCandidateOccupationAndExperienceEditorComponent } from './build-candidate-occupation-and-experience-editor/build-candidate-occupation-and-experience-editor.component';
import { BuildCandidateEducationSkillsAndLanguagesEditorComponent } from './build-candidate-education-skills-and-languages-editor/build-candidate-education-skills-and-languages-editor.component';
import { BuildCandidateCredentialsAssetsAndWorkPreferenceEditorComponent } from './build-candidate-credentials-assets-and-work-preference-editor/build-candidate-credentials-assets-and-work-preference-editor.component';
import { BuildCandidatePrivacyDiscoverabilityControlsComponent } from './build-candidate-privacy-discoverability-controls/build-candidate-privacy-discoverability-controls.component';
import { authGuard, personaGuard } from '../../core/auth/auth.guards';

export const candidateRoutes: Routes = [
  {
    path: 'otp-login',
    component: BuildCandidateMobileOtpLoginScreenComponent,
    title: 'IndiaWorks — Candidate OTP Login',
    // Public: intentionally not guarded — unauthenticated users must reach this.
  },
  {
    path: 'profile',
    component: BuildCandidateProfileCompletionShellComponent,
    title: 'IndiaWorks — Candidate Profile',
    canActivate: [authGuard, personaGuard('Candidate')],
  },
  {
    path: 'profile/occupations',
    component: BuildCandidateOccupationAndExperienceEditorComponent,
    title: 'IndiaWorks — Candidate Occupations',
    canActivate: [authGuard, personaGuard('Candidate')],
  },
  {
    path: 'profile/education',
    component: BuildCandidateEducationSkillsAndLanguagesEditorComponent,
    title: 'IndiaWorks — Candidate Education, Skills & Languages',
    canActivate: [authGuard, personaGuard('Candidate')],
  },
  {
    path: 'profile/preferences',
    component: BuildCandidateCredentialsAssetsAndWorkPreferenceEditorComponent,
    title: 'IndiaWorks — Candidate Credentials, Assets & Preferences',
    canActivate: [authGuard, personaGuard('Candidate')],
  },
  {
    path: 'profile/privacy',
    component: BuildCandidatePrivacyDiscoverabilityControlsComponent,
    title: 'IndiaWorks — Candidate Privacy & Discoverability',
    canActivate: [authGuard, personaGuard('Candidate')],
  },
  {
    path: 'jobs',
    component: JobPortalComponent,
    title: 'IndiaWorks — Job search',
    canActivate: [authGuard, personaGuard('Candidate')],
  },
  {
    path: 'job/:id',
    component: JobDetailComponent,
    title: 'IndiaWorks — Job detail',
    data: { renderMode: 'client' as const },
    canActivate: [authGuard, personaGuard('Candidate')],
  },
  {
    path: '',
    redirectTo: 'jobs',
    pathMatch: 'full',
  },
];
