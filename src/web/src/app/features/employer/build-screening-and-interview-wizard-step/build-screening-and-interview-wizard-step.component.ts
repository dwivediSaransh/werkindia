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

export type ScreeningInterviewState = 'loading' | 'wizard' | 'submitting' | 'success' | 'error';

export type ScreeningStepId = 'screening' | 'walk-in' | 'interview-windows';

export type ScreeningAnswerType =
  'yes_no' | 'single_choice' | 'multi_choice' | 'short_text' | 'number';

export type ApplicationGateValue = 'block' | 'warn' | 'none';

export type InterviewWindowFormat = 'in_person' | 'virtual' | 'phone' | 'hybrid';

export type AddressVisibilityValue = 'public' | 'organisation_only' | 'hidden';

export interface ScreeningWizardStep {
  id: ScreeningStepId;
  label: string;
  order: number;
}

export interface AnswerTypeOption {
  id: ScreeningAnswerType;
  name: string;
  description: string;
  requiresOptions: boolean;
}

export interface ApplicationGateOption {
  id: ApplicationGateValue;
  name: string;
  description: string;
}

export interface InterviewFormatOption {
  id: InterviewWindowFormat;
  name: string;
  requiresAddress: boolean;
}

export interface AddressVisibilityOption {
  id: AddressVisibilityValue;
  name: string;
  description: string;
}

export interface ScreeningQuestionDraft {
  id: string;
  key: string;
  prompt: string;
  answerType: ScreeningAnswerType;
  optionsText: string;
  required: boolean;
  applicationGate: ApplicationGateValue;
}

export interface ScreeningQuestionPayload {
  key: string;
  prompt: string;
  answerType: ScreeningAnswerType;
  options: string[];
  required: boolean;
  applicationGate: ApplicationGateValue;
  displayOrder: number;
}

export interface InterviewWindowDraft {
  id: string;
  interviewType: InterviewWindowFormat;
  interviewDate: string;
  windowStartTime: string;
  windowEndTime: string;
  addressText: string;
  instructions: string;
  addressVisibility: AddressVisibilityValue;
}

export interface InterviewWindowPayload {
  interviewType: InterviewWindowFormat;
  interviewDate: string;
  windowStartTime: string;
  windowEndTime: string;
  addressText: string;
  instructions: string;
  addressVisibility: AddressVisibilityValue;
  walkIn: boolean;
}

/** Public contract consumed by the job wizard shell (IW8-098) and IW8-106. */
export interface ScreeningInterviewResult {
  screeningQuestions: ScreeningQuestionPayload[];
  walkInEnabled: boolean;
  interviewWindows: InterviewWindowPayload[];
}

interface StableError {
  code: string;
  message: string;
}

interface ViewModel {
  state: ScreeningInterviewState;
  currentStep: ScreeningStepId;
  steps: ScreeningWizardStep[];
  answerTypes: AnswerTypeOption[];
  gateOptions: ApplicationGateOption[];
  formatOptions: InterviewFormatOption[];
  visibilityOptions: AddressVisibilityOption[];
  questions: ScreeningQuestionDraft[];
  walkInEnabled: boolean;
  walkInDate: string;
  walkInStartTime: string;
  walkInEndTime: string;
  walkInAddress: string;
  walkInVisibility: AddressVisibilityValue;
  windows: InterviewWindowDraft[];
  isLoading: boolean;
  submitLoading: boolean;
  errorCode: string | null;
  errorMessage: string | null;
  validationErrorCode: string | null;
  validationErrorMessage: string | null;
  lastResult: ScreeningInterviewResult | null;
}

// ── Reference data ─────────────────────────────────────────────────────────

const WIZARD_STEPS: ScreeningWizardStep[] = [
  { id: 'screening', label: 'Screening Questions', order: 1 },
  { id: 'walk-in', label: 'Walk-in', order: 2 },
  { id: 'interview-windows', label: 'Interview Windows', order: 3 },
];

