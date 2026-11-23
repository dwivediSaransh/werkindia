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

export interface FilterOptionWithCount {
  id: string;
  label: string;
  count: number;
}

@Component({
  selector: 'iw-build-experience-education-course-filter-controls',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CommonModule, FormsModule],
  templateUrl: './build-experience-education-course-filter-controls.component.html',
  styleUrl: './build-experience-education-course-filter-controls.component.scss',
})
export class BuildExperienceEducationCourseFilterControlsComponent implements OnInit {
  @Input() initialState: JobSearchInput = {};
  @Output() filterChange = new EventEmitter<JobSearchInput>();

  private readonly candidateJobsStore = inject(CandidateJobsFeatureStoreService);

  readonly selectedExperienceBuckets = signal<string[]>([]);
  readonly selectedEducationLevels = signal<string[]>([]);
  readonly selectedCourseCodes = signal<string[]>([]);

  readonly facets = computed(() => this.candidateJobsStore.getState()().facets);
  readonly loading = computed(() => this.candidateJobsStore.getState()().loading);

  readonly experienceOptions = computed<FilterOptionWithCount[]>(() => {
    const buckets = [
      { id: 'FRESHER', label: 'Fresher / Entry Level' },
      { id: '1_3_YEARS', label: '1 - 3 Years' },
      { id: '3_5_YEARS', label: '3 - 5 Years' },
      { id: '5_PLUS_YEARS', label: '5+ Years' },
    ];
    const counts = this.facets()?.experienceBucketCounts ?? {};
    return buckets.map((b) => ({
      id: b.id,
      label: b.label,
      count: counts[b.id] ?? 0,
    }));
  });

  readonly educationOptions = computed<FilterOptionWithCount[]>(() => {
    const levels = [
      { id: '10TH_PASS', label: '10th Pass' },
      { id: '12TH_PASS', label: '12th Pass' },
      { id: 'DIPLOMA', label: 'Diploma / ITI' },
      { id: 'GRADUATE', label: 'Graduate' },
      { id: 'POST_GRADUATE', label: 'Post Graduate' },
    ];
    const counts = this.facets()?.educationLevelCounts ?? {};
    return levels.map((l) => ({
      id: l.id,
      label: l.label,
      count: counts[l.id] ?? 0,
    }));
  });

  readonly courseOptions = computed<FilterOptionWithCount[]>(() => {
    const courses = [
      { id: 'BTECH', label: 'B.Tech / B.E.' },
      { id: 'BCOM', label: 'B.Com' },
      { id: 'BA', label: 'B.A.' },
      { id: 'BSC', label: 'B.Sc.' },
      { id: 'ITI', label: 'ITI Trade' },
    ];
    const counts = this.facets()?.courseCodeCounts ?? {};
    return courses.map((c) => ({
      id: c.id,
      label: c.label,
      count: counts[c.id] ?? 0,
    }));
  });

  ngOnInit(): void {
    if (this.initialState) {
      if (this.initialState.experienceBucketIds) {
        this.selectedExperienceBuckets.set([...this.initialState.experienceBucketIds]);
      }
      if (this.initialState.educationLevelIds) {
        this.selectedEducationLevels.set([...this.initialState.educationLevelIds]);
      }
      if (this.initialState.courseCodeIds) {
        this.selectedCourseCodes.set([...this.initialState.courseCodeIds]);
      }
    }
  }

  toggleExperienceBucket(id: string): void {
    const current = this.selectedExperienceBuckets();
    if (current.includes(id)) {
      this.selectedExperienceBuckets.set(current.filter((item) => item !== id));
    } else {
      this.selectedExperienceBuckets.set([...current, id]);
    }
    this.emitFilters();
  }

  toggleEducationLevel(id: string): void {
    const current = this.selectedEducationLevels();
    if (current.includes(id)) {
      this.selectedEducationLevels.set(current.filter((item) => item !== id));
    } else {
      this.selectedEducationLevels.set([...current, id]);
    }
    this.emitFilters();
  }

  toggleCourseCode(id: string): void {
    const current = this.selectedCourseCodes();
    if (current.includes(id)) {
      this.selectedCourseCodes.set(current.filter((item) => item !== id));
    } else {
      this.selectedCourseCodes.set([...current, id]);
    }
    this.emitFilters();
  }

  resetFilters(): void {
    this.selectedExperienceBuckets.set(
      this.initialState.experienceBucketIds ? [...this.initialState.experienceBucketIds] : [],
    );
    this.selectedEducationLevels.set(
      this.initialState.educationLevelIds ? [...this.initialState.educationLevelIds] : [],
    );
    this.selectedCourseCodes.set(
      this.initialState.courseCodeIds ? [...this.initialState.courseCodeIds] : [],
    );
    this.emitFilters();
  }

  emitFilters(): void {
    const filters: JobSearchInput = {};
    if (this.selectedExperienceBuckets().length > 0) {
      filters.experienceBucketIds = [...this.selectedExperienceBuckets()];
    }
    if (this.selectedEducationLevels().length > 0) {
      filters.educationLevelIds = [...this.selectedEducationLevels()];
    }
    if (this.selectedCourseCodes().length > 0) {
      filters.courseCodeIds = [...this.selectedCourseCodes()];
    }
    this.filterChange.emit(filters);
  }
}
