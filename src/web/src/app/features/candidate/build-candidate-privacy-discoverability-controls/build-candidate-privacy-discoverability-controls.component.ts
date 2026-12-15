import { Component, ChangeDetectionStrategy, inject, signal, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Apollo, gql } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';

export type EditorState = 'loading' | 'editor' | 'submitting' | 'success' | 'error';

export interface PrivacyViewModel {
  state: EditorState;
  isDiscoverableByVerifiedEmployers: boolean;
  grantNotificationConsent: boolean;
  noticeVersion: string;
  errorMessage: string | null;
  errorCode: string | null;
}

export const UPDATE_CANDIDATE_PRIVACY = gql`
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
  selector: 'app-build-candidate-privacy-discoverability-controls',
  standalone: true,
  imports: [CommonModule, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-candidate-privacy-discoverability-controls.component.html',
})
export class BuildCandidatePrivacyDiscoverabilityControlsComponent implements OnInit {
  private readonly apollo = inject(Apollo);
  private isInitialized = false;

  readonly vm = signal<PrivacyViewModel>({
    state: 'loading',
    isDiscoverableByVerifiedEmployers: false,
    grantNotificationConsent: false,
    noticeVersion: 'v1.0',
    errorMessage: null,
    errorCode: null,
  });

  ngOnInit(): void {
    if (!this.isInitialized) {
      this.isInitialized = true;
      this.vm.update((v) => ({ ...v, state: 'editor' }));
    }
  }

  setDiscoverability(enabled: boolean): void {
    this.vm.update((v) => ({
      ...v,
      isDiscoverableByVerifiedEmployers: enabled,
      errorMessage: null,
      errorCode: null,
    }));
  }

  setNotificationConsent(enabled: boolean): void {
    this.vm.update((v) => ({
      ...v,
      grantNotificationConsent: enabled,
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
      const result = await firstValueFrom(
        this.apollo.mutate<{
          updateCandidateCredentialsAssetsAndPrivacy: {
            isSuccess: boolean;
            errorCode?: string;
            errorMessage?: string;
          };
        }>({
          mutation: UPDATE_CANDIDATE_PRIVACY,
          variables: {
            input: {
              talentPoolPrivacy: {
                discoverability: current.isDiscoverableByVerifiedEmployers
                  ? 'SEARCHABLE_VERIFIED_EMPLOYERS'
                  : 'APPLIED_JOBS_ONLY',
                grantTalentPoolConsent: current.grantNotificationConsent,
                noticeVersion: current.noticeVersion,
              },
            },
          },
        }),
      );

      const payload = result.data?.updateCandidateCredentialsAssetsAndPrivacy;
      if (payload && !payload.isSuccess) {
        this.vm.update((v) => ({
          ...v,
          state: 'error',
          errorCode: payload.errorCode ?? 'VALIDATION_FAILED',
          errorMessage: payload.errorMessage ?? 'Unable to update privacy settings',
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
        errorMessage:
          err?.message ?? 'An unexpected error occurred while updating privacy settings',
      }));
    }
  }
}
