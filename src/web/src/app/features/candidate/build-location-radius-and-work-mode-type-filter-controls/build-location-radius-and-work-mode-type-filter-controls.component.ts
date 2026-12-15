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
import { CandidateJobsFeatureStoreService } from '../create-angular-candidate-jobs-feature-store/candidate-jobs-feature-store.service';
import { JobSearchInput } from '../models/job-search-input.model';

export interface OptionWithCount {
  id: string;
  label: string;
  count: number;
}

@Component({
  selector: 'iw-build-location-radius-and-work-mode-type-filter-controls',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, FormsModule],
  templateUrl: './build-location-radius-and-work-mode-type-filter-controls.component.html',
  styleUrl: './build-location-radius-and-work-mode-type-filter-controls.component.scss',
})
export class BuildLocationRadiusAndWorkModeTypeFilterControlsComponent {
  @Input() initialState: JobSearchInput = {};
  @Output() filterChange = new EventEmitter<JobSearchInput>();

  private readonly candidateJobsStore = inject(CandidateJobsFeatureStoreService);

  readonly location = signal<string>('');
  readonly radius = signal<number | undefined>(undefined);
  readonly selectedWorkModes = signal<string[]>([]);
  readonly selectedEngagementModes = signal<string[]>([]);

  readonly facets = computed(() => this.candidateJobsStore.getState()().facets);
  readonly loading = computed(() => this.candidateJobsStore.getState()().loading);

  readonly availableRadii: number[] = [5, 10, 25, 50, 100];

  readonly workModeOptions = computed<OptionWithCount[]>(() => {
    const modes = [
      { id: 'ONSITE', label: 'Onsite' },
      { id: 'FIELD', label: 'Field' },
      { id: 'REMOTE', label: 'Remote' },
      { id: 'HYBRID', label: 'Hybrid' },
    ];
    const facets = this.facets()?.workModes ?? {};
    return modes.map((m) => ({
      id: m.id,
      label: m.label,
      count: facets[m.id] ?? 0,
    }));
  });

  readonly engagementModeOptions = computed<OptionWithCount[]>(() => {
    const modes = [
      { id: 'FULL_TIME', label: 'Full Time' },
      { id: 'PART_TIME', label: 'Part Time' },
      { id: 'CONTRACT', label: 'Contract' },
      { id: 'GIG', label: 'Gig' },
    ];
    const facets = this.facets()?.engagementModes ?? {};
    return modes.map((m) => ({
      id: m.id,
      label: m.label,
      count: facets[m.id] ?? 0,
    }));
  });

  ngOnInit(): void {
    if (this.initialState) {
      if (this.initialState.location) {
        this.location.set(this.initialState.location);
      }
      if (this.initialState.radius) {
        this.radius.set(this.initialState.radius);
      }
      if (this.initialState.workModes) {
        this.selectedWorkModes.set([...this.initialState.workModes]);
      }
      if (this.initialState.engagementModes) {
        this.selectedEngagementModes.set([...this.initialState.engagementModes]);
      }
    }
  }

  get locationValue(): string {
    return this.location();
  }

  set locationValue(val: string) {
    this.setLocation(val);
  }

  get radiusValue(): number | undefined {
    return this.radius();
  }

  set radiusValue(val: number | undefined) {
    this.setRadius(val ? Number(val) : undefined);
  }

  setLocation(value: string): void {
    this.location.set(value);
    this.emitFilters();
  }

  setRadius(value: number | undefined): void {
    this.radius.set(value);
    this.emitFilters();
  }

  toggleWorkMode(id: string): void {
    const current = this.selectedWorkModes();
    if (current.includes(id)) {
      this.selectedWorkModes.set(current.filter((m) => m !== id));
    } else {
      this.selectedWorkModes.set([...current, id]);
    }
    this.emitFilters();
  }

  toggleEngagementMode(id: string): void {
    const current = this.selectedEngagementModes();
    if (current.includes(id)) {
      this.selectedEngagementModes.set(current.filter((m) => m !== id));
    } else {
      this.selectedEngagementModes.set([...current, id]);
    }
    this.emitFilters();
  }

  resetFilters(): void {
    this.location.set(this.initialState.location ?? '');
    this.radius.set(this.initialState.radius);
    this.selectedWorkModes.set(this.initialState.workModes ? [...this.initialState.workModes] : []);
    this.selectedEngagementModes.set(
      this.initialState.engagementModes ? [...this.initialState.engagementModes] : [],
    );
    this.emitFilters();
  }

  emitFilters(): void {
    const filters: JobSearchInput = {};
    const loc = this.location().trim();
    if (loc) {
      filters.location = loc;
    }
    if (this.radius() !== undefined && this.radius() !== null && !isNaN(this.radius()!)) {
      filters.radius = this.radius();
    }
    if (this.selectedWorkModes().length > 0) {
      filters.workModes = [...this.selectedWorkModes()];
    }
    if (this.selectedEngagementModes().length > 0) {
      filters.engagementModes = [...this.selectedEngagementModes()];
    }
    this.filterChange.emit(filters);
  }
}
