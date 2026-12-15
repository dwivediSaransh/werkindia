import { Component, ChangeDetectionStrategy, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';

// ── Types ──────────────────────────────────────────────────────────────────
type WizardState = 'loading' | 'wizard' | 'submitting' | 'success' | 'error';
type ExperienceLevel = 'any' | 'fresher' | 'experienced';

interface QualificationOption {
  id: string;
  name: string;
}

interface LanguageOption {
  id: string;
  name: string;
}

interface ProficiencyLevel {
  id: string;
  name: string;
}

interface ViewModel {
  state: WizardState;
  experienceLevel: ExperienceLevel;
  minMonths: number | null;
  maxMonths: number | null;
  selectedQualificationIds: string[];
  course: string;
  selectedLanguageIds: string[];
  selectedProficiencyId: string | null;
  qualifications: QualificationOption[];
  languages: LanguageOption[];
  proficiencyLevels: ProficiencyLevel[];
  isLoading: boolean;
  errorCode: string | null;
  errorMessage: string | null;
  submitLoading: boolean;
}

const QUALIFICATION_OPTIONS: QualificationOption[] = [
  { id: 'qual_1', name: 'High School' },
  { id: 'qual_2', name: "Bachelor's Degree" },
  { id: 'qual_3', name: "Master's Degree" },
  { id: 'qual_4', name: 'PhD' },
  { id: 'qual_5', name: 'Diploma' },
  { id: 'qual_6', name: 'Certificate' },
];

const LANGUAGE_OPTIONS: LanguageOption[] = [
  { id: 'lang_1', name: 'English' },
  { id: 'lang_2', name: 'Hindi' },
  { id: 'lang_3', name: 'Spanish' },
  { id: 'lang_4', name: 'French' },
  { id: 'lang_5', name: 'German' },
  { id: 'lang_6', name: 'Mandarin' },
];

const PROFICIENCY_LEVELS: ProficiencyLevel[] = [
  { id: 'prof_1', name: 'Beginner' },
  { id: 'prof_2', name: 'Intermediate' },
  { id: 'prof_3', name: 'Advanced' },
  { id: 'prof_4', name: 'Fluent' },
  { id: 'prof_5', name: 'Native' },
];

const DEFAULT_VIEW_MODEL: ViewModel = {
  state: 'loading',
  experienceLevel: 'any',
  minMonths: null,
  maxMonths: null,
  selectedQualificationIds: [],
  course: '',
  selectedLanguageIds: [],
  selectedProficiencyId: null,
  qualifications: QUALIFICATION_OPTIONS,
  languages: LANGUAGE_OPTIONS,
  proficiencyLevels: PROFICIENCY_LEVELS,
  isLoading: false,
  errorCode: null,
  errorMessage: null,
  submitLoading: false,
};

// ── Component ──────────────────────────────────────────────────────────────
@Component({
  selector: 'iw-build-experience-education-and-language-requirement-step',
  standalone: true,
  imports: [FormsModule, CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-experience-education-and-language-requirement-step.component.html',
  styleUrl: './build-experience-education-and-language-requirement-step.component.scss',
})
export class BuildExperienceEducationAndLanguageRequirementStepComponent {
  readonly vm = signal<ViewModel>({ ...DEFAULT_VIEW_MODEL });

  // Template-bound computed signals
  readonly showLoading = computed(() => this.vm().state === 'loading');
  readonly showWizard = computed(() => this.vm().state === 'wizard');
  readonly showSubmitting = computed(() => this.vm().state === 'submitting');
  readonly showSuccess = computed(() => this.vm().state === 'success');
  readonly showError = computed(() => this.vm().state === 'error');

  readonly experienceLevel = computed(() => this.vm().experienceLevel);
  readonly minMonths = computed(() => this.vm().minMonths);
  readonly maxMonths = computed(() => this.vm().maxMonths);
  readonly selectedQualificationIds = computed(() => this.vm().selectedQualificationIds);
  readonly course = computed(() => this.vm().course);
  readonly selectedLanguageIds = computed(() => this.vm().selectedLanguageIds);
  readonly selectedProficiencyId = computed(() => this.vm().selectedProficiencyId);
  readonly qualifications = computed(() => this.vm().qualifications);
  readonly languages = computed(() => this.vm().languages);
  readonly proficiencyLevels = computed(() => this.vm().proficiencyLevels);
  readonly isLoading = computed(() => this.vm().isLoading);
  readonly errorMessage = computed(() => this.vm().errorMessage);
  readonly submitLoading = computed(() => this.vm().submitLoading);

  // ── Lifecycle ───────────────────────────────────────────────────────────
  ngOnInit(): void {
    this.loadInitialData().then();
  }

  // ── Data Loading ───────────────────────────────────────────────────────
  private async loadInitialData(): Promise<void> {
    this.vm.update((v) => ({ ...v, state: 'loading', isLoading: true }));

    try {
      await new Promise((resolve) => setTimeout(resolve, 0));

      this.vm.update((v) => ({
        ...v,
        qualifications: QUALIFICATION_OPTIONS,
        languages: LANGUAGE_OPTIONS,
        proficiencyLevels: PROFICIENCY_LEVELS,
        state: 'wizard',
        isLoading: false,
        errorCode: null,
        errorMessage: null,
      }));
    } catch {
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        isLoading: false,
        errorCode: 'LOAD_FAILED',
        errorMessage: 'Failed to load requirement data. Please try again.',
      }));
    }
  }

  // ── Experience Level ─────────────────────────────────────────────────────
  onExperienceLevelChange(level: ExperienceLevel): void {
    this.vm.update((v) => ({
      ...v,
      experienceLevel: level,
      // Reset min/max months when switching to any or fresher
      minMonths: level === 'experienced' ? v.minMonths : null,
      maxMonths: level === 'experienced' ? v.maxMonths : null,
    }));
  }

  onMinMonthsChange(value: string): void {
    const num = parseInt(value, 10);
    this.vm.update((v) => ({
      ...v,
      minMonths: isNaN(num) ? null : num,
    }));
  }

  onMaxMonthsChange(value: string): void {
    const num = parseInt(value, 10);
    this.vm.update((v) => ({
      ...v,
      maxMonths: isNaN(num) ? null : num,
    }));
  }

  // ── Qualification and Course ─────────────────────────────────────────────
  onQualificationToggle(qualificationId: string): void {
    this.vm.update((v) => {
      const selected = new Set(v.selectedQualificationIds);
      if (selected.has(qualificationId)) {
        selected.delete(qualificationId);
      } else {
        selected.add(qualificationId);
      }
      return { ...v, selectedQualificationIds: Array.from(selected) };
    });
  }

  onCourseChange(value: string): void {
    this.vm.update((v) => ({ ...v, course: value }));
  }

  // ── Language and Proficiency ─────────────────────────────────────────────
  onLanguageToggle(languageId: string): void {
    this.vm.update((v) => {
      const selected = new Set(v.selectedLanguageIds);
      if (selected.has(languageId)) {
        selected.delete(languageId);
      } else {
        selected.add(languageId);
      }
      // Reset proficiency when language selection changes
      return { ...v, selectedLanguageIds: Array.from(selected), selectedProficiencyId: null };
    });
  }

  onProficiencyChange(proficiencyId: string): void {
    this.vm.update((v) => ({ ...v, selectedProficiencyId: proficiencyId }));
  }

  // ── Form Submission ─────────────────────────────────────────────────────
  async onSubmit(): Promise<void> {
    if (this.vm().submitLoading) return;

    if (this.vm().experienceLevel === 'experienced') {
      if (this.vm().minMonths === null || this.vm().maxMonths === null) {
        this.setValidationError('Please specify both minimum and maximum months of experience.');
        return;
      }
      if (this.vm().minMonths! > this.vm().maxMonths!) {
        this.setValidationError('Minimum months cannot be greater than maximum months.');
        return;
      }
    }

    if (this.vm().selectedQualificationIds.length === 0 && !this.vm().course.trim()) {
      this.setValidationError('Please select at least one qualification or specify a course.');
      return;
    }

    if (this.vm().selectedLanguageIds.length === 0) {
      this.setValidationError('Please select at least one language.');
      return;
    }
    if (!this.vm().selectedProficiencyId) {
      this.setValidationError('Please select a proficiency level.');
      return;
    }

    this.vm.update((v) => ({ ...v, state: 'submitting', submitLoading: true, errorCode: null }));

    try {
      await new Promise((resolve) => setTimeout(resolve, 0));

      this.vm.update((v) => ({
        ...v,
        state: 'success',
        submitLoading: false,
        errorCode: null,
        errorMessage: null,
      }));
    } catch {
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        submitLoading: false,
        errorCode: 'SUBMIT_FAILED',
        errorMessage:
          'Failed to submit experience, education, and language requirements. Please try again.',
      }));
    }
  }

  onRetryFromError(): void {
    if (this.vm().state === 'error') {
      this.vm.update((v) => ({ ...v, state: 'wizard', errorCode: null, errorMessage: null }));
    }
  }

  onReset(): void {
    this.vm.update((v) => ({
      ...v,
      state: 'wizard',
      experienceLevel: 'any',
      minMonths: null,
      maxMonths: null,
      selectedQualificationIds: [],
      course: '',
      selectedLanguageIds: [],
      selectedProficiencyId: null,
    }));
  }

  private setValidationError(message: string): void {
    this.vm.update((v) => ({
      ...v,
      state: 'error',
      submitLoading: false,
      errorCode: 'VALIDATION_FAILED',
      errorMessage: message,
    }));
  }
}
