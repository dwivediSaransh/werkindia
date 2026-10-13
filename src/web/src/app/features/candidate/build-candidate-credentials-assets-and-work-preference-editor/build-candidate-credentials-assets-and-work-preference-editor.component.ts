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

export type EditorState = 'loading' | 'editor' | 'submitting' | 'success' | 'error';

export interface CredentialItem {
  id?: string;
  name: string;
  issuer?: string;
  credentialNumber?: string;
  expiryDate?: string;
}

export interface AssetItem {
  assetTypeId: number;
  name: string;
  hasAsset: boolean;
  notes?: string;
}

export interface WorkPreferencesViewModel {
  state: EditorState;
  credentials: CredentialItem[];
  newCredentialName: string;
  newCredentialIssuer: string;
  newCredentialNumber: string;
  assets: AssetItem[];
  preferredWorkType: string;
  preferredShift: string;
  expectedMonthlyMin: number | null;
  expectedMonthlyMax: number | null;
  willingToRelocate: boolean;
  errorMessage: string | null;
  errorCode: string | null;
}

export const UPDATE_CANDIDATE_BASICS_AND_PREFERENCES = gql`
  mutation UpdateCandidateBasicsAndPreferences($input: UpdateCandidateBasicsAndPreferencesInput!) {
    updateCandidateBasicsAndPreferences(input: $input) {
      isSuccess
      errorCode
      errorMessage
    }
  }
`;

export const UPDATE_CANDIDATE_CREDENTIALS_AND_ASSETS = gql`
  mutation UpdateCandidateCredentialsAssetsAndPrivacy(
    $input: UpdateCandidateCredentialsAssetsAndPrivacyInput!
  ) {
    updateCandidateCredentialsAssetsAndPrivacy(input: $input) {
      isSuccess
      errorCode
      errorMessage
    }
  }
`;

