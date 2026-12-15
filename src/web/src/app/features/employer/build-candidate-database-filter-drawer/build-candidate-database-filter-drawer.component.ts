import {
  Component,
  ChangeDetectionStrategy,
  Input,
  Output,
  EventEmitter,
  signal,
  computed,
  OnInit,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { A11yModule } from '@angular/cdk/a11y';

export interface CandidateDatabaseFilterModel {
  roleId: number | null;
  roleName: string;
  city: string;
  state: string;
  skillIds: number[];
  credentialTypeIds: number[];
  languageCodes: string[];
  minExperienceMonths: number | null;
  maxExperienceMonths: number | null;
  maxNoticePeriodDays: number | null;
  workModes: string[];
  shifts: string[];
  verifiedOnly: boolean;
}

export const DEFAULT_CANDIDATE_FILTERS: CandidateDatabaseFilterModel = {
  roleId: null,
  roleName: '',
  city: '',
  state: '',
  skillIds: [],
  credentialTypeIds: [],
  languageCodes: [],
  minExperienceMonths: null,
  maxExperienceMonths: null,
  maxNoticePeriodDays: null,
  workModes: [],
  shifts: [],
  verifiedOnly: false,
};

export interface FilterOption<T> {
  label: string;
  value: T;
}

export const WORK_MODE_OPTIONS: FilterOption<string>[] = [
  { label: 'In Person', value: 'InPerson' },
  { label: 'Hybrid', value: 'Hybrid' },
  { label: 'Remote', value: 'Remote' },
];

export const NOTICE_PERIOD_OPTIONS: FilterOption<number>[] = [
  { label: 'Immediate (< 7 days)', value: 7 },
  { label: '15 Days', value: 15 },
  { label: '30 Days', value: 30 },
  { label: '60 Days', value: 60 },
];

export const CREDENTIAL_OPTIONS: FilterOption<number>[] = [
  { label: 'Aadhaar Verified', value: 1 },
  { label: 'Skill Certified (NSDC)', value: 2 },
  { label: 'Driving License', value: 3 },
  { label: 'Trade Certificate (ITI)', value: 4 },
];

export const LANGUAGE_OPTIONS: FilterOption<string>[] = [
  { label: 'Hindi', value: 'hi' },
  { label: 'English', value: 'en' },
  { label: 'Marathi', value: 'mr' },
  { label: 'Tamil', value: 'ta' },
  { label: 'Telugu', value: 'te' },
  { label: 'Bengali', value: 'bn' },
];

export const POPULAR_SKILLS: FilterOption<number>[] = [
  { label: 'Electrical Wiring', value: 101 },
  { label: 'Pipe Fitting', value: 102 },
  { label: 'MIG Welding', value: 103 },
  { label: 'CNC Operation', value: 104 },
  { label: 'Inventory Control', value: 105 },
  { label: 'Forklift Driving', value: 106 },
];

export const SHIFT_OPTIONS: FilterOption<string>[] = [
  { label: 'Day Shift', value: 'Day' },
  { label: 'Night Shift', value: 'Night' },
  { label: 'Rotational', value: 'Rotational' },
];

@Component({
  selector: 'iw-build-candidate-database-filter-drawer',
  standalone: true,
  imports: [CommonModule, FormsModule, A11yModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-candidate-database-filter-drawer.component.html',
  styleUrl: './build-candidate-database-filter-drawer.component.scss',
})
export class BuildCandidateDatabaseFilterDrawerComponent implements OnInit {
  @Input() isOpen = false;
  @Input() loading = false;
  @Input() errorMessage: string | null = null;
  @Input() set initialFilters(val: Partial<CandidateDatabaseFilterModel> | null) {
    if (val) {
      this.filters.set({ ...DEFAULT_CANDIDATE_FILTERS, ...val });
    }
  }

  @Output() filterChange = new EventEmitter<CandidateDatabaseFilterModel>();
  @Output() closeDrawer = new EventEmitter<void>();
  @Output() resetFilters = new EventEmitter<void>();

  readonly filters = signal<CandidateDatabaseFilterModel>({ ...DEFAULT_CANDIDATE_FILTERS });
  readonly actionPending = signal<boolean>(false);

  readonly workModeOptions = WORK_MODE_OPTIONS;
  readonly noticeOptions = NOTICE_PERIOD_OPTIONS;
  readonly credentialOptions = CREDENTIAL_OPTIONS;
  readonly languageOptions = LANGUAGE_OPTIONS;
  readonly skillOptions = POPULAR_SKILLS;
  readonly shiftOptions = SHIFT_OPTIONS;

  readonly activeFilterCount = computed(() => {
    const f = this.filters();
    let count = 0;
    if (f.roleName.trim()) count++;
    if (f.city.trim() || f.state.trim()) count++;
    if (f.skillIds.length > 0) count += f.skillIds.length;
    if (f.credentialTypeIds.length > 0) count += f.credentialTypeIds.length;
    if (f.languageCodes.length > 0) count += f.languageCodes.length;
    if (f.minExperienceMonths != null || f.maxExperienceMonths != null) count++;
    if (f.maxNoticePeriodDays != null) count++;
    if (f.workModes.length > 0) count += f.workModes.length;
    if (f.shifts.length > 0) count += f.shifts.length;
    if (f.verifiedOnly) count++;
    return count;
  });

  ngOnInit(): void {
    // Initialized
  }

  toggleSkill(skillId: number): void {
    this.filters.update((s) => {
      const exists = s.skillIds.includes(skillId);
      return {
        ...s,
        skillIds: exists ? s.skillIds.filter((id) => id !== skillId) : [...s.skillIds, skillId],
      };
    });
  }

  isSkillSelected(skillId: number): boolean {
    return this.filters().skillIds.includes(skillId);
  }

  toggleCredential(credId: number): void {
    this.filters.update((s) => {
      const exists = s.credentialTypeIds.includes(credId);
      return {
        ...s,
        credentialTypeIds: exists
          ? s.credentialTypeIds.filter((id) => id !== credId)
          : [...s.credentialTypeIds, credId],
      };
    });
  }

  isCredentialSelected(credId: number): boolean {
    return this.filters().credentialTypeIds.includes(credId);
  }

  toggleLanguage(code: string): void {
    this.filters.update((s) => {
      const exists = s.languageCodes.includes(code);
      return {
        ...s,
        languageCodes: exists
          ? s.languageCodes.filter((c) => c !== code)
          : [...s.languageCodes, code],
      };
    });
  }

  isLanguageSelected(code: string): boolean {
    return this.filters().languageCodes.includes(code);
  }

  toggleWorkMode(mode: string): void {
    this.filters.update((s) => {
      const exists = s.workModes.includes(mode);
      return {
        ...s,
        workModes: exists ? s.workModes.filter((m) => m !== mode) : [...s.workModes, mode],
      };
    });
  }

  isWorkModeSelected(mode: string): boolean {
    return this.filters().workModes.includes(mode);
  }

  toggleShift(shift: string): void {
    this.filters.update((s) => {
      const exists = s.shifts.includes(shift);
      return {
        ...s,
        shifts: exists ? s.shifts.filter((sh) => sh !== shift) : [...s.shifts, shift],
      };
    });
  }

  isShiftSelected(shift: string): boolean {
    return this.filters().shifts.includes(shift);
  }

  onNoticeChange(days: number | null): void {
    this.filters.update((s) => ({
      ...s,
      maxNoticePeriodDays: s.maxNoticePeriodDays === days ? null : days,
    }));
  }

  onVerifiedOnlyToggle(): void {
    this.filters.update((s) => ({ ...s, verifiedOnly: !s.verifiedOnly }));
  }

  onRoleChange(val: string): void {
    this.filters.update((s) => ({ ...s, roleName: val }));
  }

  onCityChange(val: string): void {
    this.filters.update((s) => ({ ...s, city: val }));
  }

  onMinExperienceChange(val: number | null): void {
    this.filters.update((s) => ({ ...s, minExperienceMonths: val }));
  }

  readonly validationError = signal<string | null>(null);
  onApply(): void {
    const { minExperienceMonths: min, maxExperienceMonths: max } = this.filters();
    if (
      [min, max].some(
        (value) => value != null && (!Number.isInteger(value) || value < 0 || value > 720),
      ) ||
      (min != null && max != null && min > max)
    ) {
      this.validationError.set(
        'Enter whole months from 0 to 720, with minimum experience no greater than maximum.',
      );
      return;
    }
    this.validationError.set(null);
    if (this.actionPending()) return;
    this.actionPending.set(true);
    try {
      this.filterChange.emit(this.filters());
      this.closeDrawer.emit();
    } finally {
      this.actionPending.set(false);
    }
  }

  onReset(): void {
    if (this.actionPending()) return;
    this.validationError.set(null);
    this.filters.set({ ...DEFAULT_CANDIDATE_FILTERS });
    this.resetFilters.emit();
    this.filterChange.emit(this.filters());
  }

  onClose(): void {
    this.closeDrawer.emit();
  }
}
