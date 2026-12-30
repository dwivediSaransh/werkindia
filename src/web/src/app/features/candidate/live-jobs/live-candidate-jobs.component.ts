import {
  Component,
  ChangeDetectionStrategy,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { ApplyToJobComponent } from '../apply-to-job/apply-to-job.component';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { Apollo, gql } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';
import { AuthSessionStore } from '../../../core/auth/auth-session.store';
import { AuthService } from '../../../core/auth/auth.service';
import { JobleuBrandComponent } from '../../../shared/components/jobleu-brand/jobleu-brand.component';
import {
  BuildJobSearchTextAndTaxonomyFilterSheetComponent,
  JobTaxonomyFilters,
  JobTaxonomySearchInput,
} from '../build-job-search-text-and-taxonomy-filter-sheet/build-job-search-text-and-taxonomy-filter-sheet.component';

export interface LiveJob {
  jobPostingId: string;
  title: string;
  organisationName: string;
  descriptionSnippet: string | null;
  primaryCity: string | null;
  primaryState: string | null;
  minSalary: number | null;
  maxSalary: number | null;
  currency: string;
  engagementMode: string;
  roleName: string | null;
}
const SEARCH = gql`
  query LiveCandidateJobs($input: JobSearchInput!) {
    jobSearch(input: $input) {
      totalCount
      items {
        jobPostingId
        title
        organisationName
        descriptionSnippet
        primaryCity
        primaryState
        minSalary
        maxSalary
        currency
        engagementMode
        roleName
      }
      pageInfo {
        hasNextPage
        endCursor
      }
    }
  }
`;

@Component({
  selector: 'iw-live-candidate-jobs',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterLink,
    RouterLinkActive,
    ApplyToJobComponent,
    JobleuBrandComponent,
    BuildJobSearchTextAndTaxonomyFilterSheetComponent,
  ],
  templateUrl: './live-candidate-jobs.component.html',
  styleUrl: './live-candidate-jobs.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LiveCandidateJobsComponent {
  private readonly apollo = inject(Apollo);
  private readonly session = inject(AuthSessionStore);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  readonly jobs = signal<LiveJob[]>([]);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly total = signal(0);
  readonly hasNext = signal(false);
  readonly applying = signal<string | null>(null);
  readonly showFilters = signal(false);
  readonly activeSearch = signal<JobTaxonomySearchInput & { sort: string }>({
    query: null,
    sort: 'NEWEST',
    roleIds: [],
    specialisationIds: [],
  });
  readonly taxonomyContext = computed<JobTaxonomySearchInput>(() => {
    const { query, roleIds, specialisationIds } = this.activeSearch();
    return { query, roleIds, specialisationIds };
  });
  query = '';
  sort = 'NEWEST';
  private cursor: string | null = null;
  private generation = 0;
  constructor() {
    void this.search();
    inject(DestroyRef).onDestroy(() => this.generation++);
  }
  async search(more = false, filters: JobTaxonomyFilters = this.taxonomyContext()): Promise<void> {
    if (more && (this.loading() || !this.hasNext() || !this.cursor)) return;
    const generation = ++this.generation;
    this.loading.set(true);
    this.error.set(null);
    if (!more) {
      this.cursor = null;
      this.jobs.set([]);
      this.hasNext.set(false);
      this.activeSearch.set({
        query: this.query.trim() || null,
        sort: this.sort,
        roleIds: filters.roleIds,
        specialisationIds: filters.specialisationIds,
      });
    }
    try {
      const response = await firstValueFrom(
        this.apollo.query<{
          jobSearch: {
            items: LiveJob[];
            totalCount: number;
            pageInfo: { hasNextPage: boolean; endCursor: string | null };
          };
        }>({
          query: SEARCH,
          variables: {
            input: {
              ...this.activeSearch(),
              first: 20,
              after: more ? this.cursor : null,
            },
          },
          fetchPolicy: 'network-only',
        }),
      );
      if (generation !== this.generation) return;
      if (!response.data || response.error) throw new Error('SEARCH_FAILED');
      const page = response.data.jobSearch;
      this.jobs.set(more ? [...this.jobs(), ...page.items] : page.items);
      this.total.set(page.totalCount);
      this.hasNext.set(page.pageInfo.hasNextPage);
      this.cursor = page.pageInfo.endCursor;
    } catch {
      if (generation === this.generation)
        this.error.set('Unable to load current jobs. Please retry.');
    } finally {
      if (generation === this.generation) this.loading.set(false);
    }
  }
  reset(): void {
    this.query = '';
    this.sort = 'NEWEST';
    void this.search(false, { roleIds: [], specialisationIds: [] });
  }
  signOut(): void {
    const userId = this.session.userId(),
      deviceId = this.session.deviceId(),
      refreshTokenHash = this.session.refreshTokenHash();
    const finish = () => {
      this.session.clearSession();
      void this.router.navigate(['/candidate/otp-login']);
    };
    if (!userId || !deviceId || !refreshTokenHash) {
      finish();
      return;
    }
    this.auth
      .logout({ userId, deviceId, refreshTokenHash })
      .subscribe({ next: finish, error: finish });
  }
}
