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

export interface ShiftOption {
  id: string;
  label: string;
}

export interface FreshnessOption {
  id: string;
  label: string;
}

export interface UrgencyOption {
  id: string;
  label: string;
}

@Component({
  selector: 'iw-build-salary-shift-freshness-urgency-filter-controls',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, FormsModule],
  templateUrl: './build-salary-shift-freshness-urgency-filter-controls.component.html',
  styleUrl: './build-salary-shift-freshness-urgency-filter-controls.component.scss',
})
export class BuildSalaryShiftFreshnessUrgencyFilterControlsComponent implements OnInit {
  @Input() initialState: JobSearchInput = {};
  @Output() filterChange = new EventEmitter<JobSearchInput>();

  private readonly candidateJobsStore = inject(CandidateJobsFeatureStoreService);

  readonly salaryMin = signal<number | undefined>(undefined);
  readonly salaryMax = signal<number | undefined>(undefined);
  readonly selectedShifts = signal<string[]>([]);
  readonly postedWithin = signal<string | undefined>(undefined);
  readonly urgency = signal<string | undefined>(undefined);

  readonly loading = computed(() => this.candidateJobsStore.getState()().loading);

  readonly presetSalaries: number[] = [10000, 15000, 20000, 30000, 50000];

  readonly shiftOptions: ShiftOption[] = [
    { id: 'DAY', label: 'Day Shift' },
    { id: 'NIGHT', label: 'Night Shift' },
    { id: 'ROTATIONAL', label: 'Rotational' },
    { id: 'FLEXIBLE', label: 'Flexible' },
  ];

  readonly freshnessOptions: FreshnessOption[] = [
    { id: '24_HOURS', label: 'Last 24 Hours' },
    { id: '3_DAYS', label: 'Last 3 Days' },
    { id: '7_DAYS', label: 'Last 7 Days' },
    { id: '14_DAYS', label: 'Last 14 Days' },
    { id: '30_DAYS', label: 'Last 30 Days' },
  ];

  readonly urgencyOptions: UrgencyOption[] = [
    { id: 'URGENT', label: 'Immediate / Urgent' },
    { id: 'HIGH', label: 'High Priority' },
    { id: 'STANDARD', label: 'Standard' },
  ];

  ngOnInit(): void {
    if (this.initialState) {
      if (this.initialState.salaryMin !== undefined) {
        this.salaryMin.set(this.initialState.salaryMin);
      }
      if (this.initialState.salaryMax !== undefined) {
        this.salaryMax.set(this.initialState.salaryMax);
      }
      if (this.initialState.shift) {
        this.selectedShifts.set([...this.initialState.shift]);
      }
      if (this.initialState.postedWithin) {
        this.postedWithin.set(this.initialState.postedWithin);
      }
      if (this.initialState.urgency) {
        this.urgency.set(this.initialState.urgency);
      }
    }
  }

  get salaryMinValue(): number | undefined {
    return this.salaryMin();
  }

  set salaryMinValue(val: number | undefined) {
    this.setSalaryMin(val ? Number(val) : undefined);
  }

  get salaryMaxValue(): number | undefined {
    return this.salaryMax();
  }

  set salaryMaxValue(val: number | undefined) {
    this.setSalaryMax(val ? Number(val) : undefined);
  }

  setSalaryMin(val: number | undefined): void {
    this.salaryMin.set(val);
    this.emitFilters();
  }

  setSalaryMax(val: number | undefined): void {
    this.salaryMax.set(val);
    this.emitFilters();
  }

  toggleShift(id: string): void {
    const current = this.selectedShifts();
    if (current.includes(id)) {
      this.selectedShifts.set(current.filter((s) => s !== id));
    } else {
      this.selectedShifts.set([...current, id]);
    }
    this.emitFilters();
  }

  setPostedWithin(val: string | undefined): void {
    this.postedWithin.set(this.postedWithin() === val ? undefined : val);
    this.emitFilters();
  }

  setUrgency(val: string | undefined): void {
    this.urgency.set(this.urgency() === val ? undefined : val);
    this.emitFilters();
  }

  resetFilters(): void {
    this.salaryMin.set(this.initialState.salaryMin);
    this.salaryMax.set(this.initialState.salaryMax);
    this.selectedShifts.set(this.initialState.shift ? [...this.initialState.shift] : []);
    this.postedWithin.set(this.initialState.postedWithin);
    this.urgency.set(this.initialState.urgency);
    this.emitFilters();
  }

  emitFilters(): void {
    const filters: JobSearchInput = {};
    if (this.salaryMin() !== undefined && this.salaryMin() !== null && !isNaN(this.salaryMin()!)) {
      filters.salaryMin = this.salaryMin();
    }
    if (this.salaryMax() !== undefined && this.salaryMax() !== null && !isNaN(this.salaryMax()!)) {
      filters.salaryMax = this.salaryMax();
    }
    if (this.selectedShifts().length > 0) {
      filters.shift = [...this.selectedShifts()];
    }
    if (this.postedWithin()) {
      filters.postedWithin = this.postedWithin();
    }
    if (this.urgency()) {
      filters.urgency = this.urgency();
    }
    this.filterChange.emit(filters);
  }
}
