import {
  Component,
  ChangeDetectionStrategy,
  EventEmitter,
  Input,
  Output,
  OnInit,
  inject,
  signal,
  computed,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Apollo } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';
import {
  CreateJobDraftInput,
  CreateJobDraftDocument,
  CreateJobDraftMutation,
  JobDraftLocationInput,
  UpdateJobDraftInput,
  UpdateJobDraftDocument,
} from '../../../core/graphql/generated/graphql';

// ── Types ──────────────────────────────────────────────────────────────────

type JobDraftPayload = CreateJobDraftMutation['createJobDraft'];

const MISSING_DRAFT_PAYLOAD: JobDraftPayload = {
  isSuccess: false,
  jobPostingId: null,
  title: null,
  status: null,
  organisationId: null,
  errorCode: 'SUBMIT_FAILED',
  errorMessage: null,
  errorField: null,
};

export type JobDescriptionState = 'loading' | 'wizard' | 'submitting' | 'success' | 'error';

export type DescriptionStepId = 'description' | 'preview';

export type SummarySectionId =
  'role' | 'vacancy' | 'requirements' | 'compensation' | 'schedule' | 'screening';

export interface StructuredSummarySection {
  id: SummarySectionId;
  label: string;
  /** Pre-formatted `Label: value` lines owned by the upstream wizard steps. */
  items: string[];
}

export interface DescriptionStep {
  id: DescriptionStepId;
  label: string;
  order: number;
}

/**
 * Slice supplied by the IW8-098 shell: the structured summary sections produced by
 * the IW8-099..IW8-105 steps plus the identifiers needed by the existing
 * createJobDraft / updateJobDraft mutations.
 */
export interface JobDescriptionDraftInput {
  organisationId: string;
  callerUserAccountId: string;
  /** Existing draft to patch; `null` means a new posting is created. */
  jobPostingId: string | null;
  title: string;
  description: string;
  engagementMode: string;
  roleId: number;
  specialisationId: number | null;
  workContextId: number | null;
  vacancyCount: number | null;
  urgency: string | null;
  expiresAt: string | null;
  locations?: JobDraftLocationInput[] | null;
  summary: StructuredSummarySection[];
}

/** Public contract emitted once the draft has been persisted. */
export interface JobDraftSaveResult {
  jobPostingId: string;
  title: string;
  status: string;
  isNew: boolean;
}

export interface JobDescriptionPreviewResult {
  title: string;
  description: string;
  summary: StructuredSummarySection[];
  saved: JobDraftSaveResult | null;
}

interface StableError {
  code: string;
  message: string;
}

interface ViewModel {
  state: JobDescriptionState;
  currentStep: DescriptionStepId;
  steps: DescriptionStep[];
  title: string;
  description: string;
  summary: StructuredSummarySection[];
  jobPostingId: string | null;
  submitLoading: boolean;
  errorCode: string | null;
  errorMessage: string | null;
  validationErrorCode: string | null;
  validationErrorMessage: string | null;
  lastResult: JobDescriptionPreviewResult | null;
}

// ── Reference data ─────────────────────────────────────────────────────────

const WIZARD_STEPS: DescriptionStep[] = [
  { id: 'description', label: 'Description', order: 1 },
  { id: 'preview', label: 'Preview & Save', order: 2 },
];

/** Backend contract: CreateJobDraftRequest documents Title as max 250 chars. */
const MAX_TITLE_LENGTH = 250;
const MAX_DESCRIPTION_LENGTH = 8000;

const EMPTY_DRAFT: JobDescriptionDraftInput = {
  organisationId: '',
  callerUserAccountId: '',
  jobPostingId: null,
  title: '',
  description: '',
  engagementMode: 'FullTime',
  roleId: 0,
  specialisationId: null,
  workContextId: null,
  vacancyCount: null,
  urgency: null,
  expiresAt: null,
  summary: [],
};

/**
 * Maps the stable machine-readable codes returned by the E05 draft mutations
 * (src/backend/IndiaWorks.Application/Features/E05/Implement/*ErrorCodes.cs) and by
 * Hot Chocolate to an actionable UI state. Never branches on English messages.
 */