const ANSWER_TYPE_OPTIONS: AnswerTypeOption[] = [
  {
    id: 'yes_no',
    name: 'Yes / No',
    description: 'Candidate answers yes or no',
    requiresOptions: false,
  },
  {
    id: 'single_choice',
    name: 'Single choice',
    description: 'Candidate picks one option',
    requiresOptions: true,
  },
  {
    id: 'multi_choice',
    name: 'Multiple choice',
    description: 'Candidate picks one or more options',
    requiresOptions: true,
  },
  {
    id: 'short_text',
    name: 'Short text',
    description: 'Free-text answer',
    requiresOptions: false,
  },
  { id: 'number', name: 'Number', description: 'Numeric answer', requiresOptions: false },
];

const GATE_OPTIONS: ApplicationGateOption[] = [
  {
    id: 'block',
    name: 'Block application',
    description: 'Candidate cannot apply until this is answered as required',
  },
  { id: 'warn', name: 'Warn only', description: 'Candidate is warned but may continue' },
  { id: 'none', name: 'No gate', description: 'Answer is collected without gating' },
];

const FORMAT_OPTIONS: InterviewFormatOption[] = [
  { id: 'in_person', name: 'In person', requiresAddress: true },
  { id: 'virtual', name: 'Virtual', requiresAddress: false },
  { id: 'phone', name: 'Phone', requiresAddress: false },
  { id: 'hybrid', name: 'Hybrid', requiresAddress: true },
];

const VISIBILITY_OPTIONS: AddressVisibilityOption[] = [
  { id: 'public', name: 'Show to candidates', description: 'Address is visible on the job' },
  {
    id: 'organisation_only',
    name: 'After shortlisting',
    description: 'Address is shared only with shortlisted candidates',
  },
  { id: 'hidden', name: 'Hidden', description: 'Address is never shown to candidates' },
];

/**
 * Interview and walk-in windows must fall inside 07:00-22:00. A window outside
 * this range is rejected with the stable `OUTSIDE_INTERVIEW_WINDOW` code.
 */
const MIN_WINDOW_HOUR = '07:00';
const MAX_WINDOW_HOUR = '22:00';

const MAX_SCREENING_QUESTIONS = 20;
const MAX_INTERVIEW_WINDOWS = 10;

function emptyQuestion(index: number): ScreeningQuestionDraft {
  return {
    id: `q_${Date.now()}_${Math.random().toString(36).slice(2, 8)}`,
    key: `question_${index + 1}`,
    prompt: '',
    answerType: 'yes_no',
    optionsText: '',
    required: false,
    applicationGate: 'warn',
  };
}

function emptyWindow(): InterviewWindowDraft {
  return {
    id: `w_${Date.now()}_${Math.random().toString(36).slice(2, 8)}`,
    interviewType: 'in_person',
    interviewDate: '',
    windowStartTime: '10:00',
    windowEndTime: '12:00',
    addressText: '',
    instructions: '',
    addressVisibility: 'organisation_only',
  };
}

function parseOptions(optionsText: string): string[] {
  return optionsText
    .split(',')
    .map((option) => option.trim())
    .filter((option) => option.length > 0);
}

function mapStableError(error: unknown): StableError {
  const candidate = error as { errorCode?: string; errorMessage?: string } | null;
  switch (candidate?.errorCode) {
    case 'DUPLICATE_SCREENING_KEY':
      return {
        code: 'DUPLICATE_SCREENING_KEY',
        message: 'Each screening question needs a unique key.',
      };
    case 'OUTSIDE_INTERVIEW_WINDOW':
      return {
        code: 'OUTSIDE_INTERVIEW_WINDOW',
        message: 'Interview windows must be between 07:00 and 22:00.',
      };
    case 'INTERVIEW_WINDOW_UNAVAILABLE':
      return {
        code: 'INTERVIEW_WINDOW_UNAVAILABLE',
        message: 'That interview window is no longer available. Choose another window.',
      };
    case 'FORBIDDEN':
      return {
        code: 'FORBIDDEN',
        message: 'You are not allowed to change screening and interviews for this job.',
      };
    case 'VALIDATION_FAILED':
      return {
        code: 'VALIDATION_FAILED',
        message: candidate?.errorMessage ?? 'Please review the screening and interview details.',
      };
    default:
      return {
        code: 'SUBMIT_FAILED',
        message: 'Failed to save screening and interview details. Please try again.',
      };
  }
}

