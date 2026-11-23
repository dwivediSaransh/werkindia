import { ComponentFixture, TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import { BuildLocationRadiusAndWorkModeTypeFilterControlsComponent } from './build-location-radius-and-work-mode-type-filter-controls.component';
import { CandidateJobsFeatureStoreService } from '../create-angular-candidate-jobs-feature-store/candidate-jobs-feature-store.service';

describe('BuildLocationRadiusAndWorkModeTypeFilterControlsComponent', () => {
  let component: BuildLocationRadiusAndWorkModeTypeFilterControlsComponent;
  let fixture: ComponentFixture<BuildLocationRadiusAndWorkModeTypeFilterControlsComponent>;
  let storeMock: Partial<CandidateJobsFeatureStoreService>;

  beforeEach(async () => {
    const storeStateSignal = signal({
      query: {},
      facets: {
        roleIds: {},
        specialisationIds: {},
        workModes: { ONSITE: 15, REMOTE: 8, HYBRID: 5, FIELD: 3 },
        engagementModes: { FULL_TIME: 20, PART_TIME: 6, CONTRACT: 4, GIG: 2 },
      } as any,
      feed: null,
      loading: false,
      error: null,
      lastSearchState: null,
    });

    storeMock = {
      getState: () => storeStateSignal,
    };

    await TestBed.configureTestingModule({
      imports: [BuildLocationRadiusAndWorkModeTypeFilterControlsComponent],
      providers: [{ provide: CandidateJobsFeatureStoreService, useValue: storeMock }],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildLocationRadiusAndWorkModeTypeFilterControlsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should calculate contextual facet counts for work modes and engagement modes', () => {
    const workModes = component.workModeOptions();
    expect(workModes.find((m) => m.id === 'ONSITE')?.count).toBe(15);
    expect(workModes.find((m) => m.id === 'REMOTE')?.count).toBe(8);

    const engagement = component.engagementModeOptions();
    expect(engagement.find((e) => e.id === 'FULL_TIME')?.count).toBe(20);
    expect(engagement.find((e) => e.id === 'GIG')?.count).toBe(2);
  });

  it('should emit location filter changes', () => {
    const spy = vi.spyOn(component.filterChange, 'emit');
    component.setLocation('Bengaluru');
    expect(spy).toHaveBeenCalledWith({
      location: 'Bengaluru',
    });
  });

  it('should emit radius filter changes', () => {
    const spy = vi.spyOn(component.filterChange, 'emit');
    component.setRadius(25);
    expect(spy).toHaveBeenCalledWith({
      radius: 25,
    });
  });

  it('should toggle work modes and emit', () => {
    const spy = vi.spyOn(component.filterChange, 'emit');
    component.toggleWorkMode('REMOTE');
    expect(spy).toHaveBeenCalledWith({
      workModes: ['REMOTE'],
    });

    // Toggle off
    component.toggleWorkMode('REMOTE');
    expect(spy).toHaveBeenCalledWith({});
  });

  it('should toggle engagement modes and emit', () => {
    const spy = vi.spyOn(component.filterChange, 'emit');
    component.toggleEngagementMode('FULL_TIME');
    expect(spy).toHaveBeenCalledWith({
      engagementModes: ['FULL_TIME'],
    });
  });

  it('should reset filters to initial state and emit', () => {
    component.setLocation('Mumbai');
    component.setRadius(50);
    component.toggleWorkMode('HYBRID');
    component.toggleEngagementMode('CONTRACT');

    const spy = vi.spyOn(component.filterChange, 'emit');
    component.resetFilters();

    expect(spy).toHaveBeenCalledWith({});
  });
});
