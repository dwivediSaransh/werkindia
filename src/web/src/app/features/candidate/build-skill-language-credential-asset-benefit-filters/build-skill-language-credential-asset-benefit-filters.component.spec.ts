import { ComponentFixture, TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import { BuildSkillLanguageCredentialAssetBenefitFiltersComponent } from './build-skill-language-credential-asset-benefit-filters.component';
import { TaxonomyLookupService } from '../create-angular-taxonomy-lookup-service-and-cached-selectors/taxonomy-lookup.service';
import { CandidateJobsFeatureStoreService } from '../create-angular-candidate-jobs-feature-store/candidate-jobs-feature-store.service';

describe('BuildSkillLanguageCredentialAssetBenefitFiltersComponent', () => {
  let component: BuildSkillLanguageCredentialAssetBenefitFiltersComponent;
  let fixture: ComponentFixture<BuildSkillLanguageCredentialAssetBenefitFiltersComponent>;
  let taxonomyServiceMock: Partial<TaxonomyLookupService>;
  let storeMock: Partial<CandidateJobsFeatureStoreService>;

  beforeEach(async () => {
    taxonomyServiceMock = {
      activeSkills: signal([
        { id: '1', name: 'Communication', code: 'COMM', isActive: true } as any,
        { id: '2', name: 'Sales', code: 'SALES', isActive: true } as any,
      ]),
    };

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
      imports: [BuildSkillLanguageCredentialAssetBenefitFiltersComponent],
      providers: [
        { provide: TaxonomyLookupService, useValue: taxonomyServiceMock },
        { provide: CandidateJobsFeatureStoreService, useValue: storeMock },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildSkillLanguageCredentialAssetBenefitFiltersComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should toggle skill selection and update selectedChips and emit', () => {
    const spy = vi.spyOn(component.filterChange, 'emit');
    const skillItem = component.allAvailableItems().find((i) => i.id === '1');
    expect(skillItem).toBeDefined();

    component.toggleItem(skillItem!);
    expect(component.selectedSkillIds()).toContain('1');
    expect(component.selectedChips().some((c) => c.id === '1')).toBe(true);
    expect(spy).toHaveBeenCalledWith({
      skillIds: ['1'],
    });

    // Remove via chip
    component.removeChip(skillItem!);
    expect(component.selectedSkillIds()).not.toContain('1');
    expect(spy).toHaveBeenCalledWith({});
  });

  it('should toggle language selection and emit', () => {
    const spy = vi.spyOn(component.filterChange, 'emit');
    const lang = component.languageOptions[0]; // Hindi
    component.toggleItem(lang);
    expect(component.selectedLanguageIds()).toContain(lang.id);
    expect(spy).toHaveBeenCalledWith({
      languageIds: [lang.id],
    });
  });

  it('should toggle credential, asset, and benefit selection and emit', () => {
    const spy = vi.spyOn(component.filterChange, 'emit');
    const cred = component.credentialOptions[0];
    const asset = component.assetOptions[0];
    const ben = component.benefitOptions[0];

    component.toggleItem(cred);
    component.toggleItem(asset);
    component.toggleItem(ben);

    expect(spy).toHaveBeenCalledWith({
      credentialIds: [cred.id],
      assetIds: [asset.id],
      benefitIds: [ben.id],
    });
  });

  it('should reset filters to initial state and emit', () => {
    component.toggleItem(component.languageOptions[0]);
    component.toggleItem(component.assetOptions[0]);

    const spy = vi.spyOn(component.filterChange, 'emit');
    component.resetFilters();

    expect(spy).toHaveBeenCalledWith({});
  });
});
