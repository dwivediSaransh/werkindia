import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  linkedSignal,
  output,
  signal,
} from '@angular/core';
import { Apollo, gql } from 'apollo-angular';
import { TaxonomyLookupService } from '../create-angular-taxonomy-lookup-service-and-cached-selectors/taxonomy-lookup.service';

export interface JobTaxonomyFilters {
  roleIds: string[];
  specialisationIds: string[];
}

export interface JobTaxonomySearchInput extends JobTaxonomyFilters {
  query: string | null;
}

interface FacetBucket {
  key: string;
  count: number;
}

interface TaxonomyFacets {
  roles: readonly FacetBucket[];
  specialisations: readonly FacetBucket[];
}

interface FilterOption {
  id: string;
  name: string;
  count: number | undefined;
}

const TAXONOMY_FACETS = gql`
  query CandidateJobTaxonomyFacets($input: JobSearchInput!) {
    jobSearchFacets(input: $input) {
      roles {
        key
        count
      }
      specialisations {
        key
        count
      }
    }
  }
`;

function filterOptions(
  taxonomy: readonly { id: number; name: string }[],
  buckets: readonly FacetBucket[] | undefined,
): FilterOption[] {
  const counts = new Map(buckets?.map(({ key, count }) => [key.toLowerCase(), count]));
  return taxonomy
    .filter(({ id }) => Number.isSafeInteger(id) && id > 0)
    .map(({ id, name }) => {
      // JobSearchProjection stores a numeric taxonomy ID in the first eight UUID bytes.
      const hex = id.toString(16).padStart(16, '0');
      const key = [hex.slice(8), hex.slice(4, 8), hex.slice(0, 4), '0000', '000000000000'].join(
        '-',
      );
      return { id: key, name, count: buckets ? (counts.get(key) ?? 0) : undefined };
    });
}

@Component({
  selector: 'iw-build-job-search-text-and-taxonomy-filter-sheet',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-job-search-text-and-taxonomy-filter-sheet.component.html',
  styleUrl: './build-job-search-text-and-taxonomy-filter-sheet.component.scss',
})
export class BuildJobSearchTextAndTaxonomyFilterSheetComponent {
  private readonly taxonomy = inject(TaxonomyLookupService);
  private readonly apollo = inject(Apollo);
  private readonly facets = signal<TaxonomyFacets | null>(null);
  private readonly refresh = signal(0);

  readonly context = input.required<JobTaxonomySearchInput>();
  readonly searching = input(false);
  readonly filterChange = output<JobTaxonomyFilters>();
  readonly roleIds = linkedSignal(() => this.context().roleIds);
  readonly specialisationIds = linkedSignal(() => this.context().specialisationIds);
  readonly facetsError = signal(false);
  readonly facetsLoading = computed(() => !this.facets() && !this.facetsError());
  readonly optionsLoading = computed(
    () => this.taxonomy.roles().loading || this.taxonomy.specialisations().loading,
  );
  readonly optionsError = computed(() =>
    Boolean(this.taxonomy.roles().error || this.taxonomy.specialisations().error),
  );
  readonly roles = computed(() =>
    filterOptions(
      this.taxonomy.activeRoles().map(({ id, canonicalName }) => ({ id, name: canonicalName })),
      this.facets()?.roles,
    ),
  );
  readonly specialisations = computed(() =>
    filterOptions(this.taxonomy.activeSpecialisations(), this.facets()?.specialisations),
  );

  constructor() {
    const roles = this.taxonomy.roles();
    const specialisations = this.taxonomy.specialisations();
    if ((!roles.data || roles.stale) && !roles.loading) void this.taxonomy.refreshRoles();
    if ((!specialisations.data || specialisations.stale) && !specialisations.loading)
      void this.taxonomy.refreshSpecialisations();

    effect((onCleanup) => {
      const input = this.context();
      this.refresh();
      this.facets.set(null);
      this.facetsError.set(false);

      const request = this.apollo
        .query<{ jobSearchFacets: TaxonomyFacets }>({
          query: TAXONOMY_FACETS,
          variables: { input },
          fetchPolicy: 'network-only',
        })
        .subscribe({
          next: ({ data, error }) => {
            if (!data || error) {
              this.facetsError.set(true);
              return;
            }
            this.facets.set(data.jobSearchFacets);
          },
          error: () => this.facetsError.set(true),
        });
      onCleanup(() => request.unsubscribe());
    });
  }

  toggle(kind: keyof JobTaxonomyFilters, id: string): void {
    const selection = kind === 'roleIds' ? this.roleIds : this.specialisationIds;
    selection.update((current) =>
      current.includes(id) ? current.filter((selected) => selected !== id) : [...current, id],
    );
  }

  apply(): void {
    this.filterChange.emit({
      roleIds: this.roleIds(),
      specialisationIds: this.specialisationIds(),
    });
  }

  clear(): void {
    this.roleIds.set([]);
    this.specialisationIds.set([]);
    this.apply();
  }

  retry(): void {
    if (this.taxonomy.roles().error) void this.taxonomy.refreshRoles();
    if (this.taxonomy.specialisations().error) void this.taxonomy.refreshSpecialisations();
    this.refresh.update((value) => value + 1);
  }
}
