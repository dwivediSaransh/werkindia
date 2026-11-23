import { Component, ChangeDetectionStrategy, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { Apollo } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';

// ── Types ──────────────────────────────────────────────────────────────────
type WizardState = 'loading' | 'wizard' | 'submitting' | 'success' | 'error';
type StepId = 'vacancy' | 'urgency' | 'job-location';

interface WizardStep {
  id: StepId;
  label: string;
  order: number;
}

interface VacancyOption {
  id: string;
  name: string;
  min: number;
  max: number;
}

interface UrgencyOption {
  id: string;
  name: string;
  days: number;
  description: string;
}

interface JobLocationOption {
  id: string;
  name: string;
  type: 'city' | 'locality' | 'pin' | 'radius';
  value: string;
}

interface ViewModel {
  state: WizardState;
  currentStep: StepId;
  steps: WizardStep[];
  vacancies: VacancyOption[];
  urgencies: UrgencyOption[];
  jobLocations: JobLocationOption[];
  selectedVacancyId: string | null;
  selectedUrgencyId: string | null;
  selectedJobLocationId: string | null;
  vacancyCount: string | null;
  urgencyLevel: string | null;
  jobLocationDetails: {
    type: string;
    value: string;
  } | null;
  isLoading: boolean;
  errorCode: string | null;
  errorMessage: string | null;
  submitLoading: boolean;
}

const WIZARD_STEPS: WizardStep[] = [
  { id: 'vacancy', label: 'Vacancy Count', order: 1 },
  { id: 'urgency', label: 'Fill Urgency', order: 2 },
  { id: 'job-location', label: 'Job Location', order: 3 },
];

const DEFAULT_VACANCY_OPTIONS: VacancyOption[] = [
  { id: 'vac_1', name: '1 position', min: 1, max: 1 },
  { id: 'vac_2', name: '2-5 positions', min: 2, max: 5 },
  { id: 'vac_3', name: '6-10 positions', min: 6, max: 10 },
  { id: 'vac_4', name: '11-20 positions', min: 11, max: 20 },
  { id: 'vac_5', name: '21-50 positions', min: 21, max: 50 },
  { id: 'vac_6', name: '51+ positions', min: 51, max: 999 },
];

const DEFAULT_URGENCY_OPTIONS: UrgencyOption[] = [
  { id: 'urg_1', name: 'As soon as possible', days: 7, description: 'Need to fill within 1 week' },
  { id: 'urg_2', name: 'Within 1 month', days: 30, description: 'Need to fill within 1 month' },
  { id: 'urg_3', name: 'Within 3 months', days: 90, description: 'Need to fill within 3 months' },
  {
    id: 'urg_4',
    name: 'Flexible timeline',
    days: 365,
    description: 'Can take time to find the right candidate',
  },
];

const DEFAULT_JOB_LOCATION_OPTIONS: JobLocationOption[] = [
  { id: 'loc_1', name: 'Mumbai, Maharashtra', type: 'city', value: 'Mumbai' },
  { id: 'loc_2', name: 'Delhi, NCR', type: 'city', value: 'Delhi' },
  { id: 'loc_3', name: 'Bangalore, Karnataka', type: 'city', value: 'Bangalore' },
  { id: 'loc_4', name: 'Connaught Place, Delhi', type: 'locality', value: 'Connaught Place' },
  { id: 'loc_5', name: '400001', type: 'pin', value: '400001' },
  { id: 'loc_6', name: 'Within 10km of Mumbai', type: 'radius', value: '10km' },
];

// ── Component ──────────────────────────────────────────────────────────────
@Component({
  selector: 'iw-build-vacancy-urgency-and-job-location-wizard-step',
  standalone: true,
  imports: [FormsModule, CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-vacancy-urgency-and-job-location-wizard-step.component.html',
  styleUrl: './build-vacancy-urgency-and-job-location-wizard-step.component.scss',
})
export class BuildVacancyUrgencyAndJobLocationWizardStepComponent {
  private readonly apollo = inject(Apollo);

  readonly vm = signal<ViewModel>({
    state: 'loading',
    currentStep: 'vacancy',
    steps: WIZARD_STEPS,
    vacancies: [],
    urgencies: [],
    jobLocations: [],
    selectedVacancyId: null,
    selectedUrgencyId: null,
    selectedJobLocationId: null,
    vacancyCount: null,
    urgencyLevel: null,
    jobLocationDetails: null,
    isLoading: false,
    errorCode: null,
    errorMessage: null,
    submitLoading: false,
  });

  // Template-bound computed signals
  readonly showLoading = computed(() => this.vm().state === 'loading');
  readonly showWizard = computed(() => this.vm().state === 'wizard');
  readonly showSubmitting = computed(() => this.vm().state === 'submitting');
  readonly showSuccess = computed(() => this.vm().state === 'success');
  readonly showError = computed(() => this.vm().state === 'error');

  readonly currentStepIndex = computed(() => {
    const steps = this.vm().steps;
    const current = this.vm().currentStep;
    return steps.findIndex((s) => s.id === current);
  });

  readonly canGoBack = computed(() => this.currentStepIndex() > 0);
  readonly canGoForward = computed(() => {
    const idx = this.currentStepIndex();
    return idx >= 0 && idx < this.vm().steps.length - 1;
  });

  readonly progressPercent = computed(() => {
    const total = this.vm().steps.length;
    const current = this.currentStepIndex();
    return Math.round((current / total) * 100);
  });

  readonly currentStepLabel = computed(() => {
    const step = this.vm().steps.find((s) => s.id === this.vm().currentStep);
    return step?.label ?? '';
  });

  readonly currentStep = computed(() => this.vm().currentStep);
  readonly selectedVacancyId = computed(() => this.vm().selectedVacancyId);
  readonly selectedUrgencyId = computed(() => this.vm().selectedUrgencyId);
  readonly selectedJobLocationId = computed(() => this.vm().selectedJobLocationId);
  readonly vacancyCount = computed(() => this.vm().vacancyCount);
  readonly urgencyLevel = computed(() => this.vm().urgencyLevel);
  readonly jobLocationDetails = computed(() => this.vm().jobLocationDetails);
  readonly errorMessage = computed(() => this.vm().errorMessage);
  readonly steps = computed(() => this.vm().steps);
  readonly submitLoading = computed(() => this.vm().submitLoading);

  readonly vacancyOptions = computed(() => this.vm().vacancies);
  readonly urgencyOptions = computed(() => this.vm().urgencies);
  readonly jobLocationOptions = computed(() => this.vm().jobLocations);

  // ── Lifecycle ───────────────────────────────────────────────────────────
  async ngOnInit(): Promise<void> {
    await this.loadInitialData();
  }

  // ── Data Loading ───────────────────────────────────────────────────────
  private async loadInitialData(): Promise<void> {
    this.vm.update((v) => ({ ...v, state: 'loading', isLoading: true }));

    // Simulate loading vacancy, urgency, and job location options
    // In a real implementation, these would come from GraphQL queries
    // based on the IW8-058 dependency (taxonomy lookup service and cached selectors)

    try {
      // Simulate network delay
      await this.delay(10);
      this.vm.update((v) => ({
        ...v,
        vacancies: DEFAULT_VACANCY_OPTIONS,
        urgencies: DEFAULT_URGENCY_OPTIONS,
        jobLocations: DEFAULT_JOB_LOCATION_OPTIONS,
        state: 'wizard',
        isLoading: false,
        errorCode: null,
        errorMessage: null,
      }));
    } catch (err) {
      console.error('Failed to load initial data:', err);
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        isLoading: false,
        errorCode: 'LOAD_FAILED',
        errorMessage: 'Failed to load vacancy, urgency, or job location data. Please try again.',
      }));
    }
  }

  // ── Vacancy Selection ───────────────────────────────────────────────────
  onVacancySelect(vacancyId: string | null): void {
    this.vm.update((v) => {
      const vacancy = v.vacancies.find((vac) => vac.id === vacancyId);
      return {
        ...v,
        selectedVacancyId: vacancyId,
        vacancyCount: vacancy ? vacancy.name : null,
      };
    });
  }

  // ── Urgency Selection ───────────────────────────────────────────────────
  onUrgencySelect(urgencyId: string | null): void {
    this.vm.update((v) => {
      const urgency = v.urgencies.find((urg) => urg.id === urgencyId);
      return {
        ...v,
        selectedUrgencyId: urgencyId,
        urgencyLevel: urgency ? urgency.name : null,
      };
    });
  }

  // ── Job Location Selection ──────────────────────────────────────────────
  onJobLocationSelect(locationId: string | null): void {
    this.vm.update((v) => {
      const location = v.jobLocations.find((loc) => loc.id === locationId);
      return {
        ...v,
        selectedJobLocationId: locationId,
        jobLocationDetails: location ? { type: location.type, value: location.value } : null,
      };
    });
  }

  // ── Step Navigation ─────────────────────────────────────────────────────
  onNextStep(): void {
    const idx = this.currentStepIndex();
    if (idx < this.vm().steps.length - 1) {
      const nextStep = this.vm().steps[idx + 1];
      this.vm.update((v) => ({ ...v, currentStep: nextStep.id }));
    }
  }

  onBackStep(): void {
    const idx = this.currentStepIndex();
    if (idx > 0) {
      const prevStep = this.vm().steps[idx - 1];
      this.vm.update((v) => ({ ...v, currentStep: prevStep.id }));
    }
  }

  onStepClick(stepId: StepId): void {
    const idx = this.vm().steps.findIndex((s) => s.id === stepId);
    const currentIdx = this.currentStepIndex();
    if (idx >= 0 && idx <= currentIdx) {
      this.vm.update((v) => ({ ...v, currentStep: stepId }));
    }
  }

  // ── Form Submission ─────────────────────────────────────────────────────
  async onSubmit(): Promise<void> {
    if (this.vm().submitLoading) return;

    // Validate that we have all required selections
    if (!this.vm().selectedVacancyId) {
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        errorCode: 'VALIDATION_FAILED',
        errorMessage: 'Please select a vacancy count',
      }));
      return;
    }

    if (!this.vm().selectedUrgencyId) {
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        errorCode: 'VALIDATION_FAILED',
        errorMessage: 'Please select a fill urgency',
      }));
      return;
    }

    if (!this.vm().selectedJobLocationId) {
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        errorCode: 'VALIDATION_FAILED',
        errorMessage: 'Please select a job location',
      }));
      return;
    }

    this.vm.update((v) => ({ ...v, state: 'submitting', submitLoading: true, errorCode: null }));

    try {
      // In a real implementation, this would submit the data to the backend
      // For now, simulate successful submission
      await new Promise((resolve) => setTimeout(resolve, 1000));

      this.vm.update((v) => ({
        ...v,
        state: 'success',
        submitLoading: false,
        errorCode: null,
        errorMessage: null,
      }));
    } catch (err) {
      console.error('Submission failed:', err);
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        submitLoading: false,
        errorCode: 'SUBMIT_FAILED',
        errorMessage:
          'Failed to submit vacancy, urgency, and job location selection. Please try again.',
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
      currentStep: 'vacancy',
      selectedVacancyId: null,
      selectedUrgencyId: null,
      selectedJobLocationId: null,
      vacancyCount: null,
      urgencyLevel: null,
      jobLocationDetails: null,
      errorCode: null,
      errorMessage: null,
    }));
  }

  // ── Helper Methods ───────────────────────────────────────────────────────
  private delay(ms: number): Promise<void> {
    return new Promise((resolve) => setTimeout(resolve, ms));
  }
}
