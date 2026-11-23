import {
  Component,
  ChangeDetectionStrategy,
  Input,
  Output,
  EventEmitter,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Apollo, gql } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';
import { AuthSessionStore } from '../../../core/auth/auth-session.store';

const DETAILS = gql`
  query JobPublicationDetails($jobPostingId: UUID!, $organisationId: UUID!) {
    jobPublicationDetails(jobPostingId: $jobPostingId, organisationId: $organisationId) {
      geographyId
      monthlySalaryMin
      monthlySalaryMax
      hasActivePlan
    }
    geographies(type: CITY) {
      id
      name
      parentName
    }
  }
`;
const TERMS = gql`
  mutation SaveJobTerms($input: JobTermsRequestInput!) {
    saveJobTerms(input: $input) {
      isSuccess
      errorCode
      errorMessage
    }
  }
`;
const PLAN = gql`
  mutation ActivateFreeEvaluation($organisationId: UUID!) {
    activateFreeEvaluation(organisationId: $organisationId) {
      isSuccess
      errorCode
      errorMessage
    }
  }
`;
const PUBLISH = gql`
  mutation PublishJob($input: JobLifecycleInput!) {
    publishJob(input: $input) {
      isSuccess
      status
      errorCode
      errorMessage
    }
  }
`;
const PAUSE = gql`
  mutation PauseJob($input: JobLifecycleInput!) {
    pauseJob(input: $input) {
      isSuccess
      status
      errorCode
      errorMessage
    }
  }
`;
const RESUME = gql`
  mutation ResumeJob($input: JobLifecycleInput!) {
    resumeJob(input: $input) {
      isSuccess
      status
      errorCode
      errorMessage
    }
  }
`;
const CLOSE = gql`
  mutation CloseJob($input: JobLifecycleInput!) {
    closeJob(input: $input) {
      isSuccess
      status
      errorCode
      errorMessage
    }
  }
`;
interface ActionResult {
  isSuccess: boolean;
  errorCode?: string;
  errorMessage?: string;
}
@Component({
  selector: 'iw-job-publication',
  standalone: true,
  imports: [FormsModule],
  templateUrl: './job-publication.component.html',
  styleUrl: './job-publication.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class JobPublicationComponent implements OnInit {
  @Input({ required: true }) jobId = '';
  @Input({ required: true }) organisationId = '';
  @Input({ required: true }) status = '';
  @Output() updated = new EventEmitter<void>();
  private readonly apollo = inject(Apollo);
  private readonly session = inject(AuthSessionStore);
  readonly cities = signal<Array<{ id: string; name: string; parentName: string | null }>>([]);
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly message = signal<string | null>(null);
  readonly hasPlan = signal(false);
  geographyId = '';
  monthlySalaryMin: number | null = null;
  monthlySalaryMax: number | null = null;
  ngOnInit(): void {
    void this.load();
  }
  async load(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      const r = await firstValueFrom(
        this.apollo.query<{
          jobPublicationDetails: {
            geographyId: string | null;
            monthlySalaryMin: number | null;
            monthlySalaryMax: number | null;
            hasActivePlan: boolean;
          } | null;
          geographies: Array<{ id: string; name: string; parentName: string | null }>;
        }>({
          query: DETAILS,
          variables: { jobPostingId: this.jobId, organisationId: this.organisationId },
          fetchPolicy: 'network-only',
        }),
      );
      if (!r.data?.jobPublicationDetails || r.error) throw new Error();
      const d = r.data.jobPublicationDetails;
      this.cities.set(r.data.geographies);
      this.geographyId = d.geographyId ?? '';
      this.monthlySalaryMin = d.monthlySalaryMin;
      this.monthlySalaryMax = d.monthlySalaryMax;
      this.hasPlan.set(d.hasActivePlan);
    } catch {
      this.error.set('Unable to load publication details. Please retry.');
    } finally {
      this.busy.set(false);
    }
  }
  private async mutation(query: any, variables: object, key: string): Promise<void> {
    const r = await firstValueFrom(
      this.apollo.mutate<Record<string, ActionResult>>({ mutation: query, variables }),
    );
    const payload = r.data?.[key];
    if (r.error || !payload?.isSuccess)
      throw new Error(payload?.errorMessage ?? 'Unable to complete this action. Please retry.');
  }
  async activate(): Promise<void> {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.mutation(PLAN, { organisationId: this.organisationId }, 'activateFreeEvaluation');
      this.hasPlan.set(true);
      this.message.set('Free evaluation activated. Job-slot limits apply.');
    } catch (e) {
      this.error.set((e as Error).message);
    } finally {
      this.busy.set(false);
    }
  }
  async publish(): Promise<void> {
    if (this.busy()) return;
    if (
      !this.geographyId ||
      !this.monthlySalaryMin ||
      !this.monthlySalaryMax ||
      this.monthlySalaryMin <= 0 ||
      this.monthlySalaryMax < this.monthlySalaryMin
    ) {
      this.error.set('Choose a city and enter a valid positive monthly salary range.');
      return;
    }
    this.busy.set(true);
    this.error.set(null);
    this.message.set(null);
    const input = {
      jobPostingId: this.jobId,
      organisationId: this.organisationId,
      callerUserAccountId: this.session.userId(),
    };
    try {
      await this.mutation(
        TERMS,
        {
          input: {
            ...input,
            geographyId: this.geographyId,
            monthlySalaryMin: this.monthlySalaryMin,
            monthlySalaryMax: this.monthlySalaryMax,
          },
        },
        'saveJobTerms',
      );
      await this.mutation(PUBLISH, { input }, 'publishJob');
      this.message.set('Job published. Candidates can now find it in job search.');
      this.updated.emit();
    } catch (e) {
      this.error.set((e as Error).message);
    } finally {
      this.busy.set(false);
    }
  }
  async transition(action: 'pause' | 'resume' | 'close'): Promise<void> {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.mutation(
        { pause: PAUSE, resume: RESUME, close: CLOSE }[action],
        {
          input: {
            jobPostingId: this.jobId,
            organisationId: this.organisationId,
            callerUserAccountId: this.session.userId(),
          },
        },
        action + 'Job',
      );
      this.updated.emit();
    } catch (e) {
      this.error.set((e as Error).message);
    } finally {
      this.busy.set(false);
    }
  }
}
