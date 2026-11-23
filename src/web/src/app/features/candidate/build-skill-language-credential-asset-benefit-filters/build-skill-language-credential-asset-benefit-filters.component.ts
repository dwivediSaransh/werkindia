import {
  Component,
  Input,
  Output,
  EventEmitter,
  signal,
  computed,
  inject,
  ChangeDetectionStrategy,
  OnInit,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TaxonomyLookupService } from '../create-angular-taxonomy-lookup-service-and-cached-selectors/taxonomy-lookup.service';
import { CandidateJobsFeatureStoreService } from '../create-angular-candidate-jobs-feature-store/candidate-jobs-feature-store.service';
import { JobSearchInput } from '../models/job-search-input.model';

export interface FilterItem {
  id: string;
  name: string;
  category: 'skill' | 'language' | 'credential' | 'asset' | 'benefit';
}

@Component({
  selector: 'iw-build-skill-language-credential-asset-benefit-filters',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, FormsModule],
  templateUrl: './build-skill-language-credential-asset-benefit-filters.component.html',
  styleUrl: './build-skill-language-credential-asset-benefit-filters.component.scss',
})
export class BuildSkillLanguageCredentialAssetBenefitFiltersComponent implements OnInit {
  @Input() initialState: JobSearchInput = {};
  @Output() filterChange = new EventEmitter<JobSearchInput>();

  private readonly taxonomyService = inject(TaxonomyLookupService);
  private readonly candidateJobsStore = inject(CandidateJobsFeatureStoreService);

  readonly selectedSkillIds = signal<string[]>([]);
  readonly selectedLanguageIds = signal<string[]>([]);
  readonly selectedCredentialIds = signal<string[]>([]);
  readonly selectedAssetIds = signal<string[]>([]);
  readonly selectedBenefitIds = signal<string[]>([]);

  readonly loading = computed(() => this.candidateJobsStore.getState()().loading);

  readonly activeSkills = this.taxonomyService.activeSkills;

  readonly defaultSkills: FilterItem[] = [
    { id: 'SKILL_COMM', name: 'Communication', category: 'skill' },
    { id: 'SKILL_SALES', name: 'Field Sales', category: 'skill' },
    { id: 'SKILL_CS', name: 'Customer Support', category: 'skill' },
    { id: 'SKILL_PACKING', name: 'Warehouse Packing', category: 'skill' },
    { id: 'SKILL_DRIVING', name: 'Delivery / Driving', category: 'skill' },
  ];

  readonly skillOptions = computed<FilterItem[]>(() => {
    const dynamicSkills: FilterItem[] = (this.activeSkills() ?? []).map((s) => ({
      id: String(s.id),
      name: s.name,
      category: 'skill',
    }));
    return dynamicSkills.length > 0 ? dynamicSkills : this.defaultSkills;
  });

  readonly languageOptions: FilterItem[] = [
    { id: 'LANG_HI', name: 'Hindi', category: 'language' },
    { id: 'LANG_EN', name: 'English', category: 'language' },
    { id: 'LANG_KN', name: 'Kannada', category: 'language' },
    { id: 'LANG_TA', name: 'Tamil', category: 'language' },
    { id: 'LANG_TE', name: 'Telugu', category: 'language' },
    { id: 'LANG_MR', name: 'Marathi', category: 'language' },
  ];

  readonly credentialOptions: FilterItem[] = [
    { id: 'CRED_DL', name: 'Driving Licence (2/4 Wheeler)', category: 'credential' },
    { id: 'CRED_ELEC', name: 'Electrician Certificate', category: 'credential' },
    { id: 'CRED_SEC', name: 'Security Guard Badge', category: 'credential' },
    { id: 'CRED_FOOD', name: 'Food Safety / Hygiene Certificate', category: 'credential' },
  ];

  readonly assetOptions: FilterItem[] = [
    { id: 'ASSET_BIKE', name: 'Two Wheeler / Bike', category: 'asset' },
    { id: 'ASSET_PHONE', name: 'Android Smartphone', category: 'asset' },
    { id: 'ASSET_LAPTOP', name: 'Laptop', category: 'asset' },
    { id: 'ASSET_SHOES', name: 'Safety Shoes', category: 'asset' },
  ];

