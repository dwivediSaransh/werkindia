import { ComponentFixture, TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import { BuildEmployerTrustSourceFiltersAndSortMenuComponent } from './build-employer-trust-source-filters-and-sort-menu.component';
import { CandidateJobsFeatureStoreService } from '../create-angular-candidate-jobs-feature-store/candidate-jobs-feature-store.service';

describe('BuildEmployerTrustSourceFiltersAndSortMenuComponent', () => {
  let component: BuildEmployerTrustSourceFiltersAndSortMenuComponent;
  let fixture: ComponentFixture<BuildEmployerTrustSourceFiltersAndSortMenuComponent>;
  let storeMock: Partial<CandidateJobsFeatureStoreService>;

  beforeEach(async () => {
    const storeStateSignal = signal({
      query: {},
      facets: null,
      feed: null,
      loading: false,
      error: null,
      lastSearchState: null,
    });

    storeMock = {
      getState: () => storeStateSignal,
    };

    await TestBed.configureTestingModule({
      imports: [BuildEmployerTrustSourceFiltersAndSortMenuComponent],
      providers: [{ provide: CandidateJobsFeatureStoreService, useValue: storeMock }],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildEmployerTrustSourceFiltersAndSortMenuComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should toggle verified employer and emit', () => {
    const spy = vi.spyOn(component.filterChange, 'emit');
    component.toggleVerifiedEmployer();
    expect(component.verifiedEmployerOnly()).toBe(true);
    expect(spy).toHaveBeenCalledWith({
      verifiedEmployer: true,
      sortBy: 'RELEVANCE',
    });

    component.toggleVerifiedEmployer();
    expect(component.verifiedEmployerOnly()).toBe(false);
    expect(spy).toHaveBeenCalledWith({
      sortBy: 'RELEVANCE',
    });
  });

  it('should toggle direct employer and emit', () => {
    const spy = vi.spyOn(component.filterChange, 'emit');
    component.toggleDirectEmployer();
    expect(component.directEmployerOnly()).toBe(true);
    expect(spy).toHaveBeenCalledWith({
      directEmployer: true,
      sortBy: 'RELEVANCE',
    });
  });

  it('should set sort option and emit', () => {
    const spy = vi.spyOn(component.filterChange, 'emit');
    component.setSort('NEWEST');
    expect(component.selectedSort()).toBe('NEWEST');
    expect(spy).toHaveBeenCalledWith({
      sortBy: 'NEWEST',
    });

    component.setSort('SALARY_HIGH_TO_LOW');
    expect(spy).toHaveBeenCalledWith({
      sortBy: 'SALARY_HIGH_TO_LOW',
    });
  });

  it('should reset filters to initial state and emit', () => {
    component.toggleVerifiedEmployer();
    component.toggleDirectEmployer();
    component.setSort('NEAREST');

    const spy = vi.spyOn(component.filterChange, 'emit');
    component.resetFilters();

    expect(spy).toHaveBeenCalledWith({
      sortBy: 'RELEVANCE',
    });
  });
});
