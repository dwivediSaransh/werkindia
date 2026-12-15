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
    title: 'IndiaWorks — Shared Job',
    data: { renderMode: 'client' as const },
  },
  {
    path: 'j/:code',
    loadComponent: () =>
      import('./features/candidate/configure-angular-app-links-universal-link-compatible-routes/configure-angular-app-links-universal-link-compatible-routes.component').then(
        (m) => m.ConfigureAngularAppLinksUniversalLinkCompatibleRoutesComponent,
      ),
    title: 'IndiaWorks — Shared Job',
    data: { renderMode: 'client' as const },
  },
  {
    path: '',
    redirectTo: 'candidate/jobs',
    pathMatch: 'full',
  },
  {
    path: '**',
    component: NotFoundComponent,
    title: 'IndiaWorks — Page not found',
  },
];