function mapStableError(error: unknown): StableError {
  const candidate = error as {
    errorCode?: string;
    errorMessage?: string;
    graphQLErrors?: Array<{ extensions?: { code?: string } }>;
    errors?: Array<{ extensions?: { code?: string } }>;
  } | null;

  const code =
    candidate?.errorCode ??
    candidate?.graphQLErrors?.[0]?.extensions?.code ??
    candidate?.errors?.[0]?.extensions?.code;

  switch (code) {
    case 'VALIDATION_FAILED':
      return {
        code: 'VALIDATION_FAILED',
        message: candidate?.errorMessage ?? 'Please review the job details before saving.',
      };
    case 'MEMBERSHIP_REQUIRED':
      return {
        code: 'MEMBERSHIP_REQUIRED',
        message: 'You are not an active member of this organisation.',
      };
    case 'ROLE_NOT_ALLOWED':
    case 'FORBIDDEN':
      return {
        code: code,
        message: 'You are not allowed to manage jobs for this organisation.',
      };
    case 'ORGANISATION_NOT_FOUND':
      return { code: 'ORGANISATION_NOT_FOUND', message: 'That organisation could not be found.' };
    case 'JOB_POSTING_NOT_FOUND':
      return { code: 'JOB_POSTING_NOT_FOUND', message: 'That job draft no longer exists.' };
    case 'JOB_POSTING_NOT_EDITABLE':
      return {
        code: 'JOB_POSTING_NOT_EDITABLE',
        message: 'This job draft can no longer be edited.',
      };
    case 'ROLE_NOT_FOUND':
    case 'SPECIALISATION_NOT_FOUND':
    case 'WORK_CONTEXT_NOT_FOUND':
      return {
        code: code,
        message: 'The selected role is no longer available in the taxonomy.',
      };
    default:
      return {
        code: 'SUBMIT_FAILED',
        message: 'Failed to save the job draft. Please try again.',
      };
  }
}

/** Maps a non-success mutation payload to the same stable error surface. */
function payloadToError(payload: JobDraftPayload): StableError {
  return mapStableError({
    errorCode: payload.errorCode ?? undefined,
    errorMessage: payload.errorMessage ?? undefined,
  });
}

// ── Component ──────────────────────────────────────────────────────────────

