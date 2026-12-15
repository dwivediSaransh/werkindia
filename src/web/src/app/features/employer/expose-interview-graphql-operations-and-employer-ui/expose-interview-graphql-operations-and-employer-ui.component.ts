import { Component, ChangeDetectionStrategy, OnInit, inject, signal, input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { Apollo } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';
import {
  Interview,
  GET_INTERVIEWS_QUERY,
  SCHEDULE_INTERVIEW_MUTATION,
  RESCHEDULE_INTERVIEW_MUTATION,
  CANCEL_INTERVIEW_MUTATION,
  COMPLETE_INTERVIEW_MUTATION,
  ScheduleInterviewInput,
  RescheduleInterviewInput,
  CancelInterviewInput,
  CompleteInterviewInput,
} from './interview.operations';

export type ActionModalType = 'none' | 'schedule' | 'reschedule' | 'cancel' | 'complete';

export interface InterviewWorkspaceVm {
  state: 'loading' | 'ready' | 'error';
  applicationId: string;
  organisationId: string;
  interviews: Interview[];
  activeAction: ActionModalType;
  selectedInterview: Interview | null;
  isSubmitting: boolean;
  errorCode: string | null;
  errorMessage: string | null;
}

export const INTERVIEW_TYPES = [
  { value: 'PHONE', label: 'Phone Call' },
  { value: 'VIDEO', label: 'Video Call' },
  { value: 'IN_PERSON', label: 'In-Person' },
  { value: 'WALK_IN', label: 'Walk-In' },
  { value: 'SCHEDULED', label: 'General Scheduled' },
];

export const OUTCOME_OPTIONS = [
  { value: 'PASSED', label: 'Passed / Next Round' },
  { value: 'OFFER_RECOMMENDED', label: 'Offer Recommended' },
  { value: 'FAILED', label: 'Not Selected' },
  { value: 'ON_HOLD', label: 'On Hold' },
];

@Component({
  selector: 'app-expose-interview-graphql-operations-and-employer-ui',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './expose-interview-graphql-operations-and-employer-ui.component.html',
  styleUrls: ['./expose-interview-graphql-operations-and-employer-ui.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ExposeInterviewGraphqlOperationsAndEmployerUiComponent implements OnInit {
  private readonly apollo = inject(Apollo);
  private readonly route = inject(ActivatedRoute);

  readonly routeApplicationId = input<string>('');
  readonly routeOrganisationId = input<string>('');

  readonly vm = signal<InterviewWorkspaceVm>({
    state: 'loading',
    applicationId: '',
    organisationId: '',
    interviews: [],
    activeAction: 'none',
    selectedInterview: null,
    isSubmitting: false,
    errorCode: null,
    errorMessage: null,
  });

  // Schedule form state
  scheduleType = 'VIDEO';
  scheduleStartAt = '';
  scheduleEndAt = '';
  scheduleTimezone = 'Asia/Kolkata';
  scheduleLocationText = '';
  scheduleNotes = '';

  // Reschedule form state
  rescheduleStartAt = '';
  rescheduleEndAt = '';
  rescheduleTimezone = 'Asia/Kolkata';
  rescheduleLocationText = '';
  rescheduleNotes = '';

  // Cancel form state
  cancelReason = '';

  // Complete form state
  completeOutcome = 'PASSED';
  completeNotes = '';

  readonly interviewTypes = INTERVIEW_TYPES;
  readonly outcomeOptions = OUTCOME_OPTIONS;

  async ngOnInit(): Promise<void> {
    const appId =
      this.routeApplicationId() ||
      this.route.snapshot.paramMap.get('applicationId') ||
      this.route.snapshot.queryParamMap.get('applicationId') ||
      '';

    const orgId = this.routeOrganisationId() || this.getOrganisationId();

    this.vm.update((s) => ({
      ...s,
      applicationId: appId,
      organisationId: orgId,
    }));

    if (appId && orgId) {
      await this.loadInterviews();
    } else {
      this.vm.update((s) => ({
        ...s,
        state: 'ready',
        interviews: [],
      }));
    }
  }

  async loadInterviews(): Promise<void> {
    const { applicationId, organisationId } = this.vm();
    if (!applicationId || !organisationId) return;

    this.vm.update((s) => ({ ...s, state: 'loading', errorCode: null, errorMessage: null }));

    try {
      const response = await firstValueFrom(
        this.apollo.query<{ interviews: Interview[] }>({
          query: GET_INTERVIEWS_QUERY,
          variables: { organisationId, applicationId },
          fetchPolicy: 'network-only',
        }),
      );

      this.vm.update((s) => ({
        ...s,
        state: 'ready',
        interviews: response.data?.interviews || [],
      }));
    } catch (err: unknown) {
      this.handleError(err, 'Failed to load interviews.');
    }
  }

  openScheduleModal(): void {
    this.scheduleType = 'VIDEO';
    this.scheduleStartAt = '';
    this.scheduleEndAt = '';
    this.scheduleTimezone = 'Asia/Kolkata';
    this.scheduleLocationText = '';
    this.scheduleNotes = '';
    this.vm.update((s) => ({
      ...s,
      activeAction: 'schedule',
      selectedInterview: null,
      errorCode: null,
      errorMessage: null,
    }));
  }

  openRescheduleModal(interview: Interview): void {
    this.rescheduleStartAt = interview.scheduledStartAt
      ? interview.scheduledStartAt.slice(0, 16)
      : '';
    this.rescheduleEndAt = interview.scheduledEndAt ? interview.scheduledEndAt.slice(0, 16) : '';
    this.rescheduleTimezone = interview.timezone || 'Asia/Kolkata';
    this.rescheduleLocationText = interview.locationText || '';
    this.rescheduleNotes = '';
    this.vm.update((s) => ({
      ...s,
      activeAction: 'reschedule',
      selectedInterview: interview,
      errorCode: null,
      errorMessage: null,
    }));
  }

  openCancelModal(interview: Interview): void {
    this.cancelReason = '';
    this.vm.update((s) => ({
      ...s,
      activeAction: 'cancel',
      selectedInterview: interview,
      errorCode: null,
      errorMessage: null,
    }));
  }

  openCompleteModal(interview: Interview): void {
    this.completeOutcome = 'PASSED';
    this.completeNotes = '';
    this.vm.update((s) => ({
      ...s,
      activeAction: 'complete',
      selectedInterview: interview,
      errorCode: null,
      errorMessage: null,
    }));
  }

  closeActionModal(): void {
    this.vm.update((s) => ({ ...s, activeAction: 'none', selectedInterview: null }));
  }

  async submitSchedule(): Promise<void> {
    if (this.vm().isSubmitting) return;

    if (!this.scheduleStartAt) {
      this.vm.update((s) => ({
        ...s,
        errorCode: 'VALIDATION_FAILED',
        errorMessage: 'Start time is required for scheduling an interview.',
      }));
      return;
    }

    const { organisationId, applicationId } = this.vm();
    this.vm.update((s) => ({ ...s, isSubmitting: true, errorCode: null, errorMessage: null }));

    try {
      const input: ScheduleInterviewInput = {
        organisationId,
        applicationId,
        interviewType: this.scheduleType,
        startAt: new Date(this.scheduleStartAt).toISOString(),
        endAt: this.scheduleEndAt ? new Date(this.scheduleEndAt).toISOString() : null,
        timezone: this.scheduleTimezone || null,
        locationText: this.scheduleLocationText.trim() || null,
        notes: this.scheduleNotes.trim() || null,
      };

      const result = await firstValueFrom(
        this.apollo.mutate<{ scheduleInterview: Interview }>({
          mutation: SCHEDULE_INTERVIEW_MUTATION,
          variables: { input },
        }),
      );

      const created = result.data?.scheduleInterview;
      this.vm.update((s) => ({
        ...s,
        isSubmitting: false,
        activeAction: 'none',
        interviews: created ? [...s.interviews, created] : s.interviews,
      }));
    } catch (err: unknown) {
      this.handleError(err, 'Failed to schedule interview.');
    }
  }

  async submitReschedule(): Promise<void> {
    if (this.vm().isSubmitting) return;

    const interview = this.vm().selectedInterview;
    if (!interview) return;

    if (!this.rescheduleStartAt) {
      this.vm.update((s) => ({
        ...s,
        errorCode: 'VALIDATION_FAILED',
        errorMessage: 'New start time is required to reschedule.',
      }));
      return;
    }

    const { organisationId } = this.vm();
    this.vm.update((s) => ({ ...s, isSubmitting: true, errorCode: null, errorMessage: null }));

    try {
      const input: RescheduleInterviewInput = {
        organisationId,
        interviewId: interview.id,
        startAt: new Date(this.rescheduleStartAt).toISOString(),
        endAt: this.rescheduleEndAt ? new Date(this.rescheduleEndAt).toISOString() : null,
        timezone: this.rescheduleTimezone || null,
        locationText: this.rescheduleLocationText.trim() || null,
        notes: this.rescheduleNotes.trim() || null,
      };

      const result = await firstValueFrom(
        this.apollo.mutate<{ rescheduleInterview: Interview }>({
          mutation: RESCHEDULE_INTERVIEW_MUTATION,
          variables: { input },
        }),
      );

      const updated = result.data?.rescheduleInterview;
      this.vm.update((s) => ({
        ...s,
        isSubmitting: false,
        activeAction: 'none',
        selectedInterview: null,
        interviews: updated
          ? s.interviews.map((i) => (i.id === updated.id ? updated : i))
          : s.interviews,
      }));
    } catch (err: unknown) {
      this.handleError(err, 'Failed to reschedule interview.');
    }
  }

  async submitCancel(): Promise<void> {
    if (this.vm().isSubmitting) return;

    const interview = this.vm().selectedInterview;
    if (!interview) return;

    const { organisationId } = this.vm();
    this.vm.update((s) => ({ ...s, isSubmitting: true, errorCode: null, errorMessage: null }));

    try {
      const input: CancelInterviewInput = {
        organisationId,
        interviewId: interview.id,
        reason: this.cancelReason.trim() || null,
      };

      const result = await firstValueFrom(
        this.apollo.mutate<{ cancelInterview: Interview }>({
          mutation: CANCEL_INTERVIEW_MUTATION,
          variables: { input },
        }),
      );

      const updated = result.data?.cancelInterview;
      this.vm.update((s) => ({
        ...s,
        isSubmitting: false,
        activeAction: 'none',
        selectedInterview: null,
        interviews: updated
          ? s.interviews.map((i) => (i.id === updated.id ? updated : i))
          : s.interviews,
      }));
    } catch (err: unknown) {
      this.handleError(err, 'Failed to cancel interview.');
    }
  }

  async submitComplete(): Promise<void> {
    if (this.vm().isSubmitting) return;

    const interview = this.vm().selectedInterview;
    if (!interview) return;

    const { organisationId } = this.vm();
    this.vm.update((s) => ({ ...s, isSubmitting: true, errorCode: null, errorMessage: null }));

    try {
      const input: CompleteInterviewInput = {
        organisationId,
        interviewId: interview.id,
        outcome: this.completeOutcome,
        notes: this.completeNotes.trim() || null,
      };

      const result = await firstValueFrom(
        this.apollo.mutate<{ completeInterview: Interview }>({
          mutation: COMPLETE_INTERVIEW_MUTATION,
          variables: { input },
        }),
      );

      const updated = result.data?.completeInterview;
      this.vm.update((s) => ({
        ...s,
        isSubmitting: false,
        activeAction: 'none',
        selectedInterview: null,
        interviews: updated
          ? s.interviews.map((i) => (i.id === updated.id ? updated : i))
          : s.interviews,
      }));
    } catch (err: unknown) {
      this.handleError(err, 'Failed to complete interview.');
    }
  }

  private handleError(err: unknown, fallbackMessage: string): void {
    let code = 'OPERATION_FAILED';
    let message = fallbackMessage;

    if (err && typeof err === 'object') {
      const errorObj = err as Record<string, unknown>;
      if (Array.isArray(errorObj['graphQLErrors']) && errorObj['graphQLErrors'].length > 0) {
        const gqlErr = errorObj['graphQLErrors'][0] as Record<string, unknown>;
        message = (gqlErr['message'] as string) || fallbackMessage;
        const extensions = gqlErr['extensions'] as Record<string, unknown> | undefined;
        if (extensions?.['code']) {
          code = extensions['code'] as string;
        }
      } else if (errorObj['message']) {
        message = errorObj['message'] as string;
        if (message.includes('FORBIDDEN')) code = 'FORBIDDEN';
        else if (message.includes('VALIDATION_FAILED')) code = 'VALIDATION_FAILED';
        else if (message.includes('CONFLICT')) code = 'CONFLICT';
        else if (message.includes('NOT_FOUND')) code = 'NOT_FOUND';
      }
    }

    this.vm.update((s) => ({
      ...s,
      isSubmitting: false,
      state: s.interviews.length > 0 ? 'ready' : 'error',
      errorCode: code,
      errorMessage: message,
    }));
  }

  getOrganisationId(): string {
    const queryOrg =
      this.route.snapshot.queryParamMap.get('organisationId') ??
      this.route.snapshot.queryParamMap.get('orgId');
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
      // fallback
    }
    return '11111111-1111-1111-1111-111111111111';
  }
}
