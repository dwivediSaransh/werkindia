import { Component, ChangeDetectionStrategy, Input, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Apollo, gql } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';
const APPLY = gql`
  mutation SubmitMyJobApplication($jobPostingId: UUID!, $displayName: String!) {
    submitMyJobApplication(jobPostingId: $jobPostingId, displayName: $displayName) {
      success
      applicationId
      status
      isDuplicate
      errorCode
      errorMessage
    }
  }
`;
@Component({
  selector: 'iw-apply-to-job',
  standalone: true,
  imports: [FormsModule],
  templateUrl: './apply-to-job.component.html',
  styleUrl: './apply-to-job.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ApplyToJobComponent {
  @Input({ required: true }) jobId = '';
  @Input({ required: true }) jobTitle = '';
  private readonly apollo = inject(Apollo);
  displayName = '';
  consent = false;
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly completed = signal(false);
  readonly duplicate = signal(false);
  async submit(): Promise<void> {
    if (this.busy() || this.completed()) return;
    if (!this.displayName.trim() || this.displayName.trim().length > 100 || !this.consent) {
      this.error.set(
        'Enter your name and confirm that you want to share this application with the employer.',
      );
      return;
    }
    this.busy.set(true);
    this.error.set(null);
    try {
      const r = await firstValueFrom(
        this.apollo.mutate<{
          submitMyJobApplication: {
            success: boolean;
            isDuplicate: boolean;
            errorMessage: string | null;
          };
        }>({
          mutation: APPLY,
          variables: { jobPostingId: this.jobId, displayName: this.displayName.trim() },
        }),
      );
      const result = r.data?.submitMyJobApplication;
      if (r.error || !result?.success)
        throw new Error(result?.errorMessage ?? 'Unable to submit your application. Please retry.');
      this.duplicate.set(result.isDuplicate);
      this.completed.set(true);
    } catch (e) {
      this.error.set((e as Error).message);
    } finally {
      this.busy.set(false);
    }
  }
}
