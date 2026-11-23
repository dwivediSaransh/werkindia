import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { JobPortalComponent } from './job-portal.component';
import { JobService } from './job.service';

describe('Job board preview actions and filters', () => {
  let component: JobPortalComponent;
  beforeEach(() => {
    vi.useFakeTimers();
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    component = TestBed.runInInjectionContext(() => new JobPortalComponent());
  });
  afterEach(() => {
    vi.clearAllTimers();
    vi.useRealTimers();
  });

  it('sorts newest sample listings by their displayed age', () => {
    component.setFilter('sortBy', 'newest');
    const jobs = component.filteredJobs();
    const age = (value: string) =>
      value.startsWith('Today') ? 0 : value === 'Yesterday' ? 1 : Number.parseInt(value, 10);
    const ages = jobs.map((job) => age(job.postedDate));
    expect(ages).toEqual([...ages].sort((a, b) => a - b));
  });

  it('resets a zero-result search and combined filters', () => {
    component.setFilter('query', 'no-matching-role');
    component.setFilter('city', 'Mumbai');
    expect(component.filteredJobs()).toHaveLength(0);
    component.resetFilters();
    expect(component.filteredJobs().length).toBe(TestBed.inject(JobService).jobs().length);
  });

  it('explains preview applications without collecting candidate details', () => {
    component.startApplication(TestBed.inject(JobService).jobs()[0]);
    expect(component.activeModal()).toBeNull();
    expect(component.toastMessage()).toContain('Applications are not open');
  });
});
