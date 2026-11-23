import {
  Component,
  ChangeDetectionStrategy,
  OnInit,
  inject,
  signal,
  computed,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { Apollo } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';
import {
  EmployerCandidateNoteDto,
  EmployerCandidateTagDto,
  EmployerCandidateRelationshipDto,
  GET_RELATIONSHIP_QUERY,
  GET_TAGS_QUERY,
  UPSERT_STAGE_MUTATION,
  ASSIGN_OWNER_MUTATION,
  ADD_NOTE_MUTATION,
  ADD_TAG_MUTATION,
  TAG_CANDIDATE_MUTATION,
  UNTAG_CANDIDATE_MUTATION,
  EmployerCandidateRelationshipResponse,
  EmployerCandidateTagsResponse,
  UpsertEmployerCandidateStageResponse,
  AssignEmployerCandidateOwnerResponse,
  AddEmployerCandidateNoteResponse,
  AddEmployerCandidateTagResponse,
  TagEmployerCandidateResponse,
  UntagEmployerCandidateResponse,
} from './candidate-profile-workspace.operations';
import { IntegrateContactRevealInUnlockedCandidateViewComponent } from '../integrate-contact-reveal-in-unlocked-candidate-view/integrate-contact-reveal-in-unlocked-candidate-view.component';

export type WorkspaceViewState = 'loading' | 'success' | 'error';

export interface CandidateProfileSummary {
  id: string;
  displayName: string;
  isUnlocked: boolean;
  phone: string | null;
  email: string | null;
  experienceYears: number;
  highestEducation: string;
  skills: string[];
  currentCity: string;
}

export interface WorkspaceViewModel {
  state: WorkspaceViewState;
  candidate: CandidateProfileSummary | null;
  relationship: EmployerCandidateRelationshipDto | null;
  availableTags: EmployerCandidateTagDto[];
  selectedStage: string;
  newOwnerId: string;
  newNoteText: string;
  selectedTagId: string;
  newTagName: string;
  actionPending: boolean;
  errorCode: string | null;
  errorMessage: string | null;
  organisationId: string;
  candidateProfileId: string;
}

export const STAGES = [
  'NEW',
  'SAVED',
  'CONTACTED',
  'RESPONDED',
  'SCREENING',
  'INTERVIEWING',
  'OFFERED',
  'HIRED',
  'REJECTED',
  'ARCHIVED',
] as const;

const DEFAULT_VIEW_MODEL: WorkspaceViewModel = {
  state: 'loading',
  candidate: null,
  relationship: null,
  availableTags: [],
  selectedStage: 'NEW',
  newOwnerId: '',
  newNoteText: '',
  selectedTagId: '',
  newTagName: '',
  actionPending: false,
  errorCode: null,
  errorMessage: null,
  organisationId: '',
  candidateProfileId: '',
};

@Component({
  selector: 'iw-build-employer-candidate-profile-workspace',
  standalone: true,
  imports: [CommonModule, FormsModule, IntegrateContactRevealInUnlockedCandidateViewComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-employer-candidate-profile-workspace.component.html',
  styleUrl: './build-employer-candidate-profile-workspace.component.scss',
})
export class BuildEmployerCandidateProfileWorkspaceComponent implements OnInit {
  private readonly apollo = inject(Apollo);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly vm = signal<WorkspaceViewModel>(DEFAULT_VIEW_MODEL);

  // Computed signals
  readonly isLoading = computed(() => this.vm().state === 'loading');
  readonly isSuccess = computed(() => this.vm().state === 'success');
  readonly isError = computed(() => this.vm().state === 'error');
  readonly candidate = computed(() => this.vm().candidate);
  readonly relationship = computed(() => this.vm().relationship);
  readonly availableTags = computed(() => this.vm().availableTags);
  readonly notes = computed(() => this.relationship()?.notes ?? []);
  readonly tags = computed(() => this.relationship()?.tags ?? []);
  readonly linkedJobIds = computed(() => this.relationship()?.linkedJobIds ?? []);
  readonly currentStage = computed(() => this.relationship()?.stage ?? 'NEW');
  readonly isActionPending = computed(() => this.vm().actionPending);
  readonly stagesList = STAGES;

  ngOnInit(): void {
    const candidateId = this.route.snapshot.paramMap.get('candidateId') ?? '';
    const orgId = this.getOrganisationId();

    this.vm.update((v) => ({
      ...v,
      candidateProfileId: candidateId,
      organisationId: orgId,
      candidate: {
        id: candidateId,
        displayName: candidateId ? `Candidate ${candidateId.slice(0, 8)}` : 'Candidate',
        isUnlocked: true,
        phone: null,
        email: null,
        experienceYears: 3,
        highestEducation: '12th Pass / Intermediate',
        skills: ['Machine Operation', 'Inventory Management', 'Quality Check'],
        currentCity: 'Pune',
      },
    }));

    void this.loadWorkspaceData();
  }

  getOrganisationId(): string {
    const queryOrg = this.route.snapshot.queryParamMap.get('orgId');
    if (queryOrg) return queryOrg;

    try {
      const session = localStorage.getItem('indiaworks_session');
      if (session) {
        const parsed = JSON.parse(session);
        return (
          parsed.organisationId ?? parsed.organisation_id ?? '11111111-1111-1111-1111-111111111111'
        );
      }
    } catch {
      // ignore
    }
    return '11111111-1111-1111-1111-111111111111';
  }

  async loadWorkspaceData(): Promise<void> {
    const orgId = this.vm().organisationId;
    const candidateId = this.vm().candidateProfileId;

    if (!orgId || !candidateId) {
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        errorCode: 'VALIDATION_FAILED',
        errorMessage: 'Organisation ID and Candidate Profile ID are required.',
      }));
      return;
    }

    this.vm.update((v) => ({ ...v, state: 'loading', errorCode: null, errorMessage: null }));

    try {
      const [relResult, tagsResult] = await Promise.all([
        firstValueFrom(
          this.apollo.query<EmployerCandidateRelationshipResponse>({
            query: GET_RELATIONSHIP_QUERY,
            variables: { organisationId: orgId, candidateProfileId: candidateId },
            fetchPolicy: 'network-only',
          }),
        ),
        firstValueFrom(
          this.apollo.query<EmployerCandidateTagsResponse>({
            query: GET_TAGS_QUERY,
            variables: { organisationId: orgId },
            fetchPolicy: 'network-only',
          }),
        ),
      ]);

      if (relResult.error) {
        this.handleError(relResult.error);
        return;
      }
      if (tagsResult.error) {
        this.handleError(tagsResult.error);
        return;
      }

      const rel = relResult.data?.employerCandidateRelationship ?? null;
      const tags = tagsResult.data?.employerCandidateTags ?? [];

      this.vm.update((v) => ({
        ...v,
        state: 'success',
        relationship: rel,
        availableTags: tags,
        selectedStage: rel?.stage ?? 'NEW',
        newOwnerId: rel?.ownerUserAccountId ?? '',
      }));
    } catch (err: unknown) {
      this.handleError(err);
    }
  }

  async onUpdateStage(): Promise<void> {
    if (this.vm().actionPending) return;

    const orgId = this.vm().organisationId;
    const candidateId = this.vm().candidateProfileId;
    const newStage = this.vm().selectedStage;

    this.vm.update((v) => ({ ...v, actionPending: true, errorCode: null, errorMessage: null }));

    try {
      const result = await firstValueFrom(
        this.apollo.mutate<UpsertEmployerCandidateStageResponse>({
          mutation: UPSERT_STAGE_MUTATION,
          variables: {
            input: {
              organisationId: orgId,
              candidateProfileId: candidateId,
              stage: newStage,
              source: this.relationship()?.source ?? 'APPLICATION',
            },
          },
        }),
      );

      const updatedRel = result.data?.upsertEmployerCandidateStage;
      if (updatedRel) {
        this.vm.update((v) => ({
          ...v,
          actionPending: false,
          relationship: updatedRel,
          selectedStage: updatedRel.stage,
        }));
      } else {
        this.vm.update((v) => ({ ...v, actionPending: false }));
      }
    } catch (err: unknown) {
      this.handleActionError(err);
    }
  }

  async onAssignOwner(): Promise<void> {
    if (this.vm().actionPending) return;

    const orgId = this.vm().organisationId;
    const candidateId = this.vm().candidateProfileId;
    const ownerId = this.vm().newOwnerId.trim() || null;

    this.vm.update((v) => ({ ...v, actionPending: true, errorCode: null, errorMessage: null }));

    try {
      const result = await firstValueFrom(
        this.apollo.mutate<AssignEmployerCandidateOwnerResponse>({
          mutation: ASSIGN_OWNER_MUTATION,
          variables: {
            organisationId: orgId,
            candidateProfileId: candidateId,
            ownerUserAccountId: ownerId,
          },
        }),
      );

      const updatedRel = result.data?.assignEmployerCandidateOwner;
      if (updatedRel) {
        this.vm.update((v) => ({
          ...v,
          actionPending: false,
          relationship: updatedRel,
          newOwnerId: updatedRel.ownerUserAccountId ?? '',
        }));
      } else {
        this.vm.update((v) => ({ ...v, actionPending: false }));
      }
    } catch (err: unknown) {
      this.handleActionError(err);
    }
  }

  async onAddNote(): Promise<void> {
    if (this.vm().actionPending) return;

    const relId = this.relationship()?.id;
    const noteText = this.vm().newNoteText.trim();

    if (!relId) {
      this.vm.update((v) => ({
        ...v,
        errorCode: 'VALIDATION_FAILED',
        errorMessage: 'Relationship must exist before adding notes.',
      }));
      return;
    }

    if (!noteText) {
      this.vm.update((v) => ({
        ...v,
        errorCode: 'VALIDATION_FAILED',
        errorMessage: 'Note text cannot be empty.',
      }));
      return;
    }

    this.vm.update((v) => ({ ...v, actionPending: true, errorCode: null, errorMessage: null }));

    try {
      const result = await firstValueFrom(
        this.apollo.mutate<AddEmployerCandidateNoteResponse>({
          mutation: ADD_NOTE_MUTATION,
          variables: {
            relationshipId: relId,
            note: noteText,
          },
        }),
      );

      const addedNote = result.data?.addEmployerCandidateNote;
      if (addedNote) {
        this.vm.update((v) => {
          const currentRel = v.relationship;
          const updatedNotes = currentRel ? [...currentRel.notes, addedNote] : [addedNote];
          return {
            ...v,
            actionPending: false,
            newNoteText: '',
            relationship: currentRel ? { ...currentRel, notes: updatedNotes } : null,
          };
        });
      } else {
        this.vm.update((v) => ({ ...v, actionPending: false }));
      }
    } catch (err: unknown) {
      this.handleActionError(err);
    }
  }

  async onCreateTag(): Promise<void> {
    if (this.vm().actionPending) return;

    const orgId = this.vm().organisationId;
    const tagName = this.vm().newTagName.trim();

    if (!tagName) {
      this.vm.update((v) => ({
        ...v,
        errorCode: 'VALIDATION_FAILED',
        errorMessage: 'Tag name cannot be empty.',
      }));
      return;
    }

    this.vm.update((v) => ({ ...v, actionPending: true, errorCode: null, errorMessage: null }));

    try {
      const result = await firstValueFrom(
        this.apollo.mutate<AddEmployerCandidateTagResponse>({
          mutation: ADD_TAG_MUTATION,
          variables: { organisationId: orgId, name: tagName },
        }),
      );

      const createdTag = result.data?.addEmployerCandidateTag;
      if (createdTag) {
        this.vm.update((v) => ({
          ...v,
          actionPending: false,
          newTagName: '',
          availableTags: [...v.availableTags, createdTag],
          selectedTagId: createdTag.id,
        }));
      } else {
        this.vm.update((v) => ({ ...v, actionPending: false }));
      }
    } catch (err: unknown) {
      this.handleActionError(err);
    }
  }

  async onAssignTag(): Promise<void> {
    if (this.vm().actionPending) return;

    const relId = this.relationship()?.id;
    const tagId = this.vm().selectedTagId;

    if (!relId || !tagId) {
      this.vm.update((v) => ({
        ...v,
        errorCode: 'VALIDATION_FAILED',
        errorMessage: 'Please select a tag to assign.',
      }));
      return;
    }

    this.vm.update((v) => ({ ...v, actionPending: true, errorCode: null, errorMessage: null }));

    try {
      const result = await firstValueFrom(
        this.apollo.mutate<TagEmployerCandidateResponse>({
          mutation: TAG_CANDIDATE_MUTATION,
          variables: { relationshipId: relId, tagId: tagId },
        }),
      );

      const updatedRel = result.data?.tagEmployerCandidate;
      if (updatedRel) {
        this.vm.update((v) => ({
          ...v,
          actionPending: false,
          relationship: updatedRel,
          selectedTagId: '',
        }));
      } else {
        this.vm.update((v) => ({ ...v, actionPending: false }));
      }
    } catch (err: unknown) {
      this.handleActionError(err);
    }
  }

  async onRemoveTag(tagId: string): Promise<void> {
    if (this.vm().actionPending) return;

    const relId = this.relationship()?.id;
    if (!relId) return;

    this.vm.update((v) => ({ ...v, actionPending: true, errorCode: null, errorMessage: null }));

    try {
      const result = await firstValueFrom(
        this.apollo.mutate<UntagEmployerCandidateResponse>({
          mutation: UNTAG_CANDIDATE_MUTATION,
          variables: { relationshipId: relId, tagId: tagId },
        }),
      );

      const updatedRel = result.data?.untagEmployerCandidate;
      if (updatedRel) {
        this.vm.update((v) => ({
          ...v,
          actionPending: false,
          relationship: updatedRel,
        }));
      } else {
        this.vm.update((v) => ({ ...v, actionPending: false }));
      }
    } catch (err: unknown) {
      this.handleActionError(err);
    }
  }

  onRetry(): void {
    void this.loadWorkspaceData();
  }

  onBack(): void {
    this.router.navigate(['/employer/jobs']);
  }

  onStageChange(newStage: string): void {
    this.vm.update((v) => ({ ...v, selectedStage: newStage }));
  }

  onOwnerIdChange(ownerId: string): void {
    this.vm.update((v) => ({ ...v, newOwnerId: ownerId }));
  }

  onNoteTextChange(text: string): void {
    this.vm.update((v) => ({ ...v, newNoteText: text }));
  }

  onTagSelectChange(tagId: string): void {
    this.vm.update((v) => ({ ...v, selectedTagId: tagId }));
  }

  onNewTagNameChange(name: string): void {
    this.vm.update((v) => ({ ...v, newTagName: name }));
  }

  private handleError(err: unknown): void {
    const parsed = this.extractGraphQLError(err);
    this.vm.update((v) => ({
      ...v,
      state: 'error',
      errorCode: parsed.code,
      errorMessage: parsed.message,
      actionPending: false,
    }));
  }

  private handleActionError(err: unknown): void {
    const parsed = this.extractGraphQLError(err);
    this.vm.update((v) => ({
      ...v,
      errorCode: parsed.code,
      errorMessage: parsed.message,
      actionPending: false,
    }));
  }

  private extractGraphQLError(err: unknown): { code: string; message: string } {
    if (err && typeof err === 'object') {
      const anyErr = err as {
        graphQLErrors?: Array<{ message?: string; extensions?: { code?: string }; code?: string }>;
        errors?: Array<{ message?: string; extensions?: { code?: string }; code?: string }>;
        extensions?: { code?: string };
        code?: string;
        message?: string;
      };
      const gqlErrors = anyErr.graphQLErrors ?? anyErr.errors;
      if (Array.isArray(gqlErrors) && gqlErrors.length > 0) {
        const first = gqlErrors[0];
        const code =
          first.extensions?.code ??
          first.code ??
          (first.message?.includes('authorized') ? 'FORBIDDEN' : 'SERVER_ERROR');
        const message = first.message ?? 'An unexpected error occurred.';
        return { code, message };
      }
      if (anyErr.extensions?.code) {
        return {
          code: anyErr.extensions.code,
          message: anyErr.message ?? 'An unexpected error occurred.',
        };
      }
      const message = anyErr.message ?? 'An unexpected error occurred.';
      if (
        message.includes('authorized') ||
        message.includes('Forbidden') ||
        message.includes('FORBIDDEN')
      ) {
        return { code: 'FORBIDDEN', message };
      }
      if (message.includes('Validation') || message.includes('VALIDATION_FAILED')) {
        return { code: 'VALIDATION_FAILED', message };
      }
      return { code: anyErr.code ?? 'SERVER_ERROR', message };
    }
    return { code: 'UNKNOWN_ERROR', message: 'An unexpected error occurred.' };
  }
}
