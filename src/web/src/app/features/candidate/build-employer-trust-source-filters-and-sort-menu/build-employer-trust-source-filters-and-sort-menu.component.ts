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
import { CandidateJobsFeatureStoreService } from '../create-angular-candidate-jobs-feature-store/candidate-jobs-feature-store.service';
import { JobSearchInput } from '../models/job-search-input.model';

export interface SortOption {
  id: string;
  label: string;
  description: string;
}

@Component({
  selector: 'iw-build-employer-trust-source-filters-and-sort-menu',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, FormsModule],
  templateUrl: './build-employer-trust-source-filters-and-sort-menu.component.html',
  styleUrl: './build-employer-trust-source-filters-and-sort-menu.component.scss',
})
export class BuildEmployerTrustSourceFiltersAndSortMenuComponent implements OnInit {
  @Input() initialState: JobSearchInput = {};
  @Output() filterChange = new EventEmitter<JobSearchInput>();

  private readonly candidateJobsStore = inject(CandidateJobsFeatureStoreService);

  readonly verifiedEmployerOnly = signal<boolean>(false);
  readonly directEmployerOnly = signal<boolean>(false);
  readonly selectedSort = signal<string>('RELEVANCE');

  readonly loading = computed(() => this.candidateJobsStore.getState()().loading);

  readonly sortOptions: SortOption[] = [
    {
      id: 'RELEVANCE',
      label: 'Relevance',
      description: 'Best matching your profile & search query',
    },
    { id: 'NEWEST', label: 'Date Posted', description: 'Most recently published jobs first' },
    { id: 'NEAREST', label: 'Distance', description: 'Closest jobs to your preferred location' },
    {
      id: 'SALARY_HIGH_TO_LOW',
      label: 'Salary',
      description: 'Highest paying opportunities first',
    },
  ];

  ngOnInit(): void {
    if (this.initialState) {
      if (this.initialState.verifiedEmployer !== undefined) {
        this.verifiedEmployerOnly.set(this.initialState.verifiedEmployer);
      }
      if (this.initialState.directEmployer !== undefined) {
        this.directEmployerOnly.set(this.initialState.directEmployer);
      }
      if (this.initialState.sortBy) {
        this.selectedSort.set(this.initialState.sortBy);
      }
    }
  }

  toggleVerifiedEmployer(): void {
    this.verifiedEmployerOnly.set(!this.verifiedEmployerOnly());
    this.emitFilters();
  }

  toggleDirectEmployer(): void {
    this.directEmployerOnly.set(!this.directEmployerOnly());
    this.emitFilters();
  }

  setSort(sortId: string): void {
    this.selectedSort.set(sortId);
    this.emitFilters();
  }

  resetFilters(): void {
    this.verifiedEmployerOnly.set(this.initialState.verifiedEmployer ?? false);
    this.directEmployerOnly.set(this.initialState.directEmployer ?? false);
    this.selectedSort.set(this.initialState.sortBy ?? 'RELEVANCE');
    this.emitFilters();
  }

  emitFilters(): void {
    const filters: JobSearchInput = {};
    if (this.verifiedEmployerOnly()) {
      filters.verifiedEmployer = true;
    }
    if (this.directEmployerOnly()) {
      filters.directEmployer = true;
    }
    if (this.selectedSort()) {
      filters.sortBy = this.selectedSort();
    }
    this.filterChange.emit(filters);
  }
}
