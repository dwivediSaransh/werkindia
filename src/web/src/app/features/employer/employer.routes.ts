import { Routes } from '@angular/router';
import { EmployerDashboardComponent } from './pages/employer-dashboard/employer-dashboard.component';
import { EmployerOtpLoginComponent } from './otp-login/employer-otp-login.component';
import { BuildEmployerTeamInvitationUiComponent } from './build-employer-team-invitation-ui/build-employer-team-invitation-ui.component';
import { BuildEmployerOrganisationSetupUiComponent } from './build-employer-organisation-setup-ui/build-employer-organisation-setup-ui.component';
import { BuildAngularFiveCandidatePaywallModalComponent } from './build-angular-five-candidate-paywall-modal/paywall-modal.component';
import { BuildEmployerBillingAndSubscriptionPageComponent } from './build-employer-billing-and-subscription-page/build-employer-billing-and-subscription-page.component';
import type { CreateAngularEmployerJobWizardShellComponent } from './create-angular-employer-job-wizard-shell/create-angular-employer-job-wizard-shell.component';
import { BuildEmployerJobListAndStatusFiltersComponent } from './build-employer-job-list-and-status-filters/build-employer-job-list-and-status-filters.component';
import { BuildEmployerJobDetailAndLifecycleActionsComponent } from './build-employer-job-detail-and-lifecycle-actions/build-employer-job-detail-and-lifecycle-actions.component';
import { BuildEmployerApplicantsListWithMaskedCardsComponent } from './build-employer-applicants-list-with-masked-cards/build-employer-applicants-list-with-masked-cards.component';
import { IntegrateFiveFreeUnlockIntoApplicantDetailComponent } from './integrate-five-free-unlock-into-applicant-detail/integrate-five-free-unlock-into-applicant-detail.component';
import { BuildEmployerCandidateProfileWorkspaceComponent } from './build-employer-candidate-profile-workspace/build-employer-candidate-profile-workspace.component';
import { ExposeInterviewGraphqlOperationsAndEmployerUiComponent } from './expose-interview-graphql-operations-and-employer-ui/expose-interview-graphql-operations-and-employer-ui.component';
import { ExposeOfferGraphqlOperationsAndEmployerUiComponent } from './expose-offer-graphql-operations-and-employer-ui/expose-offer-graphql-operations-and-employer-ui.component';
import { BuildEmployerCandidateDatabaseSearchPageComponent } from './build-employer-candidate-database-search-page/build-employer-candidate-database-search-page.component';
import { BuildEmployerPromoteJobUiComponent } from './build-employer-promote-job-ui/build-employer-promote-job-ui.component';
import { BuildAddOnPurchaseUiComponent } from './build-add-on-purchase-ui/build-add-on-purchase-ui.component';
import { authGuard, personaGuard } from '../../core/auth/auth.guards';

export const employerRoutes: Routes = [
  {
    path: 'otp-login',
    component: EmployerOtpLoginComponent,
    title: 'Jobleu — Employer OTP Login',
    // Public: intentionally not guarded.
  },
  {
    path: 'accept-invitation/:invitationId',
    loadComponent: () =>
      import('./accept-invitation/accept-invitation.component').then(
        (module) => module.AcceptInvitationComponent,
      ),
    title: 'Jobleu — Join organisation',
    canActivate: [authGuard, personaGuard('Employer')],
  },
  {
    path: 'organisation-setup',
    component: BuildEmployerOrganisationSetupUiComponent,
    title: 'Jobleu — Organisation Setup',
    canActivate: [authGuard, personaGuard('Employer')],
  },
  {
    path: 'team-invitation',
    component: BuildEmployerTeamInvitationUiComponent,
    title: 'Jobleu — Team Invitation',
    canActivate: [authGuard, personaGuard('Employer')],
  },
  {
    path: 'paywall-modal',
    component: BuildAngularFiveCandidatePaywallModalComponent,
    title: 'Jobleu — Candidate Paywall',
    canActivate: [authGuard, personaGuard('Employer')],
  },
  {
    path: 'billing',
    component: BuildEmployerBillingAndSubscriptionPageComponent,
    title: 'Jobleu — Employer Billing',
    canActivate: [authGuard, personaGuard('Employer')],
  },
  {
    path: 'add-ons',
    component: BuildAddOnPurchaseUiComponent,
    title: 'Jobleu — Purchase Add-ons',
    canActivate: [authGuard, personaGuard('Employer')],
  },

  {
    path: '',
    component: EmployerDashboardComponent,
    title: 'Jobleu — Employer workspace',
    canActivate: [authGuard, personaGuard('Employer')],
  },
  {
    path: 'jobs',
    component: BuildEmployerJobListAndStatusFiltersComponent,
    title: 'Jobleu — Employer jobs',
    canActivate: [authGuard, personaGuard('Employer')],
  },
  {
    path: 'jobs/:id',
    component: BuildEmployerJobDetailAndLifecycleActionsComponent,
    title: 'Jobleu — Job Details',
    canActivate: [authGuard, personaGuard('Employer')],
  },
  {
    path: 'jobs/:id/promote',
    component: BuildEmployerPromoteJobUiComponent,
    title: 'Jobleu — Promote Job',
    canActivate: [authGuard, personaGuard('Employer')],
  },
  {
    path: 'jobs/:id/applicants',
    component: BuildEmployerApplicantsListWithMaskedCardsComponent,
    title: 'Jobleu — Job Applicants',
    canActivate: [authGuard, personaGuard('Employer')],
  },
  {
    path: 'jobs/:id/applicants/:candidateId',
    component: IntegrateFiveFreeUnlockIntoApplicantDetailComponent,
    title: 'Jobleu — Candidate Applicant Detail',
    canActivate: [authGuard, personaGuard('Employer')],
  },
  {
    path: 'candidates',
    component: BuildEmployerCandidateDatabaseSearchPageComponent,
    title: 'Jobleu — Candidate Database Search',
    canActivate: [authGuard, personaGuard('Employer')],
  },
  {
    path: 'candidates/:candidateId',
    component: BuildEmployerCandidateProfileWorkspaceComponent,
    title: 'Jobleu — Candidate Profile Workspace',
    canActivate: [authGuard, personaGuard('Employer')],
  },
  {
    path: 'interviews/:applicationId',
    component: ExposeInterviewGraphqlOperationsAndEmployerUiComponent,
    title: 'Jobleu — Interview Management',
    canActivate: [authGuard, personaGuard('Employer')],
  },
  {
    path: 'offers/:applicationId',
    component: ExposeOfferGraphqlOperationsAndEmployerUiComponent,
    title: 'Jobleu — Job Offer Management',
    canActivate: [authGuard, personaGuard('Employer')],
  },
  {
    path: 'create-job',
    loadComponent: () =>
      import('./create-angular-employer-job-wizard-shell/create-angular-employer-job-wizard-shell.component').then(
        (module) => module.CreateAngularEmployerJobWizardShellComponent,
      ),
    title: 'Jobleu — Create Job',
    canActivate: [authGuard, personaGuard('Employer')],
    canDeactivate: [
      (component: CreateAngularEmployerJobWizardShellComponent) => component.canDeactivate(),
    ],
  },
];
