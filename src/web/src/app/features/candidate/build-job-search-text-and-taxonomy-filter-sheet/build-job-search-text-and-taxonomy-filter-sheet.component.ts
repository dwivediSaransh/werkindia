import {
  Component,
  Input,
  Output,
  EventEmitter,
  signal,
  computed,
  inject,
  ChangeDetectionStrategy,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import {
  TaxonomyLookupService,
  Role,
} from '../create-angular-taxonomy-lookup-service-and-cached-selectors/taxonomy-lookup.service';
import { CandidateJobsFeatureStoreService } from '../create-angular-candidate-jobs-feature-store/candidate-jobs-feature-store.service';
import { JobSearchInput } from '../models/job-search-input.model';

export interface TaxonomyItemView {
  idStr: string;
  name: string;
  jobCount: number;
}

@Component({
  selector: 'iw-build-job-search-text-and-taxonomy-filter-sheet',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, FormsModule],
  templateUrl: './build-job-search-text-and-taxonomy-filter-sheet.component.html',
  styleUrl: './build-job-search-text-and-taxonomy-filter-sheet.component.scss',
})
export class BuildJobSearchTextAndTaxonomyFilterSheetComponent {
  @Input() initialState: JobSearchInput = {};
  @Output() filterChange = new EventEmitter<JobSearchInput>();

  private readonly taxonomyService = inject(TaxonomyLookupService);
  private readonly candidateJobsStore = inject(CandidateJobsFeatureStoreService);

  // State signals for selected IDs
  readonly familyIds = signal<string[]>([]);
  readonly roleIds = signal<string[]>([]);
  readonly specialisationIds = signal<string[]>([]);
  readonly workContextIds = signal<string[]>([]);
  readonly keyword = signal<string>('');

  // Computed signals for taxonomy data (active items)
  readonly families = this.taxonomyService.activeJobFamilies;
  readonly roles = this.taxonomyService.activeRoles;
  readonly specialisations = this.taxonomyService.activeSpecialisations;
  readonly workContexts = this.taxonomyService.activeWorkContexts;

  // Loading signals (raw cache slots)
  readonly familiesLoading = this.taxonomyService.jobFamilies;
  readonly rolesLoading = this.taxonomyService.roles;
  readonly specialisationsLoading = this.taxonomyService.specialisations;
  readonly workContextsLoading = this.taxonomyService.workContexts;

  // Facets from the candidate jobs store
  readonly facets = computed(() => this.candidateJobsStore.getState()().facets);

  // Loading state for facets
  readonly facetsLoading = computed(() => {
    const state = this.candidateJobsStore.getState()();
    return state.loading && !(state.facets ?? null);
  });

  // Computed signals for section visibility
  readonly showFamiliesSection = computed(() => {
    return this.familiesLoading().data !== null && this.facets() !== null;
  });
  readonly showRolesSection = computed(() => {
    return this.rolesLoading().data !== null && this.facets() !== null;
  });
  readonly showSpecialisationsSection = computed(() => {
    return this.specialisationsLoading().data !== null && this.facets() !== null;
  });
  readonly showWorkContextsSection = computed(() => {
    return this.workContextsLoading().data !== null && this.facets() !== null;
  });

  // Computed signals for taxonomy data with counts
  readonly familiesWithCount = computed<TaxonomyItemView[]>(() => {
    const families = this.families();
    const facets = this.facets();
    const selector = this.taxonomyService.rolesByJobFamily();
    return families.map((family) => {
      const familyIdStr = String(family.id);
      let total = 0;
      if (facets?.roleIds && selector) {
        const rolesForFamily = selector(Number(family.id));
        total = rolesForFamily.reduce((sum: number, role) => {
          return sum + (facets.roleIds?.[String(role.id)] ?? 0);
        }, 0);
      }
      return {
        idStr: familyIdStr,
        name: family.name,
        jobCount: total,
      };
    });
  });

  readonly rolesWithCount = computed<TaxonomyItemView[]>(() => {
    const roles = this.roles();
    const facets = this.facets();
    return roles.map((role) => ({
      idStr: String(role.id),
      name: role.canonicalName,
      jobCount: facets?.roleIds?.[String(role.id)] ?? 0,
    }));
  });