@Component({
  selector: 'app-build-candidate-credentials-assets-and-work-preference-editor',
  standalone: true,
  imports: [CommonModule, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-candidate-credentials-assets-and-work-preference-editor.component.html',
})
export class BuildCandidateCredentialsAssetsAndWorkPreferenceEditorComponent implements OnInit {
  private readonly apollo = inject(Apollo);
  private isInitialized = false;

  readonly vm = signal<WorkPreferencesViewModel>({
    state: 'loading',
    credentials: [],
    newCredentialName: '',
    newCredentialIssuer: '',
    newCredentialNumber: '',
    assets: [
      { assetTypeId: 1, name: 'Two-Wheeler / Bike', hasAsset: false },
      { assetTypeId: 2, name: 'Smartphone (Android / iOS)', hasAsset: false },
      { assetTypeId: 3, name: 'Laptop / PC', hasAsset: false },
      { assetTypeId: 4, name: 'Commercial Driving License', hasAsset: false },
    ],
    preferredWorkType: 'FULL_TIME',
    preferredShift: 'DAY',
    expectedMonthlyMin: 20000,
    expectedMonthlyMax: 35000,
    willingToRelocate: false,
    errorMessage: null,
    errorCode: null,
  });

  readonly workTypeOptions = [
    { value: 'FULL_TIME', label: 'Full-time' },
    { value: 'PART_TIME', label: 'Part-time' },
    { value: 'CONTRACT', label: 'Contract / Gig' },
    { value: 'TEMPORARY', label: 'Temporary' },
  ];

  readonly shiftOptions = [
    { value: 'DAY', label: 'Day Shift' },
    { value: 'NIGHT', label: 'Night Shift' },
    { value: 'ROTATIONAL', label: 'Rotational Shift' },
    { value: 'FLEXIBLE', label: 'Flexible Shift' },
  ];

  ngOnInit(): void {
    if (!this.isInitialized) {
      this.isInitialized = true;
      this.vm.update((v) => ({ ...v, state: 'editor' }));
    }
  }

  addCredential(): void {
    const current = this.vm();
    if (!current.newCredentialName.trim()) {
      return;
    }
    const newCred: CredentialItem = {
      name: current.newCredentialName.trim(),
      issuer: current.newCredentialIssuer.trim() || undefined,
      credentialNumber: current.newCredentialNumber.trim() || undefined,
    };
    this.vm.update((v) => ({
      ...v,
      credentials: [...v.credentials, newCred],
      newCredentialName: '',
      newCredentialIssuer: '',
      newCredentialNumber: '',
    }));
  }

  removeCredential(index: number): void {
    this.vm.update((v) => ({
      ...v,
      credentials: v.credentials.filter((_, i) => i !== index),
    }));
  }

  toggleAsset(assetTypeId: number): void {
    this.vm.update((v) => ({
      ...v,
      assets: v.assets.map((a) =>
        a.assetTypeId === assetTypeId ? { ...a, hasAsset: !a.hasAsset } : a,
      ),
    }));
  }

  setPreferredWorkType(type: string): void {
    this.vm.update((v) => ({ ...v, preferredWorkType: type, errorMessage: null, errorCode: null }));
  }

  setPreferredShift(shift: string): void {
    this.vm.update((v) => ({ ...v, preferredShift: shift, errorMessage: null, errorCode: null }));
  }

  setSalaryRange(min: number | null, max: number | null): void {
    this.vm.update((v) => ({
      ...v,
      expectedMonthlyMin: min,
      expectedMonthlyMax: max,
      errorMessage: null,
      errorCode: null,
    }));
  }

  setWillingToRelocate(willing: boolean): void {
    this.vm.update((v) => ({
      ...v,
      willingToRelocate: willing,
      errorMessage: null,
      errorCode: null,
    }));
  }

  async onSave(): Promise<void> {
    const current = this.vm();
    if (current.state === 'submitting') {
      return;
    }

    this.vm.update((v) => ({ ...v, state: 'submitting', errorMessage: null, errorCode: null }));

    try {
      // 1. Update basics and preferences
      const basicsResult = await firstValueFrom(
        this.apollo.mutate<{
          updateCandidateBasicsAndPreferences: {
            isSuccess: boolean;
            errorCode?: string;
            errorMessage?: string;
          };
        }>({
          mutation: UPDATE_CANDIDATE_BASICS_AND_PREFERENCES,
          variables: {
            input: {
              workPreferences: {
                preferredEngagementModes: [current.preferredWorkType],
                preferredShiftTypeCodes: [current.preferredShift],
                expectedMonthlyMin: current.expectedMonthlyMin,
                expectedMonthlyMax: current.expectedMonthlyMax,
                willingToRelocate: current.willingToRelocate,
              },
              willingToRelocate: current.willingToRelocate,
            },
          },
        }),
      );

      const basicsPayload = basicsResult.data?.updateCandidateBasicsAndPreferences;
      if (basicsPayload && !basicsPayload.isSuccess) {
        this.vm.update((v) => ({
          ...v,
          state: 'error',
          errorCode: basicsPayload.errorCode ?? 'VALIDATION_FAILED',
          errorMessage: basicsPayload.errorMessage ?? 'Unable to update work preferences',
        }));
        return;
      }

      // 2. Update credentials and assets
      const credResult = await firstValueFrom(
        this.apollo.mutate<{
          updateCandidateCredentialsAssetsAndPrivacy: {
            isSuccess: boolean;
            errorCode?: string;
            errorMessage?: string;
          };
        }>({
          mutation: UPDATE_CANDIDATE_CREDENTIALS_AND_ASSETS,
          variables: {
            input: {
              credentials: {
                upsert: current.credentials.map((c) => ({
                  name: c.name,
                  credentialNumber: c.credentialNumber,
                  issuingAuthority: c.issuer,
                  expiryDate: c.expiryDate,
                })),
              },
              assets: {
                upsert: current.assets
                  .filter((a) => a.hasAsset)
                  .map((a) => ({
                    assetTypeId: a.assetTypeId,
                    ownershipStatus: 'OWNED',
                  })),
              },
            },
          },
        }),
      );

      const credPayload = credResult.data?.updateCandidateCredentialsAssetsAndPrivacy;
      if (credPayload && !credPayload.isSuccess) {
        this.vm.update((v) => ({
          ...v,
          state: 'error',
          errorCode: credPayload.errorCode ?? 'VALIDATION_FAILED',
          errorMessage: credPayload.errorMessage ?? 'Unable to update credentials and assets',
        }));
        return;
      }

      this.vm.update((v) => ({
        ...v,
        state: 'success',
        errorMessage: null,
        errorCode: null,
      }));
    } catch (err: any) {
      const errorCode = err?.graphQLErrors?.[0]?.extensions?.code ?? 'VALIDATION_FAILED';
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        errorCode,
        errorMessage: err?.message ?? 'An unexpected error occurred while saving',
      }));
    }
  }
}
