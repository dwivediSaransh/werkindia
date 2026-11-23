import { Component, signal, inject, ChangeDetectionStrategy, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterModule } from '@angular/router';
import { Apollo, gql } from 'apollo-angular';
import { of } from 'rxjs';
import { catchError, switchMap, tap } from 'rxjs/operators';
import { FormsModule } from '@angular/forms';

export const PREPARE_APPLICATION = gql`
  mutation PrepareJobApplication($input: PrepareJobApplicationInput!) {
    prepareJobApplication(input: $input) {
      success
      isReady
      hasAlreadyApplied
      errorCode
      errorMessage
      hardBlocks
      warnings
      missingFields
      requiredJustInTimeFields
      jobTitle
      organisationId
    }
  }
`;

export const APPLY_FOR_JOB = gql`
  mutation ApplyForJob($input: ApplyToJobInput!) {
    applyToJob(input: $input) {
      success
      applicationId
      status
      isDuplicate
      errorCode
      errorMessage
    }
  }
`;

interface FieldConfig {
  key: string;
  label: string;
  type: 'text' | 'textarea' | 'select' | 'checkbox';
  options?: { value: string; label: string }[];
  required: boolean;
}

interface MissingField {
  key: string;
  label: string;
  required: boolean;
}

@Component({
  selector: 'iw-build-candidate-application-confirmation-flow',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule],
  templateUrl: './build-candidate-application-confirmation-flow.component.html',
  styleUrl: './build-candidate-application-confirmation-flow.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BuildCandidateApplicationConfirmationFlowComponent implements OnInit {
  private apollo = inject(Apollo);
  private route = inject(ActivatedRoute);

  readonly jobId = signal<string | null>(null);
  readonly vm = signal<
    'loading' | 'ready' | 'missing-fields' | 'submitting' | 'success' | 'error' | 'empty'
  >('loading');
  readonly errorMessage = signal<string | null>(null);
  readonly errorCode = signal<string | null>(null);
  readonly actionMessage = signal<string | null>(null);
  readonly submitting = signal<boolean>(false);
  readonly jobTitle = signal<string>('');
  readonly organisationId = signal<string | null>(null);
  readonly hardBlocks = signal<string[]>([]);
  readonly warnings = signal<string[]>([]);
  readonly missingFields = signal<MissingField[]>([]);
  readonly requiredJustInTimeFields = signal<string[]>([]);
  readonly formValues = signal<Record<string, string>>({});
  readonly hasAlreadyApplied = signal<boolean>(false);

  ngOnInit(): void {
    const jobIdParam = this.route.snapshot.paramMap.get('jobId');
    if (jobIdParam) {
      this.jobId.set(jobIdParam);
      this.loadJobReadiness(jobIdParam);
    } else {
      this.vm.set('empty');
    }
  }

  private loadJobReadiness(jobId: string): void {
    this.vm.set('loading');
    this.errorMessage.set(null);
    this.errorCode.set(null);

    // Get candidate profile ID from auth context (mock for now)
    const candidateProfileId = '00000000-0000-0000-0000-000000000001'; // In real app, this comes from auth service

    this.apollo
      .mutate<{ prepareJobApplication: any }>({
        mutation: PREPARE_APPLICATION,
        variables: {
          input: {
            candidateProfileId,
            jobPostingId: jobId,
            screeningAnswers: [], // No screening answers for now
          },
        },
      })
      .pipe(
        catchError((err) => {
          const code =
            err.graphQLErrors?.[0]?.extensions?.code ||
            (err.networkError ? 'NETWORK_ERROR' : 'INTERNAL_ERROR');
          this.errorCode.set(code);
          this.errorMessage.set(err.message || 'Unable to load job details');
          this.vm.set('error');
          return of(null);
        }),
      )
      .subscribe((result) => {
        if (!result) return;
        const data = result.data?.prepareJobApplication;
        if (!data) {
          this.vm.set('error');
          return;
        }

        if (!data.success) {
          this.errorCode.set(data.errorCode || 'UNKNOWN_ERROR');
          this.errorMessage.set(data.errorMessage || 'An unknown error occurred');
          this.vm.set('error');
          return;
        }

        this.jobTitle.set(data.jobTitle || '');
        this.organisationId.set(data.organisationId ? data.organisationId.toString() : null);
        this.hasAlreadyApplied.set(data.hasAlreadyApplied);
        this.hardBlocks.set(data.hardBlocks || []);
        this.warnings.set(data.warnings || []);
        this.missingFields.set(
          (data.missingFields || []).map((key: string) => ({
            key,
            label: this.formatFieldLabel(key),
            required: true,
          })),
        );
        this.requiredJustInTimeFields.set(data.requiredJustInTimeFields || []);

        if (this.hardBlocks().length > 0) {
          this.vm.set('error');
          this.errorCode.set('HARD_REQUIREMENT_MISSING');
          this.errorMessage.set(
            'You cannot apply for this job because you are missing required qualifications.',
          );
          return;
        }

        if (this.hasAlreadyApplied()) {
          this.vm.set('error');
          this.errorCode.set('ALREADY_APPLIED');
          this.errorMessage.set('You have already applied for this job.');
          return;
        }

        if (this.missingFields().length > 0) {
          this.vm.set('missing-fields');
          return;
        }

        // No missing fields, ready to apply
        this.vm.set('ready');
      });
  }

  private formatFieldLabel(key: string): string {
    // Convert snake_case or camelCase to readable label
    return key
      .replace(/_/g, ' ')
      .replace(/([a-z])([A-Z])/g, '$1 $2')
      .replace(/^./, (str) => str.toUpperCase());
  }

  onFieldChange(fieldKey: string, value: string): void {
    this.formValues.update((values) => ({
      ...values,
      [fieldKey]: value,
    }));
  }

  onSubmit(): void {
    if (this.submitting()) return;

    // Validate required fields
    for (const field of this.missingFields()) {
      if (!this.formValues()[field.key]) {
        // In a real app, we'd show field-specific errors
        this.actionMessage.set('Please fill in all required fields.');
        return;
      }
    }

    this.submitting.set(true);
    this.actionMessage.set(null);

    // Get candidate profile ID from auth context (mock for now)
    const candidateProfileId = '00000000-0000-0000-0000-000000000001';

    // Prepare apply input
    const applyInput = {
      candidateProfileId,
      jobPostingId: this.jobId(),
      source: 0, // ApplicationSource.JobFeed - assuming 0 is JobFeed
      screeningAnswers: [], // No screening answers for now
      candidateSnapshotJson: '{}', // Mock snapshot
      jobSnapshotJson: '{}', // Mock snapshot
    };

    // Add missing fields as screening answers if needed
    // In a real implementation, we would map missing fields to screening answers
    // For now, we'll just pass them as empty screening answers

    this.apollo
      .mutate<{ applyToJob: any }>({
        mutation: APPLY_FOR_JOB,
        variables: { input: applyInput },
      })
      .pipe(
        catchError((err) => {
          const code =
            err.graphQLErrors?.[0]?.extensions?.code ||
            (err.networkError ? 'NETWORK_ERROR' : 'INTERNAL_ERROR');
          this.errorCode.set(code);
          this.errorMessage.set(err.message || 'Unable to submit application');
          this.submitting.set(false);
          this.vm.set('error');
          return of(null);
        }),
      )
      .subscribe((result) => {
        this.submitting.set(false);
        if (!result) return;
        const data = result.data?.applyToJob;
        if (!data) {
          this.vm.set('error');
          return;
        }

        if (!data.success) {
          this.errorCode.set(data.errorCode || 'UNKNOWN_ERROR');
          this.errorMessage.set(data.errorMessage || 'An unknown error occurred');
          this.vm.set('error');
          return;
        }

        // Success!
        this.vm.set('success');
        this.actionMessage.set('Your application has been submitted successfully!');
      });
  }

  onRetry(): void {
    this.loadJobReadiness(this.jobId()!);
  }
}
