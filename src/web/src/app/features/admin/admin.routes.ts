import { Routes } from '@angular/router';
import { AdminDashboardComponent } from './pages/admin-dashboard/admin-dashboard.component';
import { AdminPlanAndEntitlementConfigurationComponent } from './build-admin-plan-and-entitlement-configuration-ui/admin-plan-and-entitlement-configuration.component';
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
];
