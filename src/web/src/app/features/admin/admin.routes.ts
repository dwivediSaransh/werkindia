import { Routes } from '@angular/router';
import { EmployerOtpLoginComponent } from '../employer/otp-login/employer-otp-login.component';
import { AdminDashboardComponent } from './pages/admin-dashboard/admin-dashboard.component';
import { AdminPlanAndEntitlementConfigurationComponent } from './build-admin-plan-and-entitlement-configuration-ui/admin-plan-and-entitlement-configuration.component';
import { AdminJobModerationQueueComponent } from './build-admin-job-moderation-queue-ui/build-admin-job-moderation-queue-ui.component';
import { BuildAdminOrganisationVerificationUiComponent } from './build-admin-organisation-verification-ui/build-admin-organisation-verification-ui.component';
import { AdminAuditSearchPageComponent } from './build-admin-audit-search-page/admin-audit-search-page.component';
import { authGuard, personaGuard } from '../../core/auth/auth.guards';
export const adminRoutes: Routes = [
  {
    path: 'otp-login',
    component: EmployerOtpLoginComponent,
    data: { persona: 'Admin' },
    title: 'IndiaWorks — Admin sign-in',
  },
  {
    path: '',
    component: AdminDashboardComponent,
    title: 'IndiaWorks — Admin console',
    canActivate: [authGuard, personaGuard('Admin')],
  },
  {
    path: 'plans',
    component: AdminPlanAndEntitlementConfigurationComponent,
    title: 'IndiaWorks — Plans',
    canActivate: [authGuard, personaGuard('Admin')],
  },
  {
    path: 'job-moderation-queue',
    component: AdminJobModerationQueueComponent,
    title: 'IndiaWorks — Moderation',
    canActivate: [authGuard, personaGuard('Admin')],
  },
  {
    path: 'organisation-verification/:organisationId',
    component: BuildAdminOrganisationVerificationUiComponent,
    title: 'IndiaWorks — Verification',
    canActivate: [authGuard, personaGuard('Admin')],
  },
  {
    path: 'audit-search',
    component: AdminAuditSearchPageComponent,
    title: 'IndiaWorks — Audit',
    canActivate: [authGuard, personaGuard('Admin')],
  },
];
