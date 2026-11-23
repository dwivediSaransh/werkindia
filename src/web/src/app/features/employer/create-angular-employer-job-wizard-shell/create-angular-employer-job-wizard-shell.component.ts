import {
  Component,
  ChangeDetectionStrategy,
  inject,
  signal,
  computed,
  OnInit,
  OnDestroy,
  ViewChild,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink, CanDeactivate } from '@angular/router';
import { Apollo, gql } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';
import { AuthSessionStore } from '../../../core/auth/auth-session.store';
import {
  BuildJobDescriptionPreviewAndSaveDraftStepComponent,
  JobDescriptionDraftInput,
  JobDescriptionPreviewResult,
  JobDraftSaveResult,
} from '../build-job-description-preview-and-save-draft-step/build-job-description-preview-and-save-draft-step.component';

// ── Types ──────────────────────────────────────────────────────────────────

type WizardState = 'loading' | 'draft-picker' | 'wizard' | 'submitting' | 'success' | 'error';
type StepId =
  | 'role'
  | 'vacancy'
  | 'requirements'
  | 'compensation'
  | 'schedule'
  | 'screening'
  | 'description'
  | 'preview';

interface WizardStep {
  id: StepId;
  label: string;
  order: number;
}

interface DraftRecord {
  draftId: string;
  title: string;
  currentStep: StepId;
  savedAt: string;
  isNew: boolean;
  input?: JobDescriptionDraftInput;
}

interface ViewModel {
  state: WizardState;
  currentStep: StepId;
  steps: WizardStep[];
  draftId: string | null;
  isDirty: boolean;
  errorCode: string | null;
  errorMessage: string | null;
  drafts: DraftRecord[];
  newDraftTitle: string;
  submitLoading: boolean;
  canSubmit: boolean;
  hasDrafts: boolean;
  selectedDraftId: string | null;
}

const WIZARD_STEPS: WizardStep[] = [
  { id: 'role', label: 'Role', order: 1 },
  { id: 'vacancy', label: 'Vacancy', order: 2 },
  { id: 'description', label: 'Description', order: 3 },
  { id: 'preview', label: 'Preview', order: 4 },
];

const DRAFT_STORAGE_KEY = 'indiaworks_job_draft_id';
const DRAFTS_LIST_KEY = 'indiaworks_job_drafts';
const DIRTY_FLAG_KEY = 'indiaworks_job_draft_dirty';

// ── Component ──────────────────────────────────────────────────────────────

