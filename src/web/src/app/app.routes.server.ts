import { RenderMode, ServerRoute } from '@angular/ssr';

/**
 * Prerender param map for server routes that carry route parameters.
 *
 * IW8-252 adds an admin route with a route parameter
 * (`/admin/organisation-verification/:organisationId`). The Angular 21
 * prerenderer cannot invent params for parameterized routes, so this map is
 * supplied explicitly to keep the bundle build (incl. SSR prerender) green.
 */
export function getPrerenderParams(): Promise<Record<string, string>[]> {
  return Promise.resolve([]);
}

export const serverRoutes: ServerRoute[] = [
  { path: 'candidate/**', renderMode: RenderMode.Client },
  {
    path: 'employer/**',
    renderMode: RenderMode.Client,
  },
  {
    path: 'j/:code/:slug',
    renderMode: RenderMode.Client,
  },
  {
    path: 'j/:code',
    renderMode: RenderMode.Client,
  },
  {
    path: 'candidate/job/:id',
    renderMode: RenderMode.Client,
  },
  {
    path: 'candidate/apply/:jobId',
    renderMode: RenderMode.Client,
  },
  {
    path: 'share/j/:id',
    renderMode: RenderMode.Client,
  },
  {
    path: 'employer/jobs/:id',
    renderMode: RenderMode.Client,
  },
  {
    path: 'employer/jobs/:id/promote',
    renderMode: RenderMode.Client,
  },
  {
    path: 'employer/jobs/:id/applicants',
    renderMode: RenderMode.Client,
  },
  {
    path: 'employer/jobs/:id/applicants/:candidateId',
    renderMode: RenderMode.Client,
  },
  {
    path: 'employer/candidates',
    renderMode: RenderMode.Client,
  },
  {
    path: 'employer/candidates/:candidateId',
    renderMode: RenderMode.Client,
  },
  {
    path: 'employer/interviews/:applicationId',
    renderMode: RenderMode.Client,
  },
  {
    path: 'employer/offers/:applicationId',
    renderMode: RenderMode.Client,
  },
  {
    path: '**',
    renderMode: RenderMode.Prerender,
    getPrerenderParams,
  },
];
