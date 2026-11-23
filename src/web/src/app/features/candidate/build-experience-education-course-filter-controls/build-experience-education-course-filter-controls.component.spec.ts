import { ComponentFixture, TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import { BuildExperienceEducationCourseFilterControlsComponent } from './build-experience-education-course-filter-controls.component';
import { CandidateJobsFeatureStoreService } from '../create-angular-candidate-jobs-feature-store/candidate-jobs-feature-store.service';

describe('BuildExperienceEducationCourseFilterControlsComponent', () => {
  let component: BuildExperienceEducationCourseFilterControlsComponent;
  let fixture: ComponentFixture<BuildExperienceEducationCourseFilterControlsComponent>;
  let storeMock: Partial<CandidateJobsFeatureStoreService>;

  beforeEach(async () => {
    const storeStateSignal = signal({
      query: {},
      facets: {
        roleIds: {},
        specialisationIds: {},
        workModes: {},
        engagementModes: {},
        experienceBucketCounts: {
          FRESHER: 30,
          '1_3_YEARS': 45,
          '3_5_YEARS': 20,
          '5_PLUS_YEARS': 10,
        },
        educationLevelCounts: {
          '10TH_PASS': 12,
          '12TH_PASS': 25,
          DIPLOMA: 18,
          GRADUATE: 50,
          POST_GRADUATE: 15,
        },
        courseCodeCounts: { BTECH: 22, BCOM: 14, BA: 8, BSC: 11, ITI: 9 },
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
      imports: [BuildExperienceEducationCourseFilterControlsComponent],
      providers: [{ provide: CandidateJobsFeatureStoreService, useValue: storeMock }],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildExperienceEducationCourseFilterControlsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should compute option counts correctly from facets', () => {
    const exp = component.experienceOptions();
    expect(exp.find((e) => e.id === 'FRESHER')?.count).toBe(30);
    expect(exp.find((e) => e.id === '1_3_YEARS')?.count).toBe(45);

    const edu = component.educationOptions();
    expect(edu.find((e) => e.id === 'GRADUATE')?.count).toBe(50);

    const courses = component.courseOptions();
    expect(courses.find((c) => c.id === 'BTECH')?.count).toBe(22);
  });

  it('should toggle experience bucket and emit', () => {
    const spy = vi.spyOn(component.filterChange, 'emit');
    component.toggleExperienceBucket('FRESHER');
    expect(spy).toHaveBeenCalledWith({
      experienceBucketIds: ['FRESHER'],
    });

    // Toggle off
    component.toggleExperienceBucket('FRESHER');
    expect(spy).toHaveBeenCalledWith({});
  });

  it('should toggle education level and emit', () => {
    const spy = vi.spyOn(component.filterChange, 'emit');
    component.toggleEducationLevel('GRADUATE');
    expect(spy).toHaveBeenCalledWith({
      educationLevelIds: ['GRADUATE'],
    });
  });

  it('should toggle course code and emit', () => {
    const spy = vi.spyOn(component.filterChange, 'emit');
    component.toggleCourseCode('BTECH');
    expect(spy).toHaveBeenCalledWith({
      courseCodeIds: ['BTECH'],
    });
  });

  it('should reset filters to initial state and emit', () => {
    component.toggleExperienceBucket('FRESHER');
    component.toggleEducationLevel('GRADUATE');
    component.toggleCourseCode('BTECH');

    const spy = vi.spyOn(component.filterChange, 'emit');
    component.resetFilters();

    expect(spy).toHaveBeenCalledWith({});
  });
});