// ── Component ──────────────────────────────────────────────────────────────

@Component({
  selector: 'iw-build-screening-and-interview-wizard-step',
  standalone: true,
  imports: [FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-screening-and-interview-wizard-step.component.html',
  styleUrl: './build-screening-and-interview-wizard-step.component.scss',
})
export class BuildScreeningAndInterviewWizardStepComponent implements OnInit {
  /** Emitted once the screening and interview slice has been saved successfully. */
  @Output() readonly completed = new EventEmitter<ScreeningInterviewResult>();

  readonly vm = signal<ViewModel>({
    state: 'loading',
    currentStep: 'screening',
    steps: WIZARD_STEPS,
    answerTypes: [],
    gateOptions: [],
    formatOptions: [],
    visibilityOptions: [],
    questions: [],
    walkInEnabled: false,
    walkInDate: '',
    walkInStartTime: '10:00',
    walkInEndTime: '14:00',
    walkInAddress: '',
    walkInVisibility: 'organisation_only',
    windows: [],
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
    return steps.findIndex((step) => step.id === current);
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
    const step = this.vm().steps.find((item) => item.id === this.vm().currentStep);
    return step?.label ?? '';
  });

  readonly currentStep = computed(() => this.vm().currentStep);
  readonly steps = computed(() => this.vm().steps);
  readonly answerTypes = computed(() => this.vm().answerTypes);
  readonly gateOptions = computed(() => this.vm().gateOptions);
  readonly formatOptions = computed(() => this.vm().formatOptions);
  readonly visibilityOptions = computed(() => this.vm().visibilityOptions);
  readonly questions = computed(() => this.vm().questions);
  readonly windows = computed(() => this.vm().windows);
  readonly walkInEnabled = computed(() => this.vm().walkInEnabled);
  readonly walkInDate = computed(() => this.vm().walkInDate);
  readonly walkInStartTime = computed(() => this.vm().walkInStartTime);
  readonly walkInEndTime = computed(() => this.vm().walkInEndTime);
  readonly walkInAddress = computed(() => this.vm().walkInAddress);
  readonly walkInVisibility = computed(() => this.vm().walkInVisibility);
  readonly submitLoading = computed(() => this.vm().submitLoading);
  readonly errorCode = computed(() => this.vm().errorCode);
  readonly errorMessage = computed(() => this.vm().errorMessage);
  readonly validationErrorCode = computed(() => this.vm().validationErrorCode);
  readonly validationErrorMessage = computed(() => this.vm().validationErrorMessage);
  readonly lastResult = computed(() => this.vm().lastResult);

  readonly questionCount = computed(() => this.vm().questions.length);
  readonly windowCount = computed(() => this.vm().windows.length);
  readonly hasQuestions = computed(() => this.vm().questions.length > 0);
  readonly hasWindows = computed(() => this.vm().windows.length > 0);
  readonly canAddQuestion = computed(() => this.vm().questions.length < MAX_SCREENING_QUESTIONS);
  readonly canAddWindow = computed(() => this.vm().windows.length < MAX_INTERVIEW_WINDOWS);

  readonly totalWindowCount = computed(
    () => this.vm().windows.length + (this.vm().walkInEnabled ? 1 : 0),
  );

  /** Screening is optional; the step may be saved with no questions and no windows. */
  readonly canSubmit = computed(() => !this.vm().submitLoading);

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
        answerTypes: ANSWER_TYPE_OPTIONS,
        gateOptions: GATE_OPTIONS,
        formatOptions: FORMAT_OPTIONS,
        visibilityOptions: VISIBILITY_OPTIONS,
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
        errorMessage: 'Failed to load screening and interview options. Please try again.',
      }));
    }
  }

  // ── Screening questions ─────────────────────────────────────────────────

  onAddQuestion(): void {
    if (!this.canAddQuestion()) {
      return;
    }
    this.vm.update((v) => ({
      ...v,
      questions: [...v.questions, emptyQuestion(v.questions.length)],
      validationErrorCode: null,
      validationErrorMessage: null,
    }));
  }

  onRemoveQuestion(questionId: string): void {
    this.vm.update((v) => ({
      ...v,
      questions: v.questions.filter((question) => question.id !== questionId),
      validationErrorCode: null,
      validationErrorMessage: null,
    }));
  }

  onMoveQuestion(questionId: string, direction: -1 | 1): void {
    this.vm.update((v) => {
      const index = v.questions.findIndex((question) => question.id === questionId);
      const target = index + direction;
      if (index < 0 || target < 0 || target >= v.questions.length) {
        return v;
      }
      const questions = [...v.questions];
      const [moved] = questions.splice(index, 1);
      questions.splice(target, 0, moved);
      return { ...v, questions };
    });
  }

  onQuestionPromptChange(questionId: string, value: string): void {
    this.patchQuestion(questionId, { prompt: value });
  }

  onQuestionKeyChange(questionId: string, value: string): void {
    this.patchQuestion(questionId, { key: value });
  }

  onQuestionAnswerTypeChange(questionId: string, value: string): void {
    this.patchQuestion(questionId, { answerType: value as ScreeningAnswerType });
  }

  onQuestionOptionsChange(questionId: string, value: string): void {
    this.patchQuestion(questionId, { optionsText: value });
  }

  onQuestionRequiredChange(questionId: string, value: boolean): void {
    this.patchQuestion(questionId, { required: value });
  }

  onQuestionGateChange(questionId: string, value: string): void {
    this.patchQuestion(questionId, { applicationGate: value as ApplicationGateValue });
  }

  isQuestionIncomplete(question: ScreeningQuestionDraft): boolean {
    if (!question.prompt.trim() || !question.key.trim()) {
      return true;
    }
    return (
      this.requiresOptions(question.answerType) && parseOptions(question.optionsText).length < 2
    );
  }

  requiresOptions(answerType: ScreeningAnswerType): boolean {
    return this.vm().answerTypes.find((item) => item.id === answerType)?.requiresOptions ?? false;
  }

  private patchQuestion(questionId: string, patch: Partial<ScreeningQuestionDraft>): void {
    this.vm.update((v) => ({
      ...v,
      questions: v.questions.map((question) =>
        question.id === questionId ? { ...question, ...patch } : question,
      ),
      validationErrorCode: null,
      validationErrorMessage: null,
    }));
  }

  // ── Walk-in window ──────────────────────────────────────────────────────

  onWalkInToggle(enabled: boolean): void {
    this.vm.update((v) => ({
      ...v,
      walkInEnabled: enabled,
      validationErrorCode: null,
      validationErrorMessage: null,
    }));
  }

  onWalkInDateChange(value: string): void {
    this.vm.update((v) => ({ ...v, walkInDate: value }));
  }

  onWalkInStartChange(value: string): void {
    this.vm.update((v) => ({ ...v, walkInStartTime: value }));
  }

  onWalkInEndChange(value: string): void {
    this.vm.update((v) => ({ ...v, walkInEndTime: value }));
  }

  onWalkInAddressChange(value: string): void {
    this.vm.update((v) => ({ ...v, walkInAddress: value }));
  }

  onWalkInVisibilityChange(value: string): void {
    this.vm.update((v) => ({ ...v, walkInVisibility: value as AddressVisibilityValue }));
  }

  readonly walkInSummary = computed(() => {
    const v = this.vm();
    if (!v.walkInEnabled) {
      return 'No walk-in window';
    }
    return `Walk-in · ${v.walkInDate || 'date not set'} ${v.walkInStartTime}-${v.walkInEndTime}`;
  });

  // ── Interview windows ───────────────────────────────────────────────────

  onAddWindow(): void {
    if (!this.canAddWindow()) {
      return;
    }
    this.vm.update((v) => ({
      ...v,
      windows: [...v.windows, emptyWindow()],
      validationErrorCode: null,
      validationErrorMessage: null,
    }));
  }

  onRemoveWindow(windowId: string): void {
    this.vm.update((v) => ({
      ...v,
      windows: v.windows.filter((window) => window.id !== windowId),
      validationErrorCode: null,
      validationErrorMessage: null,
    }));
  }

  onWindowTypeChange(windowId: string, value: string): void {
    this.patchWindow(windowId, { interviewType: value as InterviewWindowFormat });
  }

  onWindowDateChange(windowId: string, value: string): void {
    this.patchWindow(windowId, { interviewDate: value });
  }

  onWindowStartChange(windowId: string, value: string): void {
    this.patchWindow(windowId, { windowStartTime: value });
  }

  onWindowEndChange(windowId: string, value: string): void {
    this.patchWindow(windowId, { windowEndTime: value });
  }

  onWindowAddressChange(windowId: string, value: string): void {
    this.patchWindow(windowId, { addressText: value });
  }

  onWindowInstructionsChange(windowId: string, value: string): void {
    this.patchWindow(windowId, { instructions: value });
  }

  onWindowVisibilityChange(windowId: string, value: string): void {
    this.patchWindow(windowId, { addressVisibility: value as AddressVisibilityValue });
  }

  formatRequiresAddress(format: InterviewWindowFormat): boolean {
    return this.vm().formatOptions.find((item) => item.id === format)?.requiresAddress ?? false;
  }

  private patchWindow(windowId: string, patch: Partial<InterviewWindowDraft>): void {
    this.vm.update((v) => ({
      ...v,
      windows: v.windows.map((window) =>
        window.id === windowId ? { ...window, ...patch } : window,
      ),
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

  onStepClick(stepId: ScreeningStepId): void {
    const idx = this.vm().steps.findIndex((step) => step.id === stepId);
    const currentIdx = this.currentStepIndex();
    if (idx >= 0 && idx <= currentIdx) {
      this.vm.update((v) => ({ ...v, currentStep: stepId }));
    }
  }

  // ── Validation ──────────────────────────────────────────────────────────

  private validate(): StableError | null {
    const v = this.vm();

    if (v.questions.length > MAX_SCREENING_QUESTIONS) {
      return {
        code: 'VALIDATION_FAILED',
        message: `A job may have at most ${MAX_SCREENING_QUESTIONS} screening questions`,
      };
    }
    if (v.windows.length > MAX_INTERVIEW_WINDOWS) {
      return {
        code: 'VALIDATION_FAILED',
        message: `A job may have at most ${MAX_INTERVIEW_WINDOWS} interview windows`,
      };
    }

    const seenKeys = new Set<string>();
    for (const question of v.questions) {
      if (!question.prompt.trim()) {
        return { code: 'VALIDATION_FAILED', message: 'Please provide a prompt for every question' };
      }
      const key = question.key.trim().toLowerCase();
      if (!key) {
        return { code: 'VALIDATION_FAILED', message: 'Please provide a key for every question' };
      }
      if (seenKeys.has(key)) {
        return {
          code: 'DUPLICATE_SCREENING_KEY',
          message: `Screening question key '${question.key.trim()}' is used more than once`,
        };
      }
      seenKeys.add(key);

      if (
        this.requiresOptions(question.answerType) &&
        parseOptions(question.optionsText).length < 2
      ) {
        return {
          code: 'VALIDATION_FAILED',
          message: 'Choice questions need at least two options',
        };
      }
    }

    if (v.walkInEnabled) {
      const walkInError = this.validateWindowTimes(
        v.walkInDate,
        v.walkInStartTime,
        v.walkInEndTime,
        'walk-in',
      );
      if (walkInError) {
        return walkInError;
      }
      if (!v.walkInAddress.trim()) {
        return {
          code: 'VALIDATION_FAILED',
          message: 'Please provide the walk-in address',
        };
      }
    }

    for (const window of v.windows) {
      const windowError = this.validateWindowTimes(
        window.interviewDate,
        window.windowStartTime,
        window.windowEndTime,
        'interview',
      );
      if (windowError) {
        return windowError;
      }
      if (this.formatRequiresAddress(window.interviewType) && !window.addressText.trim()) {
        return {
          code: 'VALIDATION_FAILED',
          message: 'In-person and hybrid interviews need an address',
        };
      }
    }

    return null;
  }

  private validateWindowTimes(
    interviewDate: string,
    startTime: string,
    endTime: string,
    kind: 'walk-in' | 'interview',
  ): StableError | null {
    if (!interviewDate) {
      return {
        code: 'VALIDATION_FAILED',
        message: `Please provide the ${kind} date`,
      };
    }
    if (!startTime || !endTime) {
      return {
        code: 'VALIDATION_FAILED',
        message: `Please provide the ${kind} window start and end time`,
      };
    }
    if (startTime >= endTime) {
      return {
        code: 'VALIDATION_FAILED',
        message: `The ${kind} window start time must be before the end time`,
      };
    }
    if (startTime < MIN_WINDOW_HOUR || endTime > MAX_WINDOW_HOUR) {
      return {
        code: 'OUTSIDE_INTERVIEW_WINDOW',
        message: `The ${kind} window must be between 07:00 and 22:00`,
      };
    }
    return null;
  }

  // ── Submission ──────────────────────────────────────────────────────────

  private buildResult(): ScreeningInterviewResult {
    const v = this.vm();
    const screeningQuestions: ScreeningQuestionPayload[] = v.questions.map((question, index) => ({
      key: question.key.trim(),
      prompt: question.prompt.trim(),
      answerType: question.answerType,
      options: parseOptions(question.optionsText),
      required: question.required,
      applicationGate: question.applicationGate,
      displayOrder: index,
    }));

    const interviewWindows: InterviewWindowPayload[] = [];
    if (v.walkInEnabled) {
      interviewWindows.push({
        interviewType: 'in_person',
        interviewDate: v.walkInDate,
        windowStartTime: v.walkInStartTime,
        windowEndTime: v.walkInEndTime,
        addressText: v.walkInAddress.trim(),
        instructions: '',
        addressVisibility: v.walkInVisibility,
        walkIn: true,
      });
    }
    for (const window of v.windows) {
      interviewWindows.push({
        interviewType: window.interviewType,
        interviewDate: window.interviewDate,
        windowStartTime: window.windowStartTime,
        windowEndTime: window.windowEndTime,
        addressText: window.addressText.trim(),
        instructions: window.instructions.trim(),
        addressVisibility: window.addressVisibility,
        walkIn: false,
      });
    }

    return {
      screeningQuestions,
      walkInEnabled: v.walkInEnabled,
      interviewWindows,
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
      await this.persistScreeningInterview(result);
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
  protected async persistScreeningInterview(_result: ScreeningInterviewResult): Promise<void> {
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
      currentStep: 'screening',
      questions: [],
      walkInEnabled: false,
      walkInDate: '',
      walkInStartTime: '10:00',
      walkInEndTime: '14:00',
      walkInAddress: '',
      walkInVisibility: 'organisation_only',
      windows: [],
      submitLoading: false,
      errorCode: null,
      errorMessage: null,
      validationErrorCode: null,
      validationErrorMessage: null,
      lastResult: null,
    }));
  }
}
