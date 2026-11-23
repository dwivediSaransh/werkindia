import { ComponentFixture, TestBed } from '@angular/core/testing';
import { signal, computed } from '@angular/core';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import { BuildJobSearchTextAndTaxonomyFilterSheetComponent } from './build-job-search-text-and-taxonomy-filter-sheet.component';
import { TaxonomyLookupService } from '../create-angular-taxonomy-lookup-service-and-cached-selectors/taxonomy-lookup.service';
import { CandidateJobsFeatureStoreService } from '../create-angular-candidate-jobs-feature-store/candidate-jobs-feature-store.service';

describe('BuildJobSearchTextAndTaxonomyFilterSheetComponent', () => {
  let component: BuildJobSearchTextAndTaxonomyFilterSheetComponent;
  let fixture: ComponentFixture<BuildJobSearchTextAndTaxonomyFilterSheetComponent>;
  let taxonomyServiceMock: Partial<TaxonomyLookupService>;
  let candidateJobsStoreMock: Partial<CandidateJobsFeatureStoreService>;

  beforeEach(async () => {
    taxonomyServiceMock = {
      refreshJobFamilies: vi.fn(),
      refreshRoles: vi.fn(),
      refreshSpecialisations: vi.fn(),
      refreshWorkContexts: vi.fn(),
      jobFamilies: signal({
        data: [
          {
            id: 1,
            code: 'ENG',
            name: 'Engineering',
            parentCode: null,
            parentName: null,
            taxonomyVersionId: 1,
            taxonomyVersion: '1.0',
            isActive: true,
            createdAt: '',
          },
        ],
        loading: false,
        error: null,
        errorCode: null,
        stale: false,
      }),
      roles: signal({
        data: [
          {
            id: 101,
            canonicalName: 'Software Engineer',
            slug: 'software-engineer',
            jobFamilyId: 1,
            jobFamilyCode: 'ENG',
            jobFamilyName: 'Engineering',
            taxonomyVersionId: 1,
            taxonomyVersion: '1.0',
            isActive: true,
            validFrom: '',
            validTo: '',
            createdAt: '',
          },
        ],
        loading: false,
        error: null,
        errorCode: null,
        stale: false,
      }),
      specialisations: signal({
        data: [
          {
            id: 1001,
            roleId: 101,
            roleCanonicalName: 'Software Engineer',
            roleSlug: 'se',
            name: 'Frontend',
            code: 'FE',
            parentCode: null,
            parentName: null,
            isActive: true,
            createdAt: '',
          },
        ],
        loading: false,
        error: null,
        errorCode: null,
        stale: false,
      }),
      workContexts: signal({
        data: [
          {
            id: 2001,
            roleId: 101,
            roleCanonicalName: 'Software Engineer',
            roleSlug: 'se',
            code: 'REMOTE',
            name: 'Remote',
            isActive: true,
            createdAt: '',
          },
        ],
        loading: false,
        error: null,
        errorCode: null,
        stale: false,
      }),
      activeJobFamilies: computed(() => [
        {
          id: 1,
          code: 'ENG',
          name: 'Engineering',
          parentCode: null,
          parentName: null,
          taxonomyVersionId: 1,
          taxonomyVersion: '1.0',
          isActive: true,
          createdAt: '',
        },
      ]),
      activeRoles: computed(() => [
        {
          id: 101,
          canonicalName: 'Software Engineer',
          slug: 'software-engineer',
          jobFamilyId: 1,
          jobFamilyCode: 'ENG',
          jobFamilyName: 'Engineering',
          taxonomyVersionId: 1,
          taxonomyVersion: '1.0',
          isActive: true,
          validFrom: '',
          validTo: '',
          createdAt: '',
        },
      ]),
      activeSpecialisations: computed(() => [
        {
          id: 1001,
          roleId: 101,
          roleCanonicalName: 'Software Engineer',
          roleSlug: 'se',
          name: 'Frontend',
          code: 'FE',
          parentCode: null,
          parentName: null,
          isActive: true,
          createdAt: '',
        },
      ]),
      activeWorkContexts: computed(() => [
        {
          id: 2001,
          roleId: 101,
          roleCanonicalName: 'Software Engineer',
          roleSlug: 'se',
          code: 'REMOTE',
          name: 'Remote',
          isActive: true,
          createdAt: '',
        },
      ]),
      rolesByJobFamily: computed(() => (familyId: number) => [
        {
          id: 101,
          canonicalName: 'Software Engineer',
          slug: 'software-engineer',
          jobFamilyId: 1,
          jobFamilyCode: 'ENG',
          jobFamilyName: 'Engineering',
          taxonomyVersionId: 1,
          taxonomyVersion: '1.0',
          isActive: true,
          validFrom: '',
          validTo: '',
          createdAt: '',
        },
      ]),
    };

    const storeStateSignal = signal({
      query: {},
      facets: {
        roleIds: { '101': 10 },
        specialisationIds: { '1001': 5 },
        workModes: { '2001': 3 },
      } as any,
      feed: null,
      loading: false,
      error: null,
      lastSearchState: null,
    });

    candidateJobsStoreMock = {
      getState: () => storeStateSignal,
    };

    await TestBed.configureTestingModule({
      imports: [BuildJobSearchTextAndTaxonomyFilterSheetComponent],
      providers: [
        { provide: TaxonomyLookupService, useValue: taxonomyServiceMock },
        { provide: CandidateJobsFeatureStoreService, useValue: candidateJobsStoreMock },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildJobSearchTextAndTaxonomyFilterSheetComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should emit keyword changes', () => {
    const spy = vi.spyOn(component.filterChange, 'emit');
    component.setKeyword('developer');
    expect(spy).toHaveBeenCalledWith({
      text: 'developer',
    });
  });

  it('should toggle role selection', () => {
    const spy = vi.spyOn(component.filterChange, 'emit');
    component.toggleRole('101');
    expect(spy).toHaveBeenCalledWith({
      roleIds: ['101'],
    });

    // Toggle again to remove
    component.toggleRole('101');
    expect(spy).toHaveBeenCalledWith({});
  });

  it('should toggle specialisation selection', () => {
    const spy = vi.spyOn(component.filterChange, 'emit');
    component.toggleSpecialisation('1001');
    expect(spy).toHaveBeenCalledWith({
      specialisationIds: ['1001'],
    });
  });

  it('should toggle work context selection', () => {
    const spy = vi.spyOn(component.filterChange, 'emit');
    component.toggleWorkContext('2001');
    expect(spy).toHaveBeenCalledWith({
      workModes: ['2001'],
    });
  });

  it('should reset filters to initial state', () => {
    component.setKeyword('test');
    component.toggleRole('101');
    component.toggleSpecialisation('1001');
    component.toggleWorkContext('2001');

    const spy = vi.spyOn(component.filterChange, 'emit');
    component.resetFilters();

    expect(spy).toHaveBeenCalledWith({});
  });
});
