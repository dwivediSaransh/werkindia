import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { ApolloTestingModule, ApolloTestingController } from 'apollo-angular/testing';
import { beforeEach, describe, expect, it } from 'vitest';
import { LiveCandidateJobsComponent } from './live-candidate-jobs.component';

describe('Live candidate search', () => {
  let component: LiveCandidateJobsComponent;
  let backend: ApolloTestingController;
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [ApolloTestingModule],
      providers: [provideRouter([]), provideHttpClient()],
    });
    backend = TestBed.inject(ApolloTestingController);
    component = TestBed.runInInjectionContext(() => new LiveCandidateJobsComponent());
  });
  it('renders server jobs and sends a trimmed keyword instead of sample data', async () => {
    const first = backend.expectOne('LiveCandidateJobs');
    first.flush({
      data: {
        jobSearch: { totalCount: 0, items: [], pageInfo: { hasNextPage: false, endCursor: null } },
      },
    });
    await new Promise((resolve) => setTimeout(resolve, 0));
    component.query = '  Driver  ';
    const done = component.search();
    const op = backend.expectOne('LiveCandidateJobs');
    expect(op.operation.variables['input'].query).toBe('Driver');
    op.flush({
      data: {
        jobSearch: {
          totalCount: 1,
          items: [
            {
              jobPostingId: 'job-1',
              title: 'Driving Associate',
              organisationName: 'Test employer',
              descriptionSnippet: 'Safe driving',
              primaryCity: 'Mumbai',
              primaryState: 'Maharashtra',
              minSalary: 22000,
              maxSalary: 28000,
              currency: 'INR',
              engagementMode: 'FULL_TIME',
              roleName: 'Courier Driver',
            },
          ],
          pageInfo: { hasNextPage: false, endCursor: null },
        },
      },
    });
    await done;
    expect(component.jobs()[0].title).toBe('Driving Associate');
    expect(component.total()).toBe(1);
    expect(component.loading()).toBe(false);
  });
  it('keeps an older response from replacing the current search', async () => {
    const first = backend.expectOne('LiveCandidateJobs');
    component.query = 'driver';
    const done = component.search();
    const second = backend.expectOne('LiveCandidateJobs');
    second.flush({
      data: {
        jobSearch: { totalCount: 0, items: [], pageInfo: { hasNextPage: false, endCursor: null } },
      },
    });
    await done;
    first.flush({
      data: {
        jobSearch: { totalCount: 99, items: [], pageInfo: { hasNextPage: false, endCursor: null } },
      },
    });
    await new Promise((resolve) => setTimeout(resolve, 0));
    expect(component.total()).toBe(0);
  });
  it('sends selected roles and carries the applied filters through pagination', async () => {
    const initial = backend.expectOne('LiveCandidateJobs');
    initial.flush({
      data: {
        jobSearch: { totalCount: 0, items: [], pageInfo: { hasNextPage: false, endCursor: null } },
      },
    });

    const roleIds = ['00000065-0000-0000-0000-000000000000'];
    const specialisationIds = ['00000001-0001-0000-0000-000000000000'];
    component.query = 'Driver';
    const filtered = component.search(false, { roleIds, specialisationIds });
    const request = backend.expectOne('LiveCandidateJobs');
    expect(request.operation.variables['input']).toMatchObject({
      query: 'Driver',
      roleIds,
      specialisationIds,
      after: null,
    });
    request.flush({
      data: {
        jobSearch: {
          totalCount: 25,
          items: [],
          pageInfo: { hasNextPage: true, endCursor: 'next' },
        },
      },
    });
    await filtered;

    component.query = 'Not submitted';
    const continued = component.search(true);
    const next = backend.expectOne('LiveCandidateJobs');
    expect(next.operation.variables['input']).toMatchObject({
      query: 'Driver',
      roleIds,
      specialisationIds,
      after: 'next',
    });
    next.flush({
      data: {
        jobSearch: { totalCount: 25, items: [], pageInfo: { hasNextPage: false, endCursor: null } },
      },
    });
    await continued;
    backend.verify();
  });
});
