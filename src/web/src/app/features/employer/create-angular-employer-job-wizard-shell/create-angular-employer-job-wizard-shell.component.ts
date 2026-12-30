import {
  Component,
  ChangeDetectionStrategy,
  inject,
  signal,
  computed,
  OnInit,
  PLATFORM_ID,
  ViewChild,
} from '@angular/core';
import { DOCUMENT, isPlatformBrowser } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Apollo, gql } from 'apollo-angular';
import { CombinedGraphQLErrors } from '@apollo/client/errors';
import { firstValueFrom } from 'rxjs';
import { AuthSessionStore } from '../../../core/auth/auth-session.store';
import {
  JobDraftRoleOptionsDocument,
  JobDraftRoleOptionsQuery,
  JobDraftRoleSuggestionsDocument,
  SearchJobDraftRolesDocument,
  SearchJobDraftRolesQuery,
} from '../../../core/graphql/generated/graphql';
import {
  BuildJobDescriptionPreviewAndSaveDraftStepComponent,
  JobDescriptionDraftInput,
  JobDescriptionPreviewResult,
  JobDraftSaveResult,
} from '../build-job-description-preview-and-save-draft-step/build-job-description-preview-and-save-draft-step.component';
import {
  BuildVacancyUrgencyAndJobLocationWizardStepComponent,
  DraftUrgency,
  DraftWorkLocation,
  isValidHiringRadius,
} from '../build-vacancy-urgency-and-job-location-wizard-step/build-vacancy-urgency-and-job-location-wizard-step.component';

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
  ownerId?: string;
  organisationId?: string;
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
type DraftRole = SearchJobDraftRolesQuery['roles'][number];
type RoleSuggestions =
  | { status: 'idle' | 'loading' | 'empty' }
  | { status: 'ready'; skills: string[] }
  | { status: 'error'; message: string };

const SAVED_LOCATIONS = gql`
  query ResumeDraftLocations($jobPostingId: UUID!, $organisationId: UUID!) {
    jobPublicationDetails(jobPostingId: $jobPostingId, organisationId: $organisationId) {
      locations {
        geographyId
        name
        candidateRadiusKm
      }
    }
  }
`;

// ── Component ──────────────────────────────────────────────────────────────

