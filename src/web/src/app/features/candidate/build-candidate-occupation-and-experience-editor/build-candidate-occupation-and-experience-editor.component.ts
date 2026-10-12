import {
  Component,
  ChangeDetectionStrategy,
  inject,
  signal,
  computed,
  OnInit,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Apollo, gql } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';
import {
  TaxonomyLookupService,
  Role,
  Specialisation,
} from '../create-angular-taxonomy-lookup-service-and-cached-selectors/taxonomy-lookup.service';

export type EditorState = 'loading' | 'editor' | 'submitting' | 'success' | 'error';

export interface OccupationEditorViewModel {
  state: EditorState;
  primaryRoleId: number | null;
  secondaryRoleIds: number[];
  specialisationId: number | null;
  isCurrent: boolean;
  experienceYears: number;
  experienceMonths: number;
  errorMessage: string | null;
  errorCode: string | null;
}

const UPDATE_STRUCTURED_COLLECTIONS = gql`
  mutation UpdateCandidateStructuredCollections(
    $input: UpdateCandidateStructuredCollectionsInput!
  ) {
    updateCandidateStructuredCollections(input: $input) {
      isSuccess
      errorCode
      errorMessage
    }
  }
`;

@Component({
  selector: 'app-build-candidate-occupation-and-experience-editor',
  standalone: true,
  imports: [CommonModule, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-candidate-occupation-and-experience-editor.component.html',
})
export class BuildCandidateOccupationAndExperienceEditorComponent implements OnInit {
  private readonly taxonomyService = inject(TaxonomyLookupService);
  private readonly apollo = inject(Apollo);

  readonly vm = signal<OccupationEditorViewModel>({
    state: 'loading',
    primaryRoleId: null,
    secondaryRoleIds: [],
    specialisationId: null,
    isCurrent: true,
    experienceYears: 0,
    experienceMonths: 0,
    errorMessage: null,
    errorCode: null,
  });

  readonly availableRoles = computed(() => this.taxonomyService.activeRoles());

  readonly availableSpecialisations = computed(() => {
    const primaryId = this.vm().primaryRoleId;
    if (!primaryId) return [];
    return this.taxonomyService.specialisationsByRole()(primaryId);
  });

  async ngOnInit(): Promise<void> {
    try {
      if (this.taxonomyService.roles().stale) {
        await this.taxonomyService.refreshRoles();
      }
      if (this.taxonomyService.specialisations().stale) {
        await this.taxonomyService.refreshSpecialisations();
      }
      this.vm.update((s) => ({ ...s, state: 'editor' }));
    } catch (err: any) {
      this.vm.update((s) => ({
        ...s,
        state: 'error',
        errorCode: 'TAXONOMY_LOAD_FAILED',
        errorMessage: err?.message || 'Failed to load taxonomy roles',
      }));
    }
  }

  isPrimary(roleId: any): boolean {
    return this.vm().primaryRoleId === Number(roleId);
  }

  isSecondary(roleId: any): boolean {
    return this.vm().secondaryRoleIds.includes(Number(roleId));
  }

  selectPrimaryRole(roleId: any): void {
    const numId = roleId ? Number(roleId) : null;
    this.vm.update((s) => {
      // Remove from secondary roles if previously selected as secondary
      const secondaries = s.secondaryRoleIds.filter((id) => id !== numId);
      return {
        ...s,
        primaryRoleId: numId,
        secondaryRoleIds: secondaries,
        specialisationId: null, // Reset specialisation on primary role change
        errorMessage: null,
      };
    });
  }

  toggleSecondaryRole(roleId: any): void {
    const numId = Number(roleId);
    this.vm.update((s) => {
      if (s.primaryRoleId === numId) {
        return s; // Cannot be both primary and secondary
      }
      const exists = s.secondaryRoleIds.includes(numId);
      const newSecondaries = exists
        ? s.secondaryRoleIds.filter((id) => id !== numId)
        : [...s.secondaryRoleIds, numId];
      return {
        ...s,
        secondaryRoleIds: newSecondaries,
      };
    });
  }

  selectSpecialisation(specId: number | null): void {
    this.vm.update((s) => ({
      ...s,
      specialisationId: specId,
    }));
  }

  setIsCurrent(value: boolean): void {
    this.vm.update((s) => ({
      ...s,
      isCurrent: value,
    }));
  }

  setExperienceYears(years: number): void {
    this.vm.update((s) => ({
      ...s,
      experienceYears: Math.max(0, years),
    }));
  }

  setExperienceMonths(months: number): void {
    this.vm.update((s) => ({
      ...s,
      experienceMonths: Math.max(0, Math.min(11, months)),
    }));
  }

  async onSave(): Promise<void> {
    const current = this.vm();
    // Guard duplicate interaction / submitting
    if (current.state === 'submitting') {
      return;
    }

    // Validation
    if (!current.primaryRoleId) {
      this.vm.update((s) => ({
        ...s,
        state: 'error',
        errorCode: 'VALIDATION_FAILED',
        errorMessage: 'Primary role is required',
      }));
      return;
    }

    this.vm.update((s) => ({
      ...s,
      state: 'submitting',
      errorMessage: null,
      errorCode: null,
    }));

    try {
      const occupationsToAdd = [
        {
          roleId: current.primaryRoleId,
          specialisationId: current.specialisationId,
          isPrimary: true,
          isCurrent: current.isCurrent,
          totalExperienceMonths: current.experienceYears * 12 + current.experienceMonths,
        },
        ...current.secondaryRoleIds.map((id) => ({
          roleId: id,
          specialisationId: null,
          isPrimary: false,
          isCurrent: false,
          totalExperienceMonths: 0,
        })),
      ];

      const result = await firstValueFrom(
        this.apollo.mutate<{
          updateCandidateStructuredCollections: {
            isSuccess: boolean;
            errorCode?: string;
            errorMessage?: string;
          };
        }>({
          mutation: UPDATE_STRUCTURED_COLLECTIONS,
          variables: {
            input: {
              occupations: {
                addOrUpdate: occupationsToAdd,
              },
            },
          },
        }),
      );

      const payload = result.data?.updateCandidateStructuredCollections;
      if (payload && !payload.isSuccess) {
        this.vm.update((s) => ({
          ...s,
          state: 'error',
          errorCode: payload.errorCode ?? 'VALIDATION_FAILED',
          errorMessage: payload.errorMessage ?? 'Unable to update occupation details',
        }));
        return;
      }

      this.vm.update((s) => ({
        ...s,
        state: 'success',
      }));
    } catch (err: any) {
      const errorCode = err?.graphQLErrors?.[0]?.extensions?.code ?? 'VALIDATION_FAILED';
      this.vm.update((s) => ({
        ...s,
        state: 'error',
        errorCode,
        errorMessage: err?.message ?? 'An unexpected error occurred',
      }));
    }
  }
}
