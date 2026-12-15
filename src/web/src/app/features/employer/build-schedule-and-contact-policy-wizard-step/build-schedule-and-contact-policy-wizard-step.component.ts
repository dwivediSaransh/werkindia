import {
  Component,
  ChangeDetectionStrategy,
  EventEmitter,
  Output,
  OnInit,
  computed,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';

// ── Types ──────────────────────────────────────────────────────────────────

export type ScheduleWizardState = 'loading' | 'wizard' | 'submitting' | 'success' | 'error';

export type ScheduleStepId = 'timing' | 'weekdays' | 'contact-policy';

export interface ScheduleWizardStep {
  id: ScheduleStepId;
  label: string;
  order: number;
}

export interface ShiftTimingOption {
  id: string;
  name: string;
  description: string;
  requiresShiftTimes: boolean;
}

export interface WeekdayOption {
  id: string;
  name: string;
  abbreviation: string;
}

export interface ContactChannelOption {
  id: string;
  name: string;
  description: string;
}

export interface ContactWindowOption {
  id: string;
  name: string;
  description: string;
  startTime: string;
  endTime: string;
  isCustom: boolean;
}

/** Public contract consumed by the job wizard shell (IW8-098). */
export interface ScheduleContactPolicyResult {
  timingId: string;
  shiftStartTime: string | null;
  shiftEndTime: string | null;
  weekdayIds: string[];
  channelIds: string[];
  windowId: string;
  windowStartTime: string;
  windowEndTime: string;
  maxContactsPerWeek: number;
}

interface StableError {
  code: string;
  message: string;
}

interface ViewModel {
  state: ScheduleWizardState;
  currentStep: ScheduleStepId;
  steps: ScheduleWizardStep[];
  timingOptions: ShiftTimingOption[];
  weekdayOptions: WeekdayOption[];
  channelOptions: ContactChannelOption[];
  windowOptions: ContactWindowOption[];
  selectedTimingId: string | null;
  shiftStartTime: string;
  shiftEndTime: string;
  selectedWeekdayIds: string[];
  selectedChannelIds: string[];
  selectedWindowId: string | null;
  customWindowStart: string;
  customWindowEnd: string;
  maxContactsPerWeek: number;
  isLoading: boolean;
  submitLoading: boolean;
  errorCode: string | null;
  errorMessage: string | null;
  validationErrorCode: string | null;
  validationErrorMessage: string | null;
  lastResult: ScheduleContactPolicyResult | null;
}

// ── Reference data ─────────────────────────────────────────────────────────

const WIZARD_STEPS: ScheduleWizardStep[] = [
  { id: 'timing', label: 'Shift & Timing', order: 1 },
  { id: 'weekdays', label: 'Weekdays', order: 2 },
  { id: 'contact-policy', label: 'Contact Policy', order: 3 },
];

const SHIFT_TIMING_OPTIONS: ShiftTimingOption[] = [
  {
    id: 'full_time',
    name: 'Full time',
    description: 'Standard full-day schedule',
    requiresShiftTimes: false,
  },
  {
    id: 'part_time',
    name: 'Part time',
    description: 'Reduced daily hours',
    requiresShiftTimes: false,
  },
  {
    id: 'flexible',
    name: 'Flexible hours',
    description: 'Candidate agrees start and end time with the employer',
    requiresShiftTimes: false,
  },
  {
    id: 'rotational_shift',
    name: 'Rotational shift',
    description: 'Rotating shifts across the working week',
    requiresShiftTimes: true,
  },
  {
    id: 'fixed_night_shift',
    name: 'Fixed night shift',
    description: 'Fixed overnight shift',
    requiresShiftTimes: true,
  },
];

const WEEKDAY_OPTIONS: WeekdayOption[] = [
  { id: 'monday', name: 'Monday', abbreviation: 'Mon' },
  { id: 'tuesday', name: 'Tuesday', abbreviation: 'Tue' },
  { id: 'wednesday', name: 'Wednesday', abbreviation: 'Wed' },
  { id: 'thursday', name: 'Thursday', abbreviation: 'Thu' },
  { id: 'friday', name: 'Friday', abbreviation: 'Fri' },
  { id: 'saturday', name: 'Saturday', abbreviation: 'Sat' },
  { id: 'sunday', name: 'Sunday', abbreviation: 'Sun' },
];

const CONTACT_CHANNEL_OPTIONS: ContactChannelOption[] = [
  { id: 'call', name: 'Phone call', description: 'Employer may call the candidate' },
  { id: 'message', name: 'Message', description: 'Employer may send SMS or WhatsApp messages' },
  { id: 'email', name: 'Email', description: 'Employer may email the candidate' },
];

const CONTACT_WINDOW_OPTIONS: ContactWindowOption[] = [
  {
    id: 'business_hours',
    name: 'Business hours',
    description: 'Weekdays 09:00-18:00',
    startTime: '09:00',
    endTime: '18:00',
    isCustom: false,
  },
  {
    id: 'morning',
    name: 'Morning only',
    description: 'Every day 08:00-12:00',
    startTime: '08:00',
    endTime: '12:00',
    isCustom: false,
  },
  {
    id: 'evening',
    name: 'Evening only',
    description: 'Every day 17:00-21:00',
    startTime: '17:00',
    endTime: '21:00',
    isCustom: false,
  },
  {
    id: 'weekend',
    name: 'Weekends',
    description: 'Saturday and Sunday 10:00-16:00',
    startTime: '10:00',
    endTime: '16:00',
    isCustom: false,
  },
  {
    id: 'custom',
    name: 'Custom window',
    description: 'Choose your own candidate contact window',
    startTime: '09:00',
    endTime: '18:00',
    isCustom: true,
  },
];

/**
 * Candidate contact is only permitted inside 07:00-22:00. A window outside this
 * range is rejected with the stable `OUTSIDE_CONTACT_WINDOW` code.
 */
const MIN_CONTACT_HOUR = '07:00';
const MAX_CONTACT_HOUR = '22:00';
const DEFAULT_MAX_CONTACTS_PER_WEEK = 3;

function mapStableError(error: unknown): StableError {
  const candidate = error as { errorCode?: string; errorMessage?: string } | null;
  const code = candidate?.errorCode;
  switch (code) {
    case 'OUTSIDE_CONTACT_WINDOW':
      return {
        code: 'OUTSIDE_CONTACT_WINDOW',
        message: 'The candidate contact window is outside the permitted hours.',
      };
    case 'CONTACT_REVEAL_NOT_ALLOWED':
      return {
        code: 'CONTACT_REVEAL_NOT_ALLOWED',
        message: 'Candidate contact is not permitted for this contact policy.',
      };
    case 'CONTACT_NOT_AVAILABLE':
      return {
        code: 'CONTACT_NOT_AVAILABLE',
        message: 'The candidate contact policy is not available for this job.',
      };
    case 'FORBIDDEN':
      return {
        code: 'FORBIDDEN',
        message: 'You are not allowed to change the schedule for this job.',
      };
    case 'VALIDATION_FAILED':
      return {
        code: 'VALIDATION_FAILED',
        message: candidate?.errorMessage ?? 'Please review the schedule and contact policy.',
      };
    default:
      return {
        code: 'SUBMIT_FAILED',
        message: 'Failed to save the schedule and contact policy. Please try again.',
      };
  }
}

// ── Component ──────────────────────────────────────────────────────────────

@Component({
  selector: 'iw-build-schedule-and-contact-policy-wizard-step',
  standalone: true,
  imports: [FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-schedule-and-contact-policy-wizard-step.component.html',
  styleUrl: './build-schedule-and-contact-policy-wizard-step.component.scss',
})
export class BuildScheduleAndContactPolicyWizardStepComponent implements OnInit {
  /** Emitted once the schedule and contact policy has been saved successfully. */
  @Output() readonly completed = new EventEmitter<ScheduleContactPolicyResult>();

  readonly vm = signal<ViewModel>({
    state: 'loading',
    currentStep: 'timing',
    steps: WIZARD_STEPS,
    timingOptions: [],
    weekdayOptions: [],
    channelOptions: [],
    windowOptions: [],
    selectedTimingId: null,
    shiftStartTime: '09:00',
    shiftEndTime: '18:00',
    selectedWeekdayIds: [],
    selectedChannelIds: [],
    selectedWindowId: null,
    customWindowStart: '09:00',
    customWindowEnd: '18:00',
    maxContactsPerWeek: DEFAULT_MAX_CONTACTS_PER_WEEK,
    isLoading: false,
    submitLoading: false,
    errorCode: null,
    errorMessage: null,
    validationErrorCode: null,
    validationErrorMessage: null,
    lastResult: null,
  });

  // ── Template-bound computed signals ─────────────────────────────────────

  readonly showLoading = computed(() => this.vm().state === 'loading');
  readonly showWizard = computed(() => this.vm().state === 'wizard');
  readonly showSubmitting = computed(() => this.vm().state === 'submitting');
  readonly showSuccess = computed(() => this.vm().state === 'success');
  readonly showError = computed(() => this.vm().state === 'error');
  readonly showForm = computed(() => {
    const state = this.vm().state;
    return state === 'wizard' || state === 'submitting';
  });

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
    return total > 0 ? Math.round((current / total) * 100) : 0;
  });

  readonly currentStepLabel = computed(() => {
    const step = this.vm().steps.find((s) => s.id === this.vm().currentStep);
    return step?.label ?? '';
  });

  readonly currentStep = computed(() => this.vm().currentStep);
  readonly steps = computed(() => this.vm().steps);
  readonly timingOptions = computed(() => this.vm().timingOptions);
  readonly weekdayOptions = computed(() => this.vm().weekdayOptions);
  readonly channelOptions = computed(() => this.vm().channelOptions);
  readonly windowOptions = computed(() => this.vm().windowOptions);
  readonly selectedTimingId = computed(() => this.vm().selectedTimingId);
  readonly shiftStartTime = computed(() => this.vm().shiftStartTime);
  readonly shiftEndTime = computed(() => this.vm().shiftEndTime);
  readonly selectedWeekdayIds = computed(() => this.vm().selectedWeekdayIds);
  readonly selectedChannelIds = computed(() => this.vm().selectedChannelIds);
  readonly selectedWindowId = computed(() => this.vm().selectedWindowId);
  readonly customWindowStart = computed(() => this.vm().customWindowStart);
  readonly customWindowEnd = computed(() => this.vm().customWindowEnd);
  readonly maxContactsPerWeek = computed(() => this.vm().maxContactsPerWeek);
  readonly isLoading = computed(() => this.vm().isLoading);
  readonly submitLoading = computed(() => this.vm().submitLoading);
  readonly errorCode = computed(() => this.vm().errorCode);
  readonly errorMessage = computed(() => this.vm().errorMessage);
  readonly validationErrorCode = computed(() => this.vm().validationErrorCode);
  readonly validationErrorMessage = computed(() => this.vm().validationErrorMessage);
  readonly lastResult = computed(() => this.vm().lastResult);

  readonly selectedTiming = computed(() => {
    const timingId = this.vm().selectedTimingId;
    return this.vm().timingOptions.find((option) => option.id === timingId) ?? null;
  });

  readonly requiresShiftTimes = computed(() => this.selectedTiming()?.requiresShiftTimes ?? false);

  /** Resolved contact window, substituting the custom start/end times when chosen. */
  readonly activeWindow = computed<ContactWindowOption | null>(() => {
    const v = this.vm();
    const option = v.windowOptions.find((window) => window.id === v.selectedWindowId);
    if (!option) {
      return null;
    }
    if (!option.isCustom) {
      return option;
    }
    return { ...option, startTime: v.customWindowStart, endTime: v.customWindowEnd };
  });

  readonly isCustomWindow = computed(() => this.activeWindow()?.isCustom ?? false);

  readonly contactWindowSummary = computed(() => {
    const window = this.activeWindow();
    if (!window) {
      return 'No contact window selected';
    }
    return `${window.name} · ${window.startTime}-${window.endTime}`;
  });

  readonly canSubmit = computed(
    () => !!this.vm().selectedTimingId && this.vm().selectedWeekdayIds.length > 0,
  );

  // ── Lifecycle ───────────────────────────────────────────────────────────

  ngOnInit(): void {
    void this.loadInitialData();
  }

  // ── Data loading ────────────────────────────────────────────────────────

  private async loadInitialData(): Promise<void> {
    this.vm.update((v) => ({ ...v, state: 'loading', isLoading: true }));

    try {
      // Reference data for this step is static; the wizard shell (IW8-098) owns
      // the GraphQL draft queries, so no API call is made here.
      this.vm.update((v) => ({
        ...v,
        timingOptions: SHIFT_TIMING_OPTIONS,
        weekdayOptions: WEEKDAY_OPTIONS,
        channelOptions: CONTACT_CHANNEL_OPTIONS,
        windowOptions: CONTACT_WINDOW_OPTIONS,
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
        errorMessage: 'Failed to load schedule and contact policy options. Please try again.',
      }));
    }
  }

  // ── Shift & timing ──────────────────────────────────────────────────────

  onTimingSelect(timingId: string): void {
    this.vm.update((v) => ({
      ...v,
      selectedTimingId: timingId,
      validationErrorCode: null,
      validationErrorMessage: null,
    }));
  }

  onShiftStartChange(value: string): void {
    this.vm.update((v) => ({ ...v, shiftStartTime: value }));
  }

  onShiftEndChange(value: string): void {
    this.vm.update((v) => ({ ...v, shiftEndTime: value }));
  }

  // ── Weekdays ────────────────────────────────────────────────────────────

  onWeekdayToggle(weekdayId: string): void {
    this.vm.update((v) => {
      const selected = new Set(v.selectedWeekdayIds);
      if (selected.has(weekdayId)) {
        selected.delete(weekdayId);
      } else {
        selected.add(weekdayId);
      }
      return {
        ...v,
        selectedWeekdayIds: Array.from(selected),
        validationErrorCode: null,
        validationErrorMessage: null,
      };
    });
  }

  isWeekdaySelected(weekdayId: string): boolean {
    return this.vm().selectedWeekdayIds.includes(weekdayId);
  }

  // ── Contact policy ──────────────────────────────────────────────────────

  onChannelToggle(channelId: string): void {
    this.vm.update((v) => {
      const selected = new Set(v.selectedChannelIds);
      if (selected.has(channelId)) {
        selected.delete(channelId);
      } else {
        selected.add(channelId);
      }
      return {
        ...v,
        selectedChannelIds: Array.from(selected),
        validationErrorCode: null,
        validationErrorMessage: null,
      };
    });
  }

  isChannelSelected(channelId: string): boolean {
    return this.vm().selectedChannelIds.includes(channelId);
  }

  onWindowSelect(windowId: string): void {
    this.vm.update((v) => ({
      ...v,
      selectedWindowId: windowId,
      validationErrorCode: null,
      validationErrorMessage: null,
    }));
  }

  onCustomWindowStartChange(value: string): void {
    this.vm.update((v) => ({ ...v, customWindowStart: value }));
  }

  onCustomWindowEndChange(value: string): void {
    this.vm.update((v) => ({ ...v, customWindowEnd: value }));
  }

  onMaxContactsChange(value: string | number): void {
    const parsed = typeof value === 'number' ? value : Number.parseInt(value, 10);
    this.vm.update((v) => ({
      ...v,
      maxContactsPerWeek: Number.isNaN(parsed) ? 0 : parsed,
      validationErrorCode: null,
      validationErrorMessage: null,
    }));
  }

  // ── Step navigation ─────────────────────────────────────────────────────

  onNextStep(): void {
    const idx = this.currentStepIndex();
    if (idx >= 0 && idx < this.vm().steps.length - 1) {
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

  onStepClick(stepId: ScheduleStepId): void {
    const idx = this.vm().steps.findIndex((s) => s.id === stepId);
    const currentIdx = this.currentStepIndex();
    if (idx >= 0 && idx <= currentIdx) {
      this.vm.update((v) => ({ ...v, currentStep: stepId }));
    }
  }

  // ── Validation ──────────────────────────────────────────────────────────

  private validate(): StableError | null {
    const v = this.vm();

    if (!v.selectedTimingId) {
      return { code: 'VALIDATION_FAILED', message: 'Please select a shift timing' };
    }

    if (this.requiresShiftTimes()) {
      if (!v.shiftStartTime || !v.shiftEndTime) {
        return {
          code: 'VALIDATION_FAILED',
          message: 'Please provide the shift start and end time',
        };
      }
      if (v.shiftStartTime >= v.shiftEndTime) {
        return {
          code: 'VALIDATION_FAILED',
          message: 'Shift start time must be before the shift end time',
        };
      }
    }

    if (v.selectedWeekdayIds.length === 0) {
      return { code: 'VALIDATION_FAILED', message: 'Please select at least one weekday' };
    }

    if (v.selectedChannelIds.length === 0) {
      return {
        code: 'VALIDATION_FAILED',
        message: 'Please allow at least one candidate contact channel',
      };
    }

    const window = this.activeWindow();
    if (!window) {
      return { code: 'VALIDATION_FAILED', message: 'Please select a candidate contact window' };
    }
    if (window.startTime >= window.endTime) {
      return {
        code: 'VALIDATION_FAILED',
        message: 'Contact window start time must be before the end time',
      };
    }
    if (window.startTime < MIN_CONTACT_HOUR || window.endTime > MAX_CONTACT_HOUR) {
      return {
        code: 'OUTSIDE_CONTACT_WINDOW',
        message: 'Contact window must be between 07:00 and 22:00',
      };
    }

    if (
      !Number.isInteger(v.maxContactsPerWeek) ||
      v.maxContactsPerWeek < 1 ||
      v.maxContactsPerWeek > 10
    ) {
      return {
        code: 'VALIDATION_FAILED',
        message: 'Maximum contacts per week must be between 1 and 10',
      };
    }

    return null;
  }

  // ── Submission ──────────────────────────────────────────────────────────

  private buildResult(): ScheduleContactPolicyResult {
    const v = this.vm();
    const window = this.activeWindow();
    return {
      timingId: v.selectedTimingId ?? '',
      shiftStartTime: this.requiresShiftTimes() ? v.shiftStartTime : null,
      shiftEndTime: this.requiresShiftTimes() ? v.shiftEndTime : null,
      weekdayIds: [...v.selectedWeekdayIds],
      channelIds: [...v.selectedChannelIds],
      windowId: window?.id ?? '',
      windowStartTime: window?.startTime ?? '',
      windowEndTime: window?.endTime ?? '',
      maxContactsPerWeek: v.maxContactsPerWeek,
    };
  }

  async onSubmit(): Promise<void> {
    if (this.vm().submitLoading) {
      return;
    }

    const validationError = this.validate();
    if (validationError) {
      this.vm.update((v) => ({
        ...v,
        validationErrorCode: validationError.code,
        validationErrorMessage: validationError.message,
        errorCode: null,
        errorMessage: null,
      }));
      return;
    }

    const result = this.buildResult();
    this.vm.update((v) => ({
      ...v,
      state: 'submitting',
      submitLoading: true,
      validationErrorCode: null,
      validationErrorMessage: null,
      errorCode: null,
      errorMessage: null,
    }));

    try {
      await this.persistSchedulePolicy(result);
      this.vm.update((v) => ({
        ...v,
        state: 'success',
        submitLoading: false,
        lastResult: result,
        errorCode: null,
        errorMessage: null,
      }));
      this.completed.emit(result);
    } catch (error) {
      const mapped = mapStableError(error);
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        submitLoading: false,
        errorCode: mapped.code,
        errorMessage: mapped.message,
      }));
    }
  }

  /**
   * Persists the step payload. The wizard shell (IW8-098) owns the draft
   * mutation; this step only owns its slice of the payload, so the default
   * implementation resolves without touching the network.
   */
  protected async persistSchedulePolicy(_result: ScheduleContactPolicyResult): Promise<void> {
    await new Promise((resolve) => setTimeout(resolve, 0));
  }

  onRetryFromError(): void {
    if (this.vm().state === 'error') {
      this.vm.update((v) => ({
        ...v,
        state: 'wizard',
        errorCode: null,
        errorMessage: null,
      }));
    }
  }

  onReset(): void {
    this.vm.update((v) => ({
      ...v,
      state: 'wizard',
      currentStep: 'timing',
      selectedTimingId: null,
      shiftStartTime: '09:00',
      shiftEndTime: '18:00',
      selectedWeekdayIds: [],
      selectedChannelIds: [],
      selectedWindowId: null,
      customWindowStart: '09:00',
      customWindowEnd: '18:00',
      maxContactsPerWeek: DEFAULT_MAX_CONTACTS_PER_WEEK,
      submitLoading: false,
      errorCode: null,
      errorMessage: null,
      validationErrorCode: null,
      validationErrorMessage: null,
      lastResult: null,
    }));
  }
}
