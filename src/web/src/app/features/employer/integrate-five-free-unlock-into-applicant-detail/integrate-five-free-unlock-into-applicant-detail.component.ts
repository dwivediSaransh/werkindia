import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { CombinedGraphQLErrors } from '@apollo/client/errors';
import { Apollo } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';
import {
  ApplicantUnlockAccessDocument,
  ApplicantUnlockAccessQuery,
  ApplicantUnlockAccessQueryVariables,
  UnlockJobApplicantDocument,
} from '../../../core/graphql/generated/graphql';

const errorMessages: Record<string, string> = {
  UNAUTHENTICATED: 'Sign in again to view this applicant.',
  FORBIDDEN: 'You do not have recruiting access to this job.',
  APPLICANT_NOT_FOUND: 'This applicant is no longer available for the job.',
  CANDIDATE_NOT_DISCOVERABLE: 'This applicant’s profile is unavailable.',
  CANDIDATE_BLOCKED: 'This applicant’s profile is unavailable.',
};

@Component({
  selector: 'iw-integrate-five-free-unlock-into-applicant-detail',
  standalone: true,
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './integrate-five-free-unlock-into-applicant-detail.component.html',
  styleUrl: './integrate-five-free-unlock-into-applicant-detail.component.scss',
})
export class IntegrateFiveFreeUnlockIntoApplicantDetailComponent implements OnInit {
  private readonly apollo = inject(Apollo);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  readonly applicant = signal<ApplicantUnlockAccessQuery['jobApplicantAccess'] | null>(null);
  readonly selection = signal<ApplicantUnlockAccessQueryVariables | null>(null);
  readonly loading = signal(true);
  readonly pending = signal(false);
  readonly paywall = signal(false);
  readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.route.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      const jobPostingId = params.get('id');
      const candidateProfileId = params.get('candidateId');
      this.selection.set(
        jobPostingId && candidateProfileId ? { jobPostingId, candidateProfileId } : null,
      );
      this.pending.set(false);
      this.paywall.set(false);
      void this.load();
    });
  }

  async load(): Promise<void> {
    const variables = this.selection();
    this.applicant.set(null);
    this.error.set(null);
    this.loading.set(!!variables);

    if (!variables) {
      this.error.set('This applicant link is incomplete.');
      return;
    }

    try {
      const { data } = await firstValueFrom(
        this.apollo.query({
          query: ApplicantUnlockAccessDocument,
          variables,
          fetchPolicy: 'no-cache',
        }),
      );
      if (!data?.jobApplicantAccess) throw new Error();
      if (this.selection() === variables) {
        this.applicant.set(data.jobApplicantAccess);
        this.paywall.set(false);
      }
    } catch (error) {
      if (this.selection() === variables) this.showError(error);
    } finally {
      if (this.selection() === variables) this.loading.set(false);
    }
  }

  async unlock(): Promise<void> {
    const variables = this.selection();
    const applicant = this.applicant();
    if (!variables || !applicant || applicant.alreadyUnlocked || this.pending() || this.paywall())
      return;

    this.pending.set(true);
    this.error.set(null);
    try {
      const { data } = await firstValueFrom(
        this.apollo.mutate({
          mutation: UnlockJobApplicantDocument,
          variables,
          fetchPolicy: 'no-cache',
        }),
      );
      if (this.selection() !== variables) return;
      const result = data?.unlockJobApplicant;
      if (result?.success) {
        await this.load();
      } else if (result?.paywallRequired) {
        this.applicant.set({
          ...applicant,
          freeLimit: result.freeLimit,
          freeUsed: result.freeUsed,
          freeRemaining: result.freeRemaining,
        });
        this.paywall.set(true);
      } else {
        this.applicant.set(null);
        this.error.set(
          errorMessages[result?.errorCode ?? ''] ?? 'Could not unlock this profile. Try again.',
        );
      }
    } catch (error) {
      if (this.selection() === variables) {
        this.applicant.set(null);
        this.showError(error);
      }
    } finally {
      if (this.selection() === variables) this.pending.set(false);
    }
  }

  private showError(error: unknown): void {
    const code = CombinedGraphQLErrors.is(error) ? error.errors[0]?.extensions?.['code'] : null;
    this.error.set(errorMessages[String(code)] ?? 'Could not load applicant access. Try again.');
  }
}
