import { ComponentFixture, TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import { BuildSalaryShiftFreshnessUrgencyFilterControlsComponent } from './build-salary-shift-freshness-urgency-filter-controls.component';
import { CandidateJobsFeatureStoreService } from '../create-angular-candidate-jobs-feature-store/candidate-jobs-feature-store.service';

describe('BuildSalaryShiftFreshnessUrgencyFilterControlsComponent', () => {
  let component: BuildSalaryShiftFreshnessUrgencyFilterControlsComponent;
  let fixture: ComponentFixture<BuildSalaryShiftFreshnessUrgencyFilterControlsComponent>;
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
      imports: [BuildSalaryShiftFreshnessUrgencyFilterControlsComponent],
      providers: [{ provide: CandidateJobsFeatureStoreService, useValue: storeMock }],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildSalaryShiftFreshnessUrgencyFilterControlsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should set salary minimum and emit', () => {
    const spy = vi.spyOn(component.filterChange, 'emit');
    component.setSalaryMin(20000);
    expect(spy).toHaveBeenCalledWith({
      salaryMin: 20000,
    });
  });

  it('should set salary maximum and emit', () => {
    const spy = vi.spyOn(component.filterChange, 'emit');
    component.setSalaryMax(50000);
    expect(spy).toHaveBeenCalledWith({
      salaryMax: 50000,
    });
  });

  it('should toggle shift preference and emit', () => {
    const spy = vi.spyOn(component.filterChange, 'emit');
    component.toggleShift('NIGHT');
    expect(spy).toHaveBeenCalledWith({
      shift: ['NIGHT'],
    });

    // Toggle off
    component.toggleShift('NIGHT');
    expect(spy).toHaveBeenCalledWith({});
  });

  it('should set posted within freshness and toggle off if clicked again', () => {
    const spy = vi.spyOn(component.filterChange, 'emit');
    component.setPostedWithin('7_DAYS');
    expect(spy).toHaveBeenCalledWith({
      postedWithin: '7_DAYS',
    });

    component.setPostedWithin('7_DAYS');
    expect(spy).toHaveBeenCalledWith({});
  });

  it('should set urgency filter and emit', () => {
    const spy = vi.spyOn(component.filterChange, 'emit');
    component.setUrgency('URGENT');
    expect(spy).toHaveBeenCalledWith({
      urgency: 'URGENT',
    });
  });

  it('should reset filters to initial state and emit', () => {
    component.setSalaryMin(25000);
    component.setSalaryMax(45000);
    component.toggleShift('DAY');
    component.setPostedWithin('24_HOURS');
    component.setUrgency('URGENT');

    const spy = vi.spyOn(component.filterChange, 'emit');
    component.resetFilters();

    expect(spy).toHaveBeenCalledWith({});
  });
});