@Component({
  selector: 'iw-create-angular-employer-job-wizard-shell',
  standalone: true,
  imports: [FormsModule, RouterLink, BuildJobDescriptionPreviewAndSaveDraftStepComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './create-angular-employer-job-wizard-shell.component.html',
  styleUrl: './create-angular-employer-job-wizard-shell.component.scss',
})
export class CreateAngularEmployerJobWizardShellComponent implements OnInit, OnDestroy {
  private readonly apollo = inject(Apollo);
  private readonly router = inject(Router);
  private readonly session = inject(AuthSessionStore);
  @ViewChild(BuildJobDescriptionPreviewAndSaveDraftStepComponent)
  descriptionStep?: BuildJobDescriptionPreviewAndSaveDraftStepComponent;
  readonly organisations = signal<Array<{ id: string; legalName: string }>>([]);
  readonly roles = signal<Array<{ id: number; canonicalName: string }>>([]);
  organisationId = '';
  roleId = 0;
  title = '';
  description = '';
  engagementMode = 'FullTime';
  vacancyCount = 1;

  readonly vm = signal<ViewModel>({
    state: 'loading',
    currentStep: 'role',
    steps: WIZARD_STEPS,
    draftId: null,
    isDirty: false,
    errorCode: null,
    errorMessage: null,
    drafts: [],
    newDraftTitle: '',
    submitLoading: false,
    canSubmit: false,
    hasDrafts: false,
    selectedDraftId: null,
  });

  // Template-bound computed signals
  readonly showLoading = computed(() => this.vm().state === 'loading');
  readonly showDraftPicker = computed(() => this.vm().state === 'draft-picker');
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
    return total > 1 ? Math.round((current / (total - 1)) * 100) : 100;
  });

  readonly currentStepLabel = computed(() => {
    const step = this.vm().steps.find((s) => s.id === this.vm().currentStep);
    return step?.label ?? '';
  });

  readonly hasDrafts = computed(() => this.vm().drafts.length > 0);
  readonly draftId = computed(() => this.vm().draftId);
  readonly errorMessage = computed(() => this.vm().errorMessage);
  readonly errorCode = computed(() => this.vm().errorCode);
  readonly submitLoading = computed(() => this.vm().submitLoading);
  readonly steps = computed(() => this.vm().steps);

  // ── Lifecycle ───────────────────────────────────────────────────────────

  ngOnInit(): void {
    this.loadDrafts();
    void this.loadReferences();
  }

  private async loadReferences(): Promise<void> {
    try {
      const result = await firstValueFrom(
        this.apollo.query<{
          myOrganisations: Array<{ id: string; legalName: string }>;
          roles: Array<{ id: number; canonicalName: string }>;
        }>({
          query: gql`
            query JobDraftReferences {
              myOrganisations {
                id
                legalName
              }
              roles(isActive: true) {
                id
                canonicalName
              }
            }
          `,
          fetchPolicy: 'network-only',
        }),
      );
      if (!result.data || result.error) throw new Error('REFERENCE_DATA_UNAVAILABLE');
      this.organisations.set(result.data.myOrganisations);
      this.roles.set(result.data.roles);
      const stored = JSON.parse(localStorage.getItem('indiaworks_session') ?? '{}');
      this.organisationId =
        this.organisations().find((org) => org.id === stored.organisationId)?.id ??
        this.organisations()[0]?.id ??
        '';
      if (!this.organisationId) await this.router.navigate(['/employer/organisation-setup']);
    } catch {
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        errorCode: 'REFERENCE_DATA_UNAVAILABLE',
        errorMessage: 'Unable to load your organisation and available roles. Please retry.',
      }));
    }
  }

  descriptionDraft(): JobDescriptionDraftInput {
    return {
      organisationId: this.organisationId,
      callerUserAccountId: this.session.userId() ?? '',
      jobPostingId: this.vm().draftId?.includes('-') ? this.vm().draftId : null,
      title: this.title,
      description: this.description,
      engagementMode: this.engagementMode,
      roleId: Number(this.roleId),
      vacancyCount: this.vacancyCount,
      specialisationId: null,
      workContextId: null,
      urgency: 'Normal',
      expiresAt: null,
      summary: [
        {
          id: 'role',
          label: 'Role',
          items: [
            this.roles().find((role) => role.id === Number(this.roleId))?.canonicalName ?? '',
          ],
        },
        { id: 'vacancy', label: 'Vacancies', items: [String(this.vacancyCount)] },
      ],
    };
  }

  onDescriptionChanged(result: JobDescriptionPreviewResult): void {
    this.title = result.title;
    this.description = result.description;
  }

  onDraftSaved(result: JobDraftSaveResult): void {
    localStorage.setItem(
      'indiaworks_session',
      JSON.stringify({ userId: this.session.userId(), organisationId: this.organisationId }),
    );
    const previousId = this.vm().draftId;
    this.title = result.title;
    this.vm.update((v) => ({
      ...v,
      state: 'success',
      draftId: result.jobPostingId,
      isDirty: false,
      submitLoading: false,
    }));
    this.saveDraftsList([
      ...this.vm().drafts.filter(
        (draft) => draft.draftId !== previousId && draft.draftId !== result.jobPostingId,
      ),
      {
        draftId: result.jobPostingId,
        title: result.title,
        currentStep: 'role',
        savedAt: new Date().toISOString(),
        isNew: false,
        input: { ...this.descriptionDraft(), jobPostingId: result.jobPostingId },
      },
    ]);
    this.persistDraftId();
    this.persistDirtyState();
  }

  ngOnDestroy(): void {
    // Persist dirty state before cleanup
    this.persistDirtyState();
  }

  // ── CanDeactivate guard ─────────────────────────────────────────────────

  canDeactivate(): boolean {
    if (this.vm().isDirty && this.vm().state === 'wizard') {
      return window.confirm(
        'You have unsaved changes. Are you sure you want to leave? Your draft will be preserved.',
      );
    }
    return true;
  }

  // ── Draft persistence ───────────────────────────────────────────────────

  private loadDrafts(): void {
    try {
      const stored = localStorage.getItem(DRAFTS_LIST_KEY);
      const drafts: DraftRecord[] = stored ? JSON.parse(stored) : [];
      const savedDraftId = localStorage.getItem(DRAFT_STORAGE_KEY);
      const isDirty = localStorage.getItem(DIRTY_FLAG_KEY) === 'true';

      this.vm.update((v) => ({
        ...v,
        drafts,
        draftId: savedDraftId,
        isDirty,
        hasDrafts: drafts.length > 0,
        state: drafts.length > 0 ? 'draft-picker' : 'wizard',
      }));
    } catch {
      this.vm.update((v) => ({ ...v, state: 'wizard', errorCode: null }));
    }
  }

  private persistDraftId(): void {
    const draftId = this.vm().draftId;
    if (draftId) {
      localStorage.setItem(DRAFT_STORAGE_KEY, draftId);
    } else {
      localStorage.removeItem(DRAFT_STORAGE_KEY);
    }
  }

  private persistDirtyState(): void {
    if (this.vm().isDirty) {
      localStorage.setItem(DIRTY_FLAG_KEY, 'true');
    } else {
      localStorage.removeItem(DIRTY_FLAG_KEY);
    }
  }

  private saveDraftsList(drafts: DraftRecord[]): void {
    localStorage.setItem(DRAFTS_LIST_KEY, JSON.stringify(drafts));
    this.vm.update((v) => ({ ...v, drafts, hasDrafts: drafts.length > 0 }));
  }

  // ── Draft actions ───────────────────────────────────────────────────────

  onCreateNewDraft(): void {
    const title = this.vm().newDraftTitle.trim() || `Job Draft ${new Date().toLocaleString()}`;
    const draftId = `draft_${Date.now()}_${Math.random().toString(36).slice(2, 8)}`;
    const now = new Date().toISOString();

    const drafts: DraftRecord[] = [
      ...this.vm().drafts,
      { draftId, title, currentStep: 'role', savedAt: now, isNew: true },
    ];

    this.saveDraftsList(drafts);
    this.startDraft(draftId, title);
  }

  onSelectDraft(draftId: string): void {
    const draft = this.vm().drafts.find((d) => d.draftId === draftId);
    if (!draft) return;

    this.vm.update((v) => ({
      ...v,
      selectedDraftId: draftId,
      currentStep: draft.currentStep,
      isDirty: false,
      errorCode: null,
      errorMessage: null,
    }));

    this.resumeDraft(draftId);
  }

  onResumeDraft(): void {
    const draftId = this.vm().selectedDraftId ?? this.vm().draftId;
    if (!draftId) return;
    this.resumeDraft(draftId);
  }

  onStartNewWizard(): void {
    this.title = '';
    this.description = '';
    this.roleId = 0;
    this.vacancyCount = 1;
    this.vm.update((v) => ({
      ...v,
      state: 'wizard',
      currentStep: 'role',
      draftId: null,
      isDirty: false,
      errorCode: null,
      errorMessage: null,
      selectedDraftId: null,
      newDraftTitle: '',
    }));
    localStorage.removeItem(DRAFT_STORAGE_KEY);
    localStorage.removeItem(DIRTY_FLAG_KEY);
  }

  // ── Step navigation ─────────────────────────────────────────────────────

  readonly validationMessage = signal<string | null>(null);

  onNextStep(): void {
    this.validationMessage.set(null);
    const roleStep = this.vm().currentStep === 'role';
    const vacancyStep = this.vm().currentStep === 'vacancy';
    if (
      (roleStep && (!this.organisationId || !this.title.trim() || Number(this.roleId) <= 0)) ||
      (vacancyStep &&
        (!Number.isInteger(this.vacancyCount) ||
          this.vacancyCount < 1 ||
          this.vacancyCount > 100000))
    ) {
      this.validationMessage.set(
        roleStep
          ? 'Choose an organisation and role, and enter a job title.'
          : 'Enter a whole number of vacancies between 1 and 100,000.',
      );
      return;
    }
    const idx = this.currentStepIndex();
    if (idx < this.vm().steps.length - 1) {
      const nextStep = this.vm().steps[idx + 1];
      this.vm.update((v) => ({ ...v, currentStep: nextStep.id, isDirty: true }));
      this.persistDraftState();
    }
  }

  onFieldChanged(): void {
    this.vm.update((v) => ({ ...v, isDirty: true }));
  }
  onDescriptionStepChanged(step: 'description' | 'preview'): void {
    this.vm.update((v) => ({ ...v, currentStep: step, isDirty: true }));
  }

  onBackStep(): void {
    this.validationMessage.set(null);
    if (this.vm().currentStep === 'preview') {
      this.descriptionStep?.onBackToDescription();
      return;
    }
    const idx = this.currentStepIndex();
    if (idx > 0) {
      const prevStep = this.vm().steps[idx - 1];
      this.vm.update((v) => ({ ...v, currentStep: prevStep.id, isDirty: true }));
      this.persistDraftState();
    }
  }

  onStepClick(stepId: StepId): void {
    this.validationMessage.set(null);
    if (stepId === 'description' && this.vm().currentStep === 'preview') {
      this.descriptionStep?.onBackToDescription();
      return;
    }
    const idx = this.vm().steps.findIndex((s) => s.id === stepId);
    const currentIdx = this.currentStepIndex();
    if (idx >= 0 && idx <= currentIdx) {
      this.vm.update((v) => ({ ...v, currentStep: stepId, isDirty: true }));
      this.persistDraftState();
    }
  }

  // ── Submit ──────────────────────────────────────────────────────────────

  async onSubmitDraft(): Promise<void> {
    if (this.vm().submitLoading) return;

    this.vm.update((v) => ({ ...v, submitLoading: true, errorCode: null }));

    try {
      if (!this.descriptionStep) throw new Error('Description is required before saving.');
      await this.descriptionStep.onSaveDraft();
    } catch (err) {
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        submitLoading: false,
        errorCode: 'SUBMIT_FAILED',
        errorMessage: 'Failed to submit draft. Please try again.',
      }));
    } finally {
      this.vm.update((v) => ({ ...v, submitLoading: false }));
    }
  }

  onRetryFromError(): void {
    if (this.vm().state === 'error') {
      if (this.vm().errorCode === 'REFERENCE_DATA_UNAVAILABLE') void this.loadReferences();
      this.vm.update((v) => ({
        ...v,
        state: 'wizard',
        errorCode: null,
        errorMessage: null,
      }));
    }
  }

  onDismissSuccess(): void {
    this.vm.update((v) => ({
      ...v,
      state: 'draft-picker',
      draftId: null,
      isDirty: false,
      errorCode: null,
      errorMessage: null,
      selectedDraftId: null,
    }));
    localStorage.removeItem(DRAFT_STORAGE_KEY);
    localStorage.removeItem(DIRTY_FLAG_KEY);
  }

  // ── Private helpers ─────────────────────────────────────────────────────

  private startDraft(draftId: string, title: string): void {
    this.vm.update((v) => ({
      ...v,
      state: 'wizard',
      draftId,
      currentStep: 'role',
      isDirty: false,
      errorCode: null,
      errorMessage: null,
      newDraftTitle: '',
    }));
    this.persistDraftId();
    localStorage.removeItem(DIRTY_FLAG_KEY);
  }

  private resumeDraft(draftId: string): void {
    const input = this.vm().drafts.find((draft) => draft.draftId === draftId)?.input;
    if (input) {
      this.organisationId = input.organisationId;
      this.title = input.title;
      this.description = input.description;
      this.roleId = input.roleId;
      this.engagementMode = input.engagementMode;
      this.vacancyCount = input.vacancyCount ?? 1;
    }
    this.vm.update((v) => ({
      ...v,
      state: 'wizard',
      draftId,
      isDirty: false,
      errorCode: null,
      errorMessage: null,
    }));
    this.persistDraftId();
    localStorage.removeItem(DIRTY_FLAG_KEY);
  }

  private persistDraftState(): void {
    const currentStep = this.vm().currentStep;
    const drafts = this.vm().drafts.map((d) =>
      d.draftId === this.vm().draftId ? { ...d, currentStep } : d,
    );
    if (this.vm().draftId) {
      this.saveDraftsList(drafts);
    }
    this.persistDirtyState();
  }

  // ── Unsaved-change protection ───────────────────────────────────────────

  private readonly beforeUnloadHandler = (e: BeforeUnloadEvent): string | null => {
    if (this.vm().isDirty && this.vm().state === 'wizard') {
      e.preventDefault();
      e.returnValue = 'You have unsaved changes.';
      return 'You have unsaved changes.';
    }
    return null;
  };
}
