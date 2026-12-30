import { Routes } from '@angular/router';
import { NotFoundComponent } from './shared/pages/not-found/not-found.component';

export const routes: Routes = [
  {
    path: 'candidate',
    loadChildren: () =>
      import('./features/candidate/candidate.routes').then((m) => m.candidateRoutes),
  },
  {
    path: 'employer',
    loadChildren: () => import('./features/employer/employer.routes').then((m) => m.employerRoutes),
  },
  {
    path: 'admin',
    loadChildren: () => import('./features/admin/admin.routes').then((m) => m.adminRoutes),
  },
  {
    path: 'share',
    loadChildren: () => import('./features/public/public.routes').then((m) => m.publicRoutes),
  },
  {
    path: 'j/:code/:slug',
    loadComponent: () =>
      import('./features/candidate/configure-angular-app-links-universal-link-compatible-routes/configure-angular-app-links-universal-link-compatible-routes.component').then(
        (m) => m.ConfigureAngularAppLinksUniversalLinkCompatibleRoutesComponent,
      ),
    title: 'Jobleu — Shared Job',
    data: { renderMode: 'client' as const },
  },
  {
    path: 'j/:code',
    loadComponent: () =>
      import('./features/candidate/configure-angular-app-links-universal-link-compatible-routes/configure-angular-app-links-universal-link-compatible-routes.component').then(
        (m) => m.ConfigureAngularAppLinksUniversalLinkCompatibleRoutesComponent,
      ),
    title: 'Jobleu — Shared Job',
    data: { renderMode: 'client' as const },
  },
  {
    path: 'privacy',
    loadComponent: () =>
      import('./features/public/pages/privacy-policy/privacy-policy.component').then(
        (m) => m.PrivacyPolicyComponent,
      ),
    title: 'Jobleu — Privacy Policy',
  },
  {
    path: 'terms',
    loadComponent: () =>
      import('./features/public/pages/terms-of-service/terms-of-service.component').then(
        (m) => m.TermsOfServiceComponent,
      ),
    title: 'Jobleu — Terms of Service',
  },
  {
    path: '',
    redirectTo: 'candidate/jobs',
    pathMatch: 'full',
  },
  {
    path: '**',
    component: NotFoundComponent,
    title: 'Jobleu — Page not found',
  },
];