@Component({
  selector: 'iw-build-job-description-preview-and-save-draft-step',
  standalone: true,
  imports: [FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-job-description-preview-and-save-draft-step.component.html',
  styleUrl: './build-job-description-preview-and-save-draft-step.component.scss',
})
export class BuildJobDescriptionPreviewAndSaveDraftStepComponent implements OnInit {
  private readonly apollo = inject(Apollo);

  /**
   * Slice handed down by the wizard shell (IW8-098) carrying the structured summary
   * produced by the earlier steps plus the identifiers the draft mutations need.
   */
  @Input() draft: JobDescriptionDraftInput | null = null;

  /** Emitted once the draft has been saved through create/update. */
  @Input() embedded = false;
  @Output() readonly stepChanged = new EventEmitter<'description' | 'preview'>();
  @Output() readonly saved = new EventEmitter<JobDraftSaveResult>();

  /** Emitted whenever the previewed description changes, for the shell's draft state. */
  @Output() readonly previewChanged = new EventEmitter<JobDescriptionPreviewResult>();

  readonly vm = signal<ViewModel>({
    state: 'loading',
    currentStep: 'description',
    steps: WIZARD_STEPS,
    title: '',
    description: '',
    summary: [],
    jobPostingId: null,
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

  readonly steps = computed(() => this.vm().steps);
  readonly currentStep = computed(() => this.vm().currentStep);
  readonly title = computed(() => this.vm().title);
  readonly description = computed(() => this.vm().description);
  readonly summary = computed(() => this.vm().summary);
  readonly submitLoading = computed(() => this.vm().submitLoading);
  readonly errorCode = computed(() => this.vm().errorCode);
  readonly errorMessage = computed(() => this.vm().errorMessage);
  readonly validationErrorCode = computed(() => this.vm().validationErrorCode);
  readonly validationErrorMessage = computed(() => this.vm().validationErrorMessage);
  readonly lastResult = computed(() => this.vm().lastResult);
  readonly jobPostingId = computed(() => this.vm().jobPostingId);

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

  readonly hasSummary = computed(() => this.vm().summary.length > 0);
  readonly summarySectionCount = computed(() => this.vm().summary.length);
  readonly isExistingDraft = computed(() => !!this.vm().jobPostingId);
  readonly saveActionLabel = computed(() =>
    this.isExistingDraft() ? 'Update Draft' : 'Save Draft',
  );

  readonly titleLength = computed(() => this.vm().title.trim().length);
  readonly descriptionLength = computed(() => this.vm().description.trim().length);

  /** Free-text description can be seeded from the structured summary. */
  readonly descriptionSuggestion = computed(() => {
    const v = this.vm();
    const parts = [v.title.trim()].filter((part) => part.length > 0);
    for (const section of v.summary) {
      if (section.items.length === 0) {
        continue;
      }
      parts.push(`${section.label}\n${section.items.map((item) => `- ${item}`).join('\n')}`);
    }
    return parts.join('\n\n');
  });

  readonly canSuggestDescription = computed(
    () =>
      this.hasSummary() &&
      this.descriptionSuggestion().trim().length > 0 &&
      !this.vm().submitLoading,
  );

  readonly canSubmit = computed(
    () => this.vm().title.trim().length > 0 && this.vm().description.trim().length > 0,
  );

  // ── Lifecycle ───────────────────────────────────────────────────────────

  ngOnInit(): void {
    this.loadDraftSlice();
  }

  private loadDraftSlice(): void {
    this.vm.update((v) => ({ ...v, state: 'loading' }));

    try {
      const draft = this.draft ?? EMPTY_DRAFT;
      this.vm.update((v) => ({
        ...v,
        state: 'wizard',
        currentStep: 'description',
        title: draft.title ?? '',
        description: draft.description ?? '',
        summary: draft.summary ?? [],
        jobPostingId: draft.jobPostingId,
        submitLoading: false,
        errorCode: null,
        errorMessage: null,
        validationErrorCode: null,
        validationErrorMessage: null,
        lastResult: null,
      }));
    } catch {
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        errorCode: 'LOAD_FAILED',
        errorMessage: 'Failed to load the job summary. Please try again.',
      }));
    }
  }

  // ── Description editing ─────────────────────────────────────────────────

  onTitleChange(value: string): void {
    this.vm.update((v) => ({
      ...v,
      title: value,
      validationErrorCode: null,
      validationErrorMessage: null,
    }));
  }

  onDescriptionChange(value: string): void {
    this.vm.update((v) => ({
      ...v,
      description: value,
      validationErrorCode: null,
      validationErrorMessage: null,
    }));
  }

  /** Seeds the free-text description from the structured summary. */
  onSuggestDescription(): void {
    const suggestion = this.descriptionSuggestion();
    if (!suggestion.trim()) {
      return;
    }
    this.vm.update((v) => ({
      ...v,
      description: suggestion,
      validationErrorCode: null,
      validationErrorMessage: null,
    }));
  }

  // ── Step navigation ─────────────────────────────────────────────────────

  onGoToPreview(): void {
    if (this.vm().submitLoading) {
      return;
    }
    const validationError = this.validate();
    if (validationError) {
      this.setValidationError(validationError);
      return;
    }
    this.vm.update((v) => ({ ...v, currentStep: 'preview' }));
    this.stepChanged.emit('preview');
    this.emitPreview();
  }

  onBackToDescription(): void {
    if (this.vm().submitLoading) {
      return;
    }
    this.vm.update((v) => ({ ...v, currentStep: 'description' }));
    this.stepChanged.emit('description');
  }

  onStepClick(stepId: DescriptionStepId): void {
    const idx = this.vm().steps.findIndex((step) => step.id === stepId);
    const currentIdx = this.currentStepIndex();
    if (idx >= 0 && idx <= currentIdx) {
      this.vm.update((v) => ({ ...v, currentStep: stepId }));
    }
  }

  private emitPreview(): void {
    const v = this.vm();
    this.previewChanged.emit({
      title: v.title.trim(),
      description: v.description.trim(),
      summary: v.summary,
      saved: v.lastResult?.saved ?? null,
    });
  }

  // ── Validation ──────────────────────────────────────────────────────────

  private validate(): StableError | null {
    const v = this.vm();
    const draft = this.draft ?? EMPTY_DRAFT;

    if (!draft.organisationId) {
      return { code: 'VALIDATION_FAILED', message: 'An organisation is required to save a job.' };
    }
    if (!draft.callerUserAccountId) {
      return { code: 'VALIDATION_FAILED', message: 'Please sign in again to save this job.' };
    }
    if (!draft.roleId || draft.roleId <= 0) {
      return {
        code: 'VALIDATION_FAILED',
        message: 'Select a role in the Role step before saving the job.',
      };
    }
    if (!v.title.trim()) {
      return { code: 'VALIDATION_FAILED', message: 'Please provide a job title.' };
    }
    if (v.title.trim().length > MAX_TITLE_LENGTH) {
      return {
        code: 'VALIDATION_FAILED',
        message: `The job title must be ${MAX_TITLE_LENGTH} characters or fewer.`,
      };
    }
    if (!v.description.trim()) {
      return { code: 'VALIDATION_FAILED', message: 'Please provide a job description.' };
    }
    if (v.description.trim().length > MAX_DESCRIPTION_LENGTH) {
      return {
        code: 'VALIDATION_FAILED',
        message: `The job description must be ${MAX_DESCRIPTION_LENGTH} characters or fewer.`,
      };
    }
    return null;
  }

  private setValidationError(error: StableError): void {
    this.vm.update((v) => ({
      ...v,
      validationErrorCode: error.code,
      validationErrorMessage: error.message,
      errorCode: null,
      errorMessage: null,
    }));
  }

  // ── Save ────────────────────────────────────────────────────────────────

  private buildCreateInput(): CreateJobDraftInput {
    const draft = this.draft ?? EMPTY_DRAFT;
    const v = this.vm();
    return {
      organisationId: draft.organisationId,
      callerUserAccountId: draft.callerUserAccountId,
      title: v.title.trim(),
      description: v.description.trim(),
      engagementMode: draft.engagementMode,
      roleId: draft.roleId,
      specialisationId: draft.specialisationId,
      workContextId: draft.workContextId,
      vacancyCount: draft.vacancyCount,
      urgency: draft.urgency,
      expiresAt: draft.expiresAt,
      locations: draft.locations,
    };
  }

  private buildUpdateInput(): UpdateJobDraftInput {
    const draft = this.draft ?? EMPTY_DRAFT;
    const v = this.vm();
    return {
      jobPostingId: v.jobPostingId ?? '',
      organisationId: draft.organisationId,
      callerUserAccountId: draft.callerUserAccountId,
      title: v.title.trim(),
      description: v.description.trim(),
      engagementMode: draft.engagementMode,
      roleId: draft.roleId,
      specialisationId: draft.specialisationId,
      workContextId: draft.workContextId,
      vacancyCount: draft.vacancyCount,
      urgency: draft.urgency,
      expiresAt: draft.expiresAt,
      locations: draft.locations,
    };
  }

  /**
   * Persists the draft through the existing E05 mutations: createJobDraft for a new
   * posting, updateJobDraft when the shell supplied an existing draft id. There is no
   * separate save operation for this step.
   */
  protected async persistDraft(): Promise<JobDraftPayload> {
    const v = this.vm();

    if (v.jobPostingId) {
      const { data, error } = await firstValueFrom(
        this.apollo.mutate({
          mutation: UpdateJobDraftDocument,
          variables: { input: this.buildUpdateInput() },
          fetchPolicy: 'network-only',
        }),
      );
      if (error) {
        throw error;
      }
      return data?.updateJobDraft ?? MISSING_DRAFT_PAYLOAD;
    }

    const { data, error } = await firstValueFrom(
      this.apollo.mutate({
        mutation: CreateJobDraftDocument,
        variables: { input: this.buildCreateInput() },
        fetchPolicy: 'network-only',
      }),
    );
    if (error) {
      throw error;
    }
    return data?.createJobDraft ?? MISSING_DRAFT_PAYLOAD;
  }

  async onSaveDraft(): Promise<void> {
    if (this.vm().submitLoading) {
      return;
    }

    const validationError = this.validate();
    if (validationError) {
      this.setValidationError(validationError);
      return;
    }

    const isNew = !this.vm().jobPostingId;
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
      const payload = await this.persistDraft();

      if (!payload.isSuccess) {
        const mapped = payloadToError(payload);
        this.vm.update((v) => ({
          ...v,
          state: 'error',
          submitLoading: false,
          errorCode: mapped.code,
          errorMessage: mapped.message,
        }));
        return;
      }

      const v = this.vm();
      const result: JobDraftSaveResult = {
        jobPostingId: payload.jobPostingId ?? v.jobPostingId ?? '',
        title: payload.title ?? v.title.trim(),
        status: payload.status ?? 'Draft',
        isNew,
      };

      this.vm.update((state) => ({
        ...state,
        state: 'success',
        submitLoading: false,
        jobPostingId: result.jobPostingId,
        lastResult: {
          title: v.title.trim(),
          description: v.description.trim(),
          summary: v.summary,
          saved: result,
        },
        errorCode: null,
        errorMessage: null,
      }));

      this.saved.emit(result);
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

  onRetryFromError(): void {
    if (this.vm().state !== 'error') {
      return;
    }
    this.vm.update((v) => ({
      ...v,
      state: 'wizard',
      submitLoading: false,
      errorCode: null,
      errorMessage: null,
    }));
  }

  onReset(): void {
    this.loadDraftSlice();
    this.vm.update((v) => ({ ...v, description: '' }));
  }
}
