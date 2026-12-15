import { Routes } from '@angular/router';
import { LiveCandidateJobsComponent } from './live-jobs/live-candidate-jobs.component';
import { EmployerOtpLoginComponent } from '../employer/otp-login/employer-otp-login.component';
import { JobDetailComponent } from './pages/job-detail/job-detail.component';
import { BuildCandidateMobileOtpLoginScreenComponent } from './build-candidate-mobile-otp-login-screen/build-candidate-mobile-otp-login-screen.component';
import { BuildCandidateProfileCompletionShellComponent } from './build-candidate-profile-completion-shell/build-candidate-profile-completion-shell.component';
import { BuildCandidateOccupationAndExperienceEditorComponent } from './build-candidate-occupation-and-experience-editor/build-candidate-occupation-and-experience-editor.component';
import { BuildCandidateEducationSkillsAndLanguagesEditorComponent } from './build-candidate-education-skills-and-languages-editor/build-candidate-education-skills-and-languages-editor.component';
import { BuildCandidateCredentialsAssetsAndWorkPreferenceEditorComponent } from './build-candidate-credentials-assets-and-work-preference-editor/build-candidate-credentials-assets-and-work-preference-editor.component';
import { BuildCandidatePrivacyDiscoverabilityControlsComponent } from './build-candidate-privacy-discoverability-controls/build-candidate-privacy-discoverability-controls.component';
import { AddSaveUnsaveBehaviorToAngularJobListDetailComponent } from './add-save-unsave-behavior-to-angular-job-list-detail/add-save-unsave-behavior-to-angular-job-list-detail.component';
import { BuildCandidateApplicationConfirmationFlowComponent } from './build-candidate-application-confirmation-flow/build-candidate-application-confirmation-flow.component';
import { BuildCandidateApplicationsListAndTimelineUiComponent } from './build-candidate-applications-list-and-timeline-ui/build-candidate-applications-list-and-timeline-ui.component';
import { BuildCandidateSavedSearchAndAlertPreferenceUiComponent } from './build-candidate-saved-search-and-alert-preference-ui/build-candidate-saved-search-and-alert-preference-ui.component';
import { BuildNotificationCenterAndPreferenceUiComponent } from './build-notification-center-and-preference-ui/build-notification-center-and-preference-ui.component';
import { MarketplaceReportsAndBlockReviewComponent } from './build-marketplace-reports-and-block-review-ui/marketplace-reports-and-block-review.component';
import { authGuard, personaGuard } from '../../core/auth/auth.guards';

export const candidateRoutes: Routes = [
  {
    path: 'otp-login',
    component: EmployerOtpLoginComponent,
    data: { persona: 'Candidate' },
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
    component: LiveCandidateJobsComponent,
    title: 'IndiaWorks — Job search',
    canActivate: [authGuard, personaGuard('Candidate')],
  },
  {
    path: 'saved-jobs',
    component: AddSaveUnsaveBehaviorToAngularJobListDetailComponent,
    title: 'IndiaWorks — Saved Jobs',
    canActivate: [authGuard, personaGuard('Candidate')],
  },
  {
    path: 'apply/:jobId',
    component: BuildCandidateApplicationConfirmationFlowComponent,
    title: 'IndiaWorks — Apply for Job',
    data: { renderMode: 'client' as const, prerender: false },
    canActivate: [authGuard, personaGuard('Candidate')],
  },
  {
    path: 'applications',
    component: BuildCandidateApplicationsListAndTimelineUiComponent,
    title: 'IndiaWorks — My Applications',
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
    path: 'alerts',
    component: BuildCandidateSavedSearchAndAlertPreferenceUiComponent,
    title: 'IndiaWorks — Saved Searches & Job Alerts',
    canActivate: [authGuard, personaGuard('Candidate')],
  },
  {
    path: 'saved-searches',
    component: BuildCandidateSavedSearchAndAlertPreferenceUiComponent,
    title: 'IndiaWorks — Saved Searches & Job Alerts',
    canActivate: [authGuard, personaGuard('Candidate')],
  },
  {
    path: 'notifications',
    component: BuildNotificationCenterAndPreferenceUiComponent,
    title: 'IndiaWorks — Notification Center & Preferences',
    canActivate: [authGuard, personaGuard('Candidate')],
  },
  {
    path: 'reports-and-blocks',
    component: MarketplaceReportsAndBlockReviewComponent,
    title: 'IndiaWorks — Marketplace Reports & Block Review',
    canActivate: [authGuard, personaGuard('Candidate')],
  },
  {
    path: '',
    redirectTo: 'jobs',
    pathMatch: 'full',
  },
];
