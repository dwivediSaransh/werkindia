import { Routes } from '@angular/router';
import { AdminDashboardComponent } from './pages/admin-dashboard/admin-dashboard.component';
import { AdminPlanAndEntitlementConfigurationComponent } from './build-admin-plan-and-entitlement-configuration-ui/admin-plan-and-entitlement-configuration.component';
import { AdminJobModerationQueueComponent } from './build-admin-job-moderation-queue-ui/build-admin-job-moderation-queue-ui.component';
import { BuildAdminOrganisationVerificationUiComponent } from './build-admin-organisation-verification-ui/build-admin-organisation-verification-ui.component';
import { AdminAuditSearchPageComponent } from './build-admin-audit-search-page/admin-audit-search-page.component';
import { authGuard, personaGuard } from '../../core/auth/auth.guards';

export const adminRoutes: Routes = [
  {
    path: '',
    component: AdminDashboardComponent,
    title: 'IndiaWorks — Admin console',
  },
  {
    path: 'plans',
    component: AdminPlanAndEntitlementConfigurationComponent,
    title: 'IndiaWorks — Plan & Entitlement Configuration',
    canActivate: [authGuard, personaGuard('Admin')],
  },
  {
    path: 'job-moderation-queue',
    component: AdminJobModerationQueueComponent,
    title: 'IndiaWorks — Job Moderation Queue',
    canActivate: [authGuard, personaGuard('Admin')],
  },
  {
    path: 'organisation-verification/:organisationId',
    component: BuildAdminOrganisationVerificationUiComponent,
    title: 'IndiaWorks — Organisation verification',
    canActivate: [authGuard, personaGuard('Admin')],
  },
  {
    path: 'audit-search',
    component: AdminAuditSearchPageComponent,
    title: 'IndiaWorks — Admin Audit Search',
    canActivate: [authGuard, personaGuard('Admin')],
  },
];