@Component({
  selector: 'iw-create-angular-employer-job-wizard-shell',
  standalone: true,
  imports: [
    FormsModule,
    RouterLink,
    BuildJobDescriptionPreviewAndSaveDraftStepComponent,
    BuildVacancyUrgencyAndJobLocationWizardStepComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './create-angular-employer-job-wizard-shell.component.html',
  styleUrl: './create-angular-employer-job-wizard-shell.component.scss',
  host: { '(window:beforeunload)': 'onBeforeUnload($event)' },
})
export class CreateAngularEmployerJobWizardShellComponent implements OnInit {
  private readonly apollo = inject(Apollo);
  private readonly router = inject(Router);
  private readonly session = inject(AuthSessionStore);
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID))
    ? inject(DOCUMENT).defaultView
    : null;

  private get storage(): Storage | null {
    try {
      return this.browser?.localStorage ?? null;
    } catch {
      return null;
    }
  }
  @ViewChild(BuildJobDescriptionPreviewAndSaveDraftStepComponent)
  descriptionStep?: BuildJobDescriptionPreviewAndSaveDraftStepComponent;
  readonly organisations = signal<Array<{ id: string; legalName: string }>>([]);
  readonly roles = signal<DraftRole[]>([]);
  readonly roleSearchResults = signal<DraftRole[] | null>(null);
  readonly roleSearchLoading = signal(false);
  readonly roleSearchError = signal(false);
  roleSearch = '';
  private roleSearchRequest = 0;
  readonly roleOptions = signal<JobDraftRoleOptionsQuery | null>(null);
  readonly roleOptionsLoading = signal(false);
  readonly roleOptionsError = signal(false);
  private roleOptionsRequest = 0;
  readonly roleSuggestions = signal<RoleSuggestions>({ status: 'idle' });
  readonly appliedSuggestion = signal<string | null>(null);
  private roleSuggestionsRequest = 0;
  organisationId = '';
  roleId = 0;
  specialisationId: number | null = null;
  workContextId: number | null = null;
  title = '';
  description = '';
  engagementMode = 'FullTime';
  vacancyCount = 1;
  urgency: DraftUrgency = 'Normal';
  readonly locations = signal<DraftWorkLocation[] | null>(null);
  readonly locationsLoading = signal(false);
  readonly locationsError = signal(false);
  private locationRequest = 0;
  private locationsEdited = false;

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
  readonly savedDraftId = computed(() => {
    const id = this.vm().draftId;
    return id?.includes('-') ? id : null;
  });
  readonly errorMessage = computed(() => this.vm().errorMessage);
  readonly errorCode = computed(() => this.vm().errorCode);
  readonly submitLoading = computed(() => this.vm().submitLoading);
  readonly steps = computed(() => this.vm().steps);

  // ── Lifecycle ───────────────────────────────────────────────────────────

  ngOnInit(): void {
    void this.loadReferences();
  }

  private async loadReferences(): Promise<void> {
    this.vm.update((v) => ({ ...v, state: 'loading', errorCode: null, errorMessage: null }));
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
      const preferredOrganisation = this.readStored<{ organisationId?: string }>(
        'indiaworks_session',
      )?.organisationId;
      this.organisationId =
        this.organisations().find((org) => org.id === preferredOrganisation)?.id ??
        this.organisations()[0]?.id ??
        '';
      if (!this.organisationId) {
        await this.router.navigate(['/employer/organisation-setup']);
        return;
      }
      this.loadDrafts();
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
      jobPostingId: this.savedDraftId(),
      title: this.title,
      description: this.description,
      engagementMode: this.engagementMode,
      roleId: Number(this.roleId),
      vacancyCount: this.vacancyCount,
      specialisationId: this.specialisationId,
      workContextId: this.workContextId,
      urgency: this.urgency,
      expiresAt: null,
      locations: this.locationsEdited
        ? this.locations()?.map(({ geographyId, candidateRadiusKm }) => ({
            geographyId,
            candidateRadiusKm,
          }))
        : undefined,
      summary: [
        {
          id: 'role',
          label: 'Role',
          items: [
            this.roles().find((role) => role.id === Number(this.roleId))?.canonicalName ?? '',
            this.roleOptions()?.specialisations.find((item) => item.id === this.specialisationId)
              ?.name,
            this.roleOptions()?.workContexts.find((item) => item.id === this.workContextId)?.name,
          ].filter((item): item is string => !!item),
        },
        {
          id: 'vacancy',
          label: 'Vacancy and locations',
          items: [
            'Vacancies: ' + this.vacancyCount,
            'Urgency: ' + this.urgency,
            ...(this.locations() ?? []).map(
              (location) =>
                location.name +
                (location.candidateRadiusKm === null
                  ? ''
                  : ' · ' + location.candidateRadiusKm + ' km'),
            ),
          ],
        },
      ],
    };
  }

  onDescriptionChanged(result: JobDescriptionPreviewResult): void {
    this.title = result.title;
    this.description = result.description;
  }

  onDraftSaved(result: JobDraftSaveResult): void {
    this.writeStored(
      'indiaworks_session',
      JSON.stringify({ userId: this.session.userId(), organisationId: this.organisationId }),
    );
    const previousId = this.vm().draftId;
    this.locationsEdited = false;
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
  }

  // ── CanDeactivate guard ─────────────────────────────────────────────────

  canDeactivate(): boolean {
    if (!this.session.isAuthenticated()) return true;
    if (this.isSaving()) return false;
    return (
      !this.hasUnsavedChanges() ||
      this.browser?.confirm('Leave this draft and discard changes made since the last save?') ===
        true
    );
  }

  private isSaving(): boolean {
    return this.submitLoading() || this.descriptionStep?.submitLoading?.() === true;
  }

  private hasUnsavedChanges(): boolean {
    const descriptionStep = this.descriptionStep;
    return (
      this.vm().isDirty ||
      (this.showWizard() &&
        descriptionStep?.showForm?.() === true &&
        (descriptionStep.title() !== this.title ||
          descriptionStep.description() !== this.description))
    );
  }

  // ── Draft persistence ───────────────────────────────────────────────────

  private loadDrafts(): void {
    try {
      const drafts = this.readStoredDrafts().filter((draft) => this.canResume(draft));
      const savedDraftId = this.storage?.getItem(DRAFT_STORAGE_KEY) ?? null;

      this.vm.update((v) => ({
        ...v,
        drafts,
        draftId: drafts.some((draft) => draft.draftId === savedDraftId) ? savedDraftId : null,
        isDirty: false,
        hasDrafts: drafts.length > 0,
        state: drafts.length > 0 ? 'draft-picker' : 'wizard',
      }));
    } catch {
      this.vm.update((v) => ({ ...v, state: 'wizard', errorCode: null }));
    }
  }

  private persistDraftId(): void {
    this.writeStored(DRAFT_STORAGE_KEY, this.vm().draftId);
  }

  private saveDraftsList(drafts: DraftRecord[]): void {
    const unavailable = this.readStoredDrafts().filter((draft) => !this.canResume(draft));
    this.writeStored(DRAFTS_LIST_KEY, JSON.stringify([...unavailable, ...drafts]));
    this.vm.update((v) => ({ ...v, drafts, hasDrafts: drafts.length > 0 }));
  }

  private readStored<T>(key: string): T | undefined {
    try {
      const stored = this.storage?.getItem(key);
      if (!stored) return undefined;
      return JSON.parse(stored) as T;
    } catch {
      return undefined;
    }
  }

  private writeStored(key: string, value: string | null): void {
    try {
      if (value === null) this.storage?.removeItem(key);
      else this.storage?.setItem(key, value);
    } catch {
      // A browser cache failure does not invalidate a server-saved draft.
    }
  }

  private readStoredDrafts(): DraftRecord[] {
    const stored = this.readStored<DraftRecord[]>(DRAFTS_LIST_KEY);
    return Array.isArray(stored)
      ? stored.filter((draft) => typeof draft?.draftId === 'string')
      : [];
  }

  private canResume(draft: DraftRecord): boolean {
    const userId = this.session.userId();
    const ownerId = draft.input?.callerUserAccountId ?? draft.ownerId;
    const organisationId = draft.input?.organisationId ?? draft.organisationId;
    return (
      !!userId &&
      ownerId === userId &&
      this.organisations().some((org) => org.id === organisationId)
    );
  }

  // ── Draft actions ───────────────────────────────────────────────────────

  onCreateNewDraft(): void {
    const title = this.vm().newDraftTitle.trim() || `Job Draft ${new Date().toLocaleString()}`;
    const draftId = `draft_${Date.now()}_${Math.random().toString(36).slice(2, 8)}`;
    const now = new Date().toISOString();

    const drafts: DraftRecord[] = [
      ...this.vm().drafts,
      {
        draftId,
        title,
        currentStep: 'role',
        savedAt: now,
        isNew: true,
        ownerId: this.session.userId() ?? undefined,
        organisationId: this.organisationId,
      },
    ];

    this.saveDraftsList(drafts);
    this.startDraft(draftId, title);
  }

  onSelectDraft(draftId: string): void {
    const draft = this.vm().drafts.find((d) => d.draftId === draftId);
    if (!draft || !this.canResume(draft)) return;
    this.resumeDraft(draft);
  }

  onResumeDraft(): void {
    const draftId = this.vm().selectedDraftId ?? this.vm().draftId;
    const draft = this.vm().drafts.find((item) => item.draftId === draftId);
    if (draft && this.canResume(draft)) this.resumeDraft(draft);
  }

  onStartNewWizard(): void {
    this.resetFields();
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
    this.persistDraftId();
  }

  // ── Step navigation ─────────────────────────────────────────────────────

  readonly validationMessage = signal<string | null>(null);

  onNextStep(): void {
    this.validationMessage.set(null);
    const roleStep = this.vm().currentStep === 'role';
    const vacancyStep = this.vm().currentStep === 'vacancy';
    if (roleStep && this.roleOptionsLoading()) return;
    if (vacancyStep && this.locationsLoading()) return;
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
    if (
      vacancyStep &&
      this.locations()?.some((location) => !isValidHiringRadius(location.candidateRadiusKm))
    ) {
      this.validationMessage.set(
        'Enter a valid hiring radius for each location or leave it blank.',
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

  visibleRoles(): DraftRole[] {
    const results = this.roleSearchResults();
    if (!results) return this.roles();
    const selected = this.roles().find((role) => role.id === this.roleId);
    return selected && !results.some((role) => role.id === selected.id)
      ? [selected, ...results]
      : results;
  }

  async searchRoles(): Promise<void> {
    if (this.roleSearchLoading()) return;
    const search = this.roleSearch.trim();
    this.roleSearchError.set(false);
    this.roleSearchResults.set(null);
    if (!search) return;
    const request = ++this.roleSearchRequest;
    this.roleSearchLoading.set(true);
    try {
      const { data, error } = await firstValueFrom(
        this.apollo.query({ query: SearchJobDraftRolesDocument, variables: { search } }),
      );
      if (request !== this.roleSearchRequest) return;
      if (error || !data) {
        this.roleSearchError.set(true);
        return;
      }
      this.roleSearchResults.set(data.roles);
    } catch {
      if (request === this.roleSearchRequest) this.roleSearchError.set(true);
    } finally {
      if (request === this.roleSearchRequest) this.roleSearchLoading.set(false);
    }
  }

  onRoleChanged(roleId: number): void {
    this.roleId = roleId;
    this.specialisationId = null;
    this.workContextId = null;
    this.onRoleDetailsChanged();
    void this.loadRoleOptions();
  }

  onRoleDetailsChanged(): void {
    this.roleSuggestionsRequest++;
    this.appliedSuggestion.set(null);
    this.roleSuggestions.set({ status: 'idle' });
    this.validationMessage.set(null);
    this.onFieldChanged();
  }

  async loadRoleOptions(): Promise<void> {
    const request = ++this.roleOptionsRequest;
    const roleId = this.roleId;
    this.roleOptions.set(null);
    this.roleOptionsError.set(false);
    this.roleOptionsLoading.set(roleId > 0);
    if (!roleId) return;

    try {
      const { data, error } = await firstValueFrom(
        this.apollo.query({
          query: JobDraftRoleOptionsDocument,
          variables: { roleId },
          fetchPolicy: 'network-only',
        }),
      );
      if (request !== this.roleOptionsRequest) return;
      if (error || !data) {
        this.roleOptionsError.set(true);
        return;
      }
      this.roleOptions.set(data);
    } catch {
      if (request === this.roleOptionsRequest) this.roleOptionsError.set(true);
    } finally {
      if (request === this.roleOptionsRequest) this.roleOptionsLoading.set(false);
    }
  }

  async loadRoleSuggestions(): Promise<void> {
    if (!this.roleId || this.roleOptionsLoading() || this.roleSuggestions().status === 'loading') {
      return;
    }
    const request = ++this.roleSuggestionsRequest;
    this.appliedSuggestion.set(null);
    this.roleSuggestions.set({ status: 'loading' });
    try {
      const { data, error } = await firstValueFrom(
        this.apollo.query({
          query: JobDraftRoleSuggestionsDocument,
          variables: {
            roleId: this.roleId,
            specialisationId: this.specialisationId,
            workContextId: this.workContextId,
          },
          fetchPolicy: 'network-only',
        }),
      );
      if (request !== this.roleSuggestionsRequest) return;
      const payload = data?.roleTemplateDefaultRequirements;
      if (error || !payload?.isSuccess) {
        this.showSuggestionError(
          CombinedGraphQLErrors.is(error)
            ? error.errors[0]?.extensions?.['code']
            : payload?.errorCode,
        );
        return;
      }
      const skills = [
        ...new Set(
          payload.defaultRequirements
            .filter(
              ({ requirementType, level, gate }) =>
                requirementType === 'Skill' && level === 'Optional' && gate === 'None',
            )
            .map(({ value }) => value),
        ),
      ];
      this.roleSuggestions.set(skills.length ? { status: 'ready', skills } : { status: 'empty' });
    } catch (error) {
      if (request !== this.roleSuggestionsRequest) return;
      this.showSuggestionError(
        CombinedGraphQLErrors.is(error) ? error.errors[0]?.extensions?.['code'] : null,
      );
    }
  }

  private showSuggestionError(code: unknown): void {
    switch (code) {
      case 'ROLE_TEMPLATE_NOT_CONFIGURED':
        this.roleSuggestions.set({ status: 'empty' });
        return;
      case 'AUTH_NOT_AUTHENTICATED':
      case 'UNAUTHENTICATED':
      case 'AUTH_NOT_AUTHORIZED':
      case 'FORBIDDEN':
        this.roleSuggestions.set({
          status: 'error',
          message: 'Sign in as an employer to view suggestions.',
        });
        return;
      case 'ROLE_NOT_FOUND':
      case 'SPECIALISATION_NOT_FOUND':
      case 'WORK_CONTEXT_NOT_FOUND':
      case 'VALIDATION_FAILED':
        this.roleSuggestions.set({
          status: 'error',
          message: 'Check the role, specialisation and work context, then try again.',
        });
        return;
      default:
        this.roleSuggestions.set({
          status: 'error',
          message: 'Unable to load suggested skills. Try again.',
        });
    }
  }

  private skillDescriptionLine(skill: string): string {
    return 'Optional skill: ' + skill;
  }

  hasAddedSuggestion(skill: string): boolean {
    return this.description.split(/\r?\n/).includes(this.skillDescriptionLine(skill));
  }

  addSuggestedSkill(skill: string): void {
    const suggestions = this.roleSuggestions();
    if (
      suggestions.status !== 'ready' ||
      !suggestions.skills.includes(skill) ||
      this.hasAddedSuggestion(skill)
    ) {
      return;
    }
    this.description = [this.description.trimEnd(), this.skillDescriptionLine(skill)]
      .filter(Boolean)
      .join('\n');
    this.appliedSuggestion.set(skill);
    this.onFieldChanged();
  }

  onLocationsChanged(locations: DraftWorkLocation[]): void {
    this.locations.set(locations);
    this.locationsEdited = true;
    this.validationMessage.set(null);
    this.onFieldChanged();
  }
  onDescriptionStepChanged(step: 'description' | 'preview'): void {
    this.vm.update((v) => ({ ...v, currentStep: step, isDirty: true }));
  }

  onBackStep(): void {
    if (this.isSaving()) return;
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
    if (this.isSaving()) return;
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
      if (this.vm().errorCode === 'REFERENCE_DATA_UNAVAILABLE') {
        void this.loadReferences();
        return;
      }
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
    this.persistDraftId();
  }

  // ── Private helpers ─────────────────────────────────────────────────────

  private startDraft(draftId: string, title: string): void {
    this.resetFields(title);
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
  }

  private resetFields(title = ''): void {
    this.title = title;
    this.description = '';
    this.roleId = 0;
    this.specialisationId = null;
    this.workContextId = null;
    this.roleSearchRequest++;
    this.roleSearch = '';
    this.roleSearchResults.set(null);
    this.roleSearchLoading.set(false);
    this.roleSearchError.set(false);
    this.roleOptionsRequest++;
    this.roleOptions.set(null);
    this.roleOptionsLoading.set(false);
    this.roleOptionsError.set(false);
    this.roleSuggestionsRequest++;
    this.roleSuggestions.set({ status: 'idle' });
    this.appliedSuggestion.set(null);
    this.engagementMode = 'FullTime';
    this.vacancyCount = 1;
    this.urgency = 'Normal';
    this.locationRequest++;
    this.locations.set(null);
    this.locationsEdited = false;
    this.locationsLoading.set(false);
    this.locationsError.set(false);
    this.validationMessage.set(null);
  }

  private resumeDraft(draft: DraftRecord): void {
    this.resetFields(draft.title);
    const input = draft.input;
    if (input) {
      this.organisationId = input.organisationId;
      this.title = input.title;
      this.description = input.description;
      this.roleId = input.roleId;
      this.specialisationId = input.specialisationId ?? null;
      this.workContextId = input.workContextId ?? null;
      if (this.roleId > 0) void this.loadRoleOptions();
      this.engagementMode = input.engagementMode;
      this.vacancyCount = input.vacancyCount ?? 1;
      this.urgency =
        input.urgency === 'High' || input.urgency === 'Urgent' ? input.urgency : 'Normal';
    }
    this.vm.update((v) => ({
      ...v,
      state: 'wizard',
      draftId: draft.draftId,
      selectedDraftId: draft.draftId,
      currentStep:
        input && WIZARD_STEPS.some((step) => step.id === draft.currentStep)
          ? draft.currentStep
          : 'role',
      isDirty: false,
      errorCode: null,
      errorMessage: null,
    }));
    this.persistDraftId();
    if (!draft.isNew) void this.loadSavedLocations();
  }

  async loadSavedLocations(): Promise<void> {
    const jobPostingId = this.savedDraftId();
    if (!jobPostingId || this.locationsLoading()) return;

    const request = ++this.locationRequest;
    this.locationsLoading.set(true);
    this.locationsError.set(false);
    try {
      const result = await firstValueFrom(
        this.apollo.query<{
          jobPublicationDetails: {
            locations: Array<Omit<DraftWorkLocation, 'name'> & { name: string | null }>;
          } | null;
        }>({
          query: SAVED_LOCATIONS,
          variables: { jobPostingId, organisationId: this.organisationId },
          fetchPolicy: 'network-only',
        }),
      );
      if (request !== this.locationRequest) return;
      const locations = result.data?.jobPublicationDetails?.locations;
      if (result.error || !locations) throw new Error('DRAFT_LOCATIONS_UNAVAILABLE');
      this.locations.set(
        locations.map((location) => ({
          ...location,
          name: location.name ?? 'Saved location',
        })),
      );
    } catch {
      if (request === this.locationRequest) this.locationsError.set(true);
    } finally {
      if (request === this.locationRequest) this.locationsLoading.set(false);
    }
  }

  private persistDraftState(): void {
    const currentStep = this.vm().currentStep;
    const drafts = this.vm().drafts.map((d) =>
      d.draftId === this.vm().draftId ? { ...d, currentStep } : d,
    );
    if (this.vm().draftId) {
      this.saveDraftsList(drafts);
    }
  }

  // ── Unsaved-change protection ───────────────────────────────────────────

  onBeforeUnload(event: BeforeUnloadEvent): void {
    if (!this.hasUnsavedChanges() && !this.isSaving()) return;
    event.preventDefault();
    event.returnValue = '';
  }
}
