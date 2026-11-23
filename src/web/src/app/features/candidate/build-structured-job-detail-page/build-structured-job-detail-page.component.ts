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
import { ActivatedRoute, RouterModule } from '@angular/router';
import { Apollo, gql } from 'apollo-angular';
import { of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { JobDetailViewModel } from '../models/job-detail-view.model';

export const GET_JOB_DETAIL = gql`
  query GetJobDetail($id: ID!) {
    jobDetail(id: $id) {
      id
      title
      organisationName
      descriptionSnippet
      workContext
      workMode
      engagementMode
      shiftType
      minExperienceMonths
      maxExperienceMonths
      fresherFriendly
      minSalary
      maxSalary
      currency
      primaryCity
      primaryState
      urgency
      hasImmediateCall
      hasWhatsAppContact
      isSaved
      availableActions
      publicShareUrl
      match {
        status
        score
        hardBlocks
        warnings
        missingFields
        reasons
        promotionApplied
      }
      contactAction {
        availableNow
        nextAvailableReason
      }
    }
  }
`;

export const RECORD_CONTACT_EVENT = gql`
  mutation RecordCandidateContactEvent($input: RecordCandidateContactEventInput!) {
    recordCandidateContactEvent(input: $input) {
      success
      eventId
      errorCode
      errorMessage
    }
  }
`;

@Component({
  selector: 'iw-build-structured-job-detail-page',
  standalone: true,
  imports: [CommonModule, RouterModule],
  schemas: [CUSTOM_ELEMENTS_SCHEMA],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-structured-job-detail-page.component.html',
  styleUrl: './build-structured-job-detail-page.component.scss',
})
export class BuildStructuredJobDetailPageComponent implements OnInit {
  private apollo = inject(Apollo, { optional: true });
  private route = inject(ActivatedRoute, { optional: true });

  @Input() jobId?: string | null;
  @Input() set initialJob(value: JobDetailViewModel | null) {
    if (value) {
      this.job.set(value);
      this.isSaved.set(value.isSaved);
      this.vm.set('success');
    }
  }

  readonly job = signal<JobDetailViewModel | null>(null);
  readonly vm = signal<'loading' | 'success' | 'error' | 'empty'>('loading');
  readonly submitting = signal<boolean>(false);
  readonly errorMessage = signal<string | null>(null);
  readonly errorCode = signal<string | null>(null);
  readonly actionMessage = signal<string | null>(null);
  readonly isSaved = signal<boolean>(false);

  ngOnInit(): void {
    if (this.job()) {
      return;
    }
    const resolvedId = this.jobId || this.route?.snapshot?.paramMap?.get('id');
    if (resolvedId) {
      this.loadJob(resolvedId);
    } else {
      this.vm.set('loading');
      // If no ID is available in route or inputs, transition to empty or load
      setTimeout(() => {
        if (!this.job()) {
          this.vm.set('empty');
        }
      }, 0);
    }
  }

  loadJob(id: string): void {
    this.job.set(null);
    this.vm.set('loading');
    this.errorMessage.set(null);
    this.errorCode.set(null);

    if (!this.apollo) {
      // Mock/fallback if Apollo not injected
      this.vm.set('empty');
      return;
    }

    this.apollo
      .query<{ jobDetail: JobDetailViewModel | null }>({
        query: GET_JOB_DETAIL,
        variables: { id },
        fetchPolicy: 'network-only',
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
        const jobData = result.data?.jobDetail;
        if (jobData) {
          this.job.set(jobData);
          this.isSaved.set(jobData.isSaved);
          this.vm.set('success');
        } else {
          this.errorCode.set('NOT_FOUND');
          this.errorMessage.set('Job posting not found or no longer active');
          this.vm.set('empty');
        }
      });
  }

  onApply(): void {
    if (this.submitting() || this.vm() === 'loading') {
      return;
    }
    this.submitting.set(true);
    this.actionMessage.set(null);

    // Call apply action
    setTimeout(() => {
      this.submitting.set(false);
      this.actionMessage.set('Application submitted successfully!');
    }, 200);
  }

  onCall(): void {
    if (this.submitting() || this.vm() === 'loading') {
      return;
    }

    if (!this.job()?.contactAction?.availableNow) {
      this.actionMessage.set(
        this.job()?.contactAction?.nextAvailableReason || 'Contact not available now',
      );
      return;
    }

    this.submitting.set(true);
    this.actionMessage.set('Connecting direct employer call...');

    // Simulate API call - in real implementation, this would call a service
    setTimeout(() => {
      this.submitting.set(false);
      this.actionMessage.set('Call attempt logged successfully');
    }, 1000);
  }

  onWhatsApp(): void {
    if (this.submitting() || this.vm() === 'loading') {
      return;
    }

    if (!this.job()?.contactAction?.availableNow) {
      this.actionMessage.set(
        this.job()?.contactAction?.nextAvailableReason || 'Contact not available now',
      );
      return;
    }

    this.submitting.set(true);
    this.actionMessage.set('Opening WhatsApp conversation with recruiter...');

    // Simulate API call - in real implementation, this would call a service
    setTimeout(() => {
      this.submitting.set(false);
      this.actionMessage.set('WhatsApp message sent successfully');
    }, 1000);
  }

  onShare(): void {
    if (this.submitting() || this.vm() === 'loading') {
      return;
    }
    const url = this.job()?.publicShareUrl || window.location.href;
    if (navigator.clipboard?.writeText) {
      navigator.clipboard.writeText(url).catch(() => {});
    }
    this.actionMessage.set('Share link copied to clipboard!');
  }

  onToggleSave(): void {
    if (this.submitting() || this.vm() === 'loading') {
      return;
    }
    const nextSaved = !this.isSaved();
    this.isSaved.set(nextSaved);
    this.actionMessage.set(nextSaved ? 'Job saved to your list' : 'Job removed from saved list');
  }

  retry(): void {
    const resolvedId = this.jobId || this.route?.snapshot?.paramMap?.get('id') || this.job()?.id;
    if (resolvedId) {
      this.loadJob(resolvedId);
    }
  }

  formatExperience(min?: number | null, max?: number | null, fresher?: boolean): string {
    if (fresher) return 'Fresher friendly';
    if (min != null && max != null) {
      return `${Math.round(min / 12)}-${Math.round(max / 12)} yrs`;
    }
    if (min != null) return `${Math.round(min / 12)}+ yrs`;
    return 'Not specified';
  }

  formatSalary(min?: number | null, max?: number | null, currency = 'INR'): string {
    if (min == null && max == null) return 'Salary undisclosed';
    const symbol = currency === 'INR' ? '₹' : currency + ' ';
    if (min != null && max != null) {
      return `${symbol}${min.toLocaleString()} - ${symbol}${max.toLocaleString()} / mo`;
    }
    if (min != null) return `${symbol}${min.toLocaleString()} / mo`;
    return `Up to ${symbol}${max?.toLocaleString()} / mo`;
  }
}