  readonly specialisationsWithCount = computed<TaxonomyItemView[]>(() => {
    const specialisations = this.specialisations();
    const facets = this.facets();
    return specialisations.map((spec) => ({
      idStr: String(spec.id),
      name: spec.name,
      jobCount: facets?.specialisationIds?.[String(spec.id)] ?? 0,
    }));
  });

  readonly workContextsWithCount = computed<TaxonomyItemView[]>(() => {
    const workContexts = this.workContexts();
    const facets = this.facets();
    return workContexts.map((context) => ({
      idStr: String(context.id),
      name: context.name,
      jobCount: facets?.workModes?.[String(context.id)] ?? 0,
    }));
  });

  constructor() {
    this.loadTaxonomies();
  }

  private loadTaxonomies(): void {
    this.taxonomyService.refreshJobFamilies();
    this.taxonomyService.refreshRoles();
    this.taxonomyService.refreshSpecialisations();
    this.taxonomyService.refreshWorkContexts();
  }

  private addRolesOfFamily(familyId: string): void {
    const rolesForFamily = this.getRolesForFamily(familyId);
    const roleIdsToAdd = rolesForFamily.map((r) => String(r.id));
    const current = this.roleIds();
    const newRoleIds = [...current, ...roleIdsToAdd.filter((id) => !current.includes(id))];
    this.roleIds.set(newRoleIds);
  }

  private removeRolesOfFamily(familyId: string): void {
    const rolesForFamily = this.getRolesForFamily(familyId);
    const roleIdsToRemove = rolesForFamily.map((r) => String(r.id));
    const current = this.roleIds();
    const newRoleIds = current.filter((id) => !roleIdsToRemove.includes(id));
    this.roleIds.set(newRoleIds);
  }

  private getRolesForFamily(familyId: string): Role[] {
    const selector = this.taxonomyService.rolesByJobFamily();
    if (selector) {
      return selector(Number(familyId));
    }
    return [];
  }

  get keywordValue(): string {
    return this.keyword();
  }

  set keywordValue(val: string) {
    this.setKeyword(val);
  }

  setKeyword(value: string): void {
    this.keyword.set(value);
    this.emitFilters();
  }

  toggleRole(id: string): void {
    const current = this.roleIds();
    if (current.includes(id)) {
      this.roleIds.set(current.filter((rid) => rid !== id));
    } else {
      this.roleIds.set([...current, id]);
    }
    this.emitFilters();
  }

  toggleSpecialisation(id: string): void {
    const current = this.specialisationIds();
    if (current.includes(id)) {
      this.specialisationIds.set(current.filter((sid) => sid !== id));
    } else {
      this.specialisationIds.set([...current, id]);
    }
    this.emitFilters();
  }

  toggleWorkContext(id: string): void {
    const current = this.workContextIds();
    if (current.includes(id)) {
      this.workContextIds.set(current.filter((wid) => wid !== id));
    } else {
      this.workContextIds.set([...current, id]);
    }
    this.emitFilters();
  }

  toggleFamily(id: string): void {
    const current = this.familyIds();
    if (current.includes(id)) {
      this.familyIds.set(current.filter((fid) => fid !== id));
      this.removeRolesOfFamily(id);
    } else {
      this.familyIds.set([...current, id]);
      this.addRolesOfFamily(id);
    }
    this.emitFilters();
  }

  resetFilters(): void {
    this.keyword.set(this.initialState.text ?? '');
    this.roleIds.set(this.initialState.roleIds ? [...this.initialState.roleIds] : []);
    this.specialisationIds.set(
      this.initialState.specialisationIds ? [...this.initialState.specialisationIds] : [],
    );
    this.workContextIds.set(this.initialState.workModes ? [...this.initialState.workModes] : []);
    this.familyIds.set([]);
    this.emitFilters();
  }

  emitFilters(): void {
    const filters: JobSearchInput = {};
    const textVal = this.keyword().trim();
    if (textVal) {
      filters.text = textVal;
    }
    if (this.roleIds().length > 0) {
      filters.roleIds = [...this.roleIds()];
    }
    if (this.specialisationIds().length > 0) {
      filters.specialisationIds = [...this.specialisationIds()];
    }
    if (this.workContextIds().length > 0) {
      filters.workModes = [...this.workContextIds()];
    }
    this.filterChange.emit(filters);
  }
}