  readonly benefitOptions: FilterItem[] = [
    { id: 'BEN_INS', name: 'Health Insurance', category: 'benefit' },
    { id: 'BEN_PF', name: 'PF & ESI', category: 'benefit' },
    { id: 'BEN_FOOD', name: 'Free Meals / Food', category: 'benefit' },
    { id: 'BEN_ACC', name: 'Accommodation Provided', category: 'benefit' },
    { id: 'BEN_FUEL', name: 'Fuel / Travel Allowance', category: 'benefit' },
  ];

  readonly allAvailableItems = computed<FilterItem[]>(() => {
    return [
      ...this.skillOptions(),
      ...this.languageOptions,
      ...this.credentialOptions,
      ...this.assetOptions,
      ...this.benefitOptions,
    ];
  });

  readonly selectedChips = computed<FilterItem[]>(() => {
    const items = this.allAvailableItems();
    const skills = new Set(this.selectedSkillIds());
    const langs = new Set(this.selectedLanguageIds());
    const creds = new Set(this.selectedCredentialIds());
    const assets = new Set(this.selectedAssetIds());
    const benefits = new Set(this.selectedBenefitIds());

    return items.filter((item) => {
      switch (item.category) {
        case 'skill':
          return skills.has(item.id);
        case 'language':
          return langs.has(item.id);
        case 'credential':
          return creds.has(item.id);
        case 'asset':
          return assets.has(item.id);
        case 'benefit':
          return benefits.has(item.id);
        default:
          return false;
      }
    });
  });

  ngOnInit(): void {
    if (this.initialState) {
      if (this.initialState.skillIds) {
        this.selectedSkillIds.set([...this.initialState.skillIds]);
      }
      if (this.initialState.languageIds) {
        this.selectedLanguageIds.set([...this.initialState.languageIds]);
      }
      if (this.initialState.credentialIds) {
        this.selectedCredentialIds.set([...this.initialState.credentialIds]);
      }
      if (this.initialState.assetIds) {
        this.selectedAssetIds.set([...this.initialState.assetIds]);
      }
      if (this.initialState.benefitIds) {
        this.selectedBenefitIds.set([...this.initialState.benefitIds]);
      }
    }
  }

  toggleItem(item: FilterItem): void {
    switch (item.category) {
      case 'skill':
        this.toggleId(this.selectedSkillIds, item.id);
        break;
      case 'language':
        this.toggleId(this.selectedLanguageIds, item.id);
        break;
      case 'credential':
        this.toggleId(this.selectedCredentialIds, item.id);
        break;
      case 'asset':
        this.toggleId(this.selectedAssetIds, item.id);
        break;
      case 'benefit':
        this.toggleId(this.selectedBenefitIds, item.id);
        break;
    }
    this.emitFilters();
  }

  removeChip(item: FilterItem): void {
    this.toggleItem(item);
  }

  private toggleId(sig: ReturnType<typeof signal<string[]>>, id: string): void {
    const current = sig();
    if (current.includes(id)) {
      sig.set(current.filter((x) => x !== id));
    } else {
      sig.set([...current, id]);
    }
  }

  resetFilters(): void {
    this.selectedSkillIds.set(this.initialState.skillIds ? [...this.initialState.skillIds] : []);
    this.selectedLanguageIds.set(
      this.initialState.languageIds ? [...this.initialState.languageIds] : [],
    );
    this.selectedCredentialIds.set(
      this.initialState.credentialIds ? [...this.initialState.credentialIds] : [],
    );
    this.selectedAssetIds.set(this.initialState.assetIds ? [...this.initialState.assetIds] : []);
    this.selectedBenefitIds.set(
      this.initialState.benefitIds ? [...this.initialState.benefitIds] : [],
    );
    this.emitFilters();
  }

  emitFilters(): void {
    const filters: JobSearchInput = {};
    if (this.selectedSkillIds().length > 0) {
      filters.skillIds = [...this.selectedSkillIds()];
    }
    if (this.selectedLanguageIds().length > 0) {
      filters.languageIds = [...this.selectedLanguageIds()];
    }
    if (this.selectedCredentialIds().length > 0) {
      filters.credentialIds = [...this.selectedCredentialIds()];
    }
    if (this.selectedAssetIds().length > 0) {
      filters.assetIds = [...this.selectedAssetIds()];
    }
    if (this.selectedBenefitIds().length > 0) {
      filters.benefitIds = [...this.selectedBenefitIds()];
    }
    this.filterChange.emit(filters);
  }
}
