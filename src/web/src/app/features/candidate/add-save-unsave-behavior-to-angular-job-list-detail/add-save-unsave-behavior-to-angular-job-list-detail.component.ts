import {
  Component,
  Input,
  OnInit,
  signal,
  inject,
  ChangeDetectionStrategy,
  CUSTOM_ELEMENTS_SCHEMA,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { SavedJobService, SavedJobItem } from './saved-job.service';
import { AuthSessionStore } from '../../../core/auth/auth-session.store';

export interface SavedJobCardModel {
  id: string;
  title: string;
  organisationName: string;
  location?: string;
  pay?: string;
  isSaved: boolean;
  savedAt?: string;
}

@Component({
  selector: 'iw-add-save-unsave-behavior-to-angular-job-list-detail',
  standalone: true,
  imports: [CommonModule, RouterModule],
  schemas: [CUSTOM_ELEMENTS_SCHEMA],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './add-save-unsave-behavior-to-angular-job-list-detail.component.html',
  styleUrl: './add-save-unsave-behavior-to-angular-job-list-detail.component.scss',
})
export class AddSaveUnsaveBehaviorToAngularJobListDetailComponent implements OnInit {
  private savedJobService = inject(SavedJobService);
  private authSessionStore = inject(AuthSessionStore, { optional: true });

  @Input() candidateProfileId?: string;

  readonly vm = signal<'loading' | 'success' | 'empty' | 'error'>('loading');
  readonly savedJobs = signal<SavedJobCardModel[]>([]);
  readonly submittingJobId = signal<string | null>(null);
  readonly errorMessage = signal<string | null>(null);
  readonly errorCode = signal<string | null>(null);
  readonly toastMessage = signal<string | null>(null);

  ngOnInit(): void {
    this.loadSavedJobs();
  }

  getProfileId(): string {
    return (
      this.candidateProfileId ||
      this.authSessionStore?.userId() ||
      '00000000-0000-0000-0000-000000000001'
    );
  }

  loadSavedJobs(): void {
    this.vm.set('loading');
    this.errorMessage.set(null);
    this.errorCode.set(null);

    const profileId = this.getProfileId();

    this.savedJobService.getMySavedJobs(profileId).subscribe({
      next: (connection) => {
        if (!connection || connection.items.length === 0) {
          this.savedJobs.set([]);
          this.vm.set('empty');
          return;
        }

        const cards: SavedJobCardModel[] = connection.items.map((item) => ({
          id: item.jobPostingId,
          title: 'Job Posting ' + item.jobPostingId.substring(0, 8),
          organisationName: 'Verified Partner',
          location: 'Bengaluru, Karnataka',
          pay: 'Competitive Salary',
          isSaved: true,
          savedAt: item.savedAt,
        }));

        this.savedJobs.set(cards);
        this.vm.set('success');
      },
      error: (err) => {
        const code =
          err.graphQLErrors?.[0]?.extensions?.code ||
          (err.message?.includes('FORBIDDEN')
            ? 'FORBIDDEN'
            : err.message?.includes('VALIDATION_FAILED')
              ? 'VALIDATION_FAILED'
              : 'SAVED_JOBS_ERROR');
        this.errorCode.set(code);
        this.errorMessage.set(err.message || 'Failed to load saved jobs');
        this.vm.set('error');
      },
    });
  }

  toggleSave(job: SavedJobCardModel): void {
    if (this.submittingJobId() === job.id) {
      return; // prevent duplicate clicks / double submission
    }

    const previousSaved = job.isSaved;
    const targetState = !previousSaved;

    // 1. Optimistic update
    job.isSaved = targetState;
    this.savedJobs.update((items) =>
      items.map((item) => (item.id === job.id ? { ...item, isSaved: targetState } : item)),
    );
    this.submittingJobId.set(job.id);
    this.toastMessage.set(targetState ? 'Job saved' : 'Job removed from saved list');

    const profileId = this.getProfileId();
    const action$: import('rxjs').Observable<any> = targetState
      ? this.savedJobService.saveJob(job.id, profileId)
      : this.savedJobService.unsaveJob(job.id, profileId);

    action$.subscribe({
      next: () => {
        this.submittingJobId.set(null);
      },
      error: (err: any) => {
        // 2. Rollback on failure!
        job.isSaved = previousSaved;
        this.savedJobs.update((items) =>
          items.map((item) => (item.id === job.id ? { ...item, isSaved: previousSaved } : item)),
        );
        this.submittingJobId.set(null);

        const code =
          err.graphQLErrors?.[0]?.extensions?.code ||
          (err.message?.includes('FORBIDDEN')
            ? 'FORBIDDEN'
            : err.message?.includes('VALIDATION_FAILED')
              ? 'VALIDATION_FAILED'
              : 'OPERATION_FAILED');

        this.errorCode.set(code);
        this.errorMessage.set(`Action failed: ${code}. Reverted changes.`);
        this.toastMessage.set(`Failed to update (${code}). State rolled back.`);
      },
    });
  }

  retry(): void {
    this.loadSavedJobs();
  }
}
