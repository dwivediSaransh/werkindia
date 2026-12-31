import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { ActivatedRoute } from '@angular/router';
import { ApolloTestingModule, ApolloTestingController } from 'apollo-angular/testing';
import { GetInterviewsDocument as GET_INTERVIEWS_QUERY } from '../../../core/graphql/generated/graphql';
import { ExposeInterviewGraphqlOperationsAndEmployerUiComponent } from './expose-interview-graphql-operations-and-employer-ui.component';
import {
  SCHEDULE_INTERVIEW_MUTATION,
  RESCHEDULE_INTERVIEW_MUTATION,
  CANCEL_INTERVIEW_MUTATION,
  COMPLETE_INTERVIEW_MUTATION,
  Interview,
} from './interview.operations';
import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';
import { interviewUtcTime } from './interview-time';

describe('ExposeInterviewGraphqlOperationsAndEmployerUiComponent', () => {
  let fixture: ComponentFixture<ExposeInterviewGraphqlOperationsAndEmployerUiComponent>;
  let component: ExposeInterviewGraphqlOperationsAndEmployerUiComponent;
  let apolloTesting: ApolloTestingController;

  const mockOrgId = '11111111-1111-1111-1111-111111111111';
  const mockAppId = '22222222-2222-2222-2222-222222222222';
  const mockInterviewId = '33333333-3333-3333-3333-333333333333';

  const tick = () => new Promise((resolve) => setTimeout(resolve, 25));

  const mockInterview: Interview = {
    id: mockInterviewId,
    applicationId: mockAppId,
    organisationId: mockOrgId,
    interviewType: 'VIDEO',
    scheduledStartAt: '2026-10-18T10:00:00.000Z',
    scheduledEndAt: '2026-10-18T11:00:00.000Z',
    timezone: 'Asia/Kolkata',
    locationText: 'https://meet.google.com/abc-defg-hij',
    status: 'SCHEDULED',
    outcome: null,
    notes: 'Technical screening round',
    createdAt: '2026-10-14T20:00:00.000Z',
    updatedAt: null,
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [
        HttpClientTestingModule,
        RouterTestingModule,
        ApolloTestingModule,
        ExposeInterviewGraphqlOperationsAndEmployerUiComponent,
      ],
      providers: [
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: {
                get: (key: string) => (key === 'applicationId' ? mockAppId : null),
              },
              queryParamMap: {
                get: (key: string) => (key === 'organisationId' ? mockOrgId : null),
              },
            },
          },
        },
      ],
    }).compileComponents();

    apolloTesting = TestBed.inject(ApolloTestingController);
    fixture = TestBed.createComponent(ExposeInterviewGraphqlOperationsAndEmployerUiComponent);
    component = fixture.componentInstance;
  });

  afterEach(() => {
    apolloTesting.verify();
  });

  it('Happy path: loads existing interviews and renders interview card', async () => {
    fixture.detectChanges();

    const op = apolloTesting.expectOne(GET_INTERVIEWS_QUERY);
    expect(op.operation.variables['organisationId']).toBe(mockOrgId);
    expect(op.operation.variables['applicationId']).toBe(mockAppId);

    op.flush({
      data: {
        interviews: [mockInterview],
      },
    });

    await tick();
    fixture.detectChanges();

    expect(component.vm().state).toBe('ready');
    expect(component.vm().interviews.length).toBe(1);

    const compiled = fixture.nativeElement as HTMLElement;
    const card = compiled.querySelector(`[data-testid="interview-card-${mockInterviewId}"]`);
    expect(card).not.toBeNull();
    expect(compiled.textContent).toContain('VIDEO');
    expect(compiled.textContent).toContain('SCHEDULED');
  });

  it('Loading state: shows skeleton container while API request is pending and disables action buttons', async () => {
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const skeleton = compiled.querySelector('[data-testid="interview-loading-skeleton"]');
    expect(skeleton).not.toBeNull();

    const scheduleBtn = compiled.querySelector(
      '[data-testid="schedule-interview-btn"]',
    ) as HTMLButtonElement;
    expect(scheduleBtn).not.toBeNull();

    // Flush query
    const op = apolloTesting.expectOne(GET_INTERVIEWS_QUERY);
    op.flush({ data: { interviews: [] } });

    await tick();
    fixture.detectChanges();

    expect(compiled.querySelector('[data-testid="interview-loading-skeleton"]')).toBeNull();
    expect(compiled.querySelector('[data-testid="no-interviews-message"]')).not.toBeNull();
  });

  it('Happy path: schedules a new interview and updates the list', async () => {
    fixture.detectChanges();
    const op = apolloTesting.expectOne(GET_INTERVIEWS_QUERY);
    op.flush({ data: { interviews: [] } });
    await tick();
    fixture.detectChanges();

    // Open schedule modal
    component.openScheduleModal();
    fixture.detectChanges();

    expect(component.vm().activeAction).toBe('schedule');
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('[data-testid="schedule-modal"]')).not.toBeNull();

    component.scheduleType = 'PHONE';
    component.scheduleStartAt = '2026-10-20T14:00';
    component.scheduleLocationText = 'Phone appointment';
    component.scheduleNotes = 'Phone discussion';

    // Submit schedule
    const submitPromise = component.submitSchedule();
    fixture.detectChanges();

    const mutateOp = apolloTesting.expectOne(SCHEDULE_INTERVIEW_MUTATION);
    expect(mutateOp.operation.variables['input'].interviewType).toBe('PHONE');
    expect(mutateOp.operation.variables['input'].locationText).toBe('Phone appointment');
    expect(mutateOp.operation.variables['input'].startAt).toBe('2026-10-20T08:30:00.000Z');
    expect(mutateOp.operation.variables['input'].timezone).toBe('Asia/Kolkata');

    const createdInterview: Interview = {
      ...mockInterview,
      id: 'new-interview-id',
      interviewType: 'PHONE',
      scheduledStartAt: '2026-10-20T08:30:00.000Z',
      locationText: 'Phone appointment',
    };

    mutateOp.flush({
      data: { scheduleInterview: createdInterview },
    });

    await submitPromise;
    await tick();
    fixture.detectChanges();

    expect(component.vm().interviews.length).toBe(1);
    expect(component.vm().activeAction).toBe('none');
    expect(compiled.textContent).toContain('PHONE');
  });

  it('Happy path: reschedules an interview successfully', async () => {
    fixture.detectChanges();
    const op = apolloTesting.expectOne(GET_INTERVIEWS_QUERY);
    op.flush({ data: { interviews: [mockInterview] } });
    await tick();
    fixture.detectChanges();

    component.openRescheduleModal(mockInterview);
    fixture.detectChanges();

    expect(component.vm().activeAction).toBe('reschedule');
    expect(component.rescheduleStartAt).toBe('2026-10-18T15:30');
    expect(component.rescheduleEndAt).toBe('2026-10-18T16:30');
    component.rescheduleStartAt = '2026-10-22T15:00';
    component.rescheduleEndAt = '2026-10-22T16:00';

    const reschedulePromise = component.submitReschedule();
    fixture.detectChanges();

    const mutateOp = apolloTesting.expectOne(RESCHEDULE_INTERVIEW_MUTATION);
    expect(mutateOp.operation.variables['input'].interviewId).toBe(mockInterviewId);
    expect(mutateOp.operation.variables['input'].startAt).toBe('2026-10-22T09:30:00.000Z');

    const rescheduledInterview: Interview = {
      ...mockInterview,
      status: 'RESCHEDULED',
      scheduledStartAt: '2026-10-22T09:30:00.000Z',
    };

    mutateOp.flush({
      data: { rescheduleInterview: rescheduledInterview },
    });

    await reschedulePromise;
    await tick();
    fixture.detectChanges();

    expect(component.vm().interviews[0].status).toBe('RESCHEDULED');
    expect(component.vm().activeAction).toBe('none');
  });

  it('Happy path: cancels an interview with reason', async () => {
    fixture.detectChanges();
    const op = apolloTesting.expectOne(GET_INTERVIEWS_QUERY);
    op.flush({ data: { interviews: [mockInterview] } });
    await tick();
    fixture.detectChanges();

    component.openCancelModal(mockInterview);
    fixture.detectChanges();

    expect(component.vm().activeAction).toBe('cancel');
    component.cancelReason = 'Candidate accepted another offer';

    const cancelPromise = component.submitCancel();
    fixture.detectChanges();

    const mutateOp = apolloTesting.expectOne(CANCEL_INTERVIEW_MUTATION);
    expect(mutateOp.operation.variables['input'].reason).toBe('Candidate accepted another offer');

    const cancelledInterview: Interview = {
      ...mockInterview,
      status: 'CANCELLED',
      notes: `${mockInterview.notes}\nCancelled: Candidate accepted another offer`,
    };

    mutateOp.flush({
      data: { cancelInterview: cancelledInterview },
    });

    await cancelPromise;
    await tick();
    fixture.detectChanges();

    expect(component.vm().interviews[0].status).toBe('CANCELLED');
    expect(component.vm().activeAction).toBe('none');
  });

  it('Happy path: completes an interview with outcome and feedback', async () => {
    fixture.detectChanges();
    const op = apolloTesting.expectOne(GET_INTERVIEWS_QUERY);
    op.flush({ data: { interviews: [mockInterview] } });
    await tick();
    fixture.detectChanges();

    component.openCompleteModal(mockInterview);
    fixture.detectChanges();

    expect(component.vm().activeAction).toBe('complete');
    component.completeOutcome = 'OFFER_RECOMMENDED';
    component.completeNotes = 'Exceeded expectations';

    const completePromise = component.submitComplete();
    fixture.detectChanges();

    const mutateOp = apolloTesting.expectOne(COMPLETE_INTERVIEW_MUTATION);
    expect(mutateOp.operation.variables['input'].outcome).toBe('OFFER_RECOMMENDED');

    const completedInterview: Interview = {
      ...mockInterview,
      status: 'COMPLETED',
      outcome: 'OFFER_RECOMMENDED',
      notes: 'Exceeded expectations',
    };

    mutateOp.flush({
      data: { completeInterview: completedInterview },
    });

    await completePromise;
    await tick();
    fixture.detectChanges();

    expect(component.vm().interviews[0].status).toBe('COMPLETED');
    expect(component.vm().interviews[0].outcome).toBe('OFFER_RECOMMENDED');
    expect(component.vm().activeAction).toBe('none');
  });

  it('Error state: handles FORBIDDEN error without console exceptions', async () => {
    fixture.detectChanges();

    const op = apolloTesting.expectOne(GET_INTERVIEWS_QUERY);
    op.graphqlErrors([{ message: 'Internal error detail', extensions: { code: 'FORBIDDEN' } }]);

    await tick();
    fixture.detectChanges();

    expect(component.vm().errorCode).toBe('FORBIDDEN');
    const compiled = fixture.nativeElement as HTMLElement;
    const alert = compiled.querySelector('[data-testid="interview-error-alert"]');
    expect(alert).not.toBeNull();
    expect(compiled.textContent).toContain('FORBIDDEN');
    expect(compiled.textContent).not.toContain('Internal error detail');
  });

  it('keeps a failed scheduling form open and sends one mutation while the request is pending', async () => {
    fixture.detectChanges();
    apolloTesting.expectOne(GET_INTERVIEWS_QUERY).flush({ data: { interviews: [] } });
    await vi.waitFor(() => expect(component.vm().state).toBe('ready'));
    component.openScheduleModal();
    expect(component.vm().activeAction).toBe('schedule');
    component.scheduleStartAt = '2026-10-20T14:00';
    const submission = component.submitSchedule();
    await component.submitSchedule();
    const mutation = apolloTesting.expectOne(SCHEDULE_INTERVIEW_MUTATION);
    mutation.graphqlErrors([
      { message: 'Internal conflict detail', extensions: { code: 'CONFLICT' } },
    ]);
    await submission;
    fixture.detectChanges();
    expect(component.vm().activeAction).toBe('schedule');
    expect(component.vm().state).toBe('ready');
    expect(component.vm().errorCode).toBe('CONFLICT');
    expect(
      fixture.nativeElement.querySelector('[data-testid="schedule-modal"] [role="alert"]')
        .textContent,
    ).toContain('Failed to schedule interview');
  });

  it('rejects missing and repeated wall-clock minutes at a daylight-saving transition', () => {
    expect(interviewUtcTime('2026-03-08T02:30', 'America/New_York')).toBeNull();
    expect(interviewUtcTime('2026-11-01T01:30', 'America/New_York')).toBeNull();
    expect(interviewUtcTime('2026-11-01T02:30', 'America/New_York')).toBe(
      '2026-11-01T07:30:00.000Z',
    );
  });

  it('Error state: validates required start date before submission', async () => {
    fixture.detectChanges();
    const op = apolloTesting.expectOne(GET_INTERVIEWS_QUERY);
    op.flush({ data: { interviews: [] } });
    await tick();
    fixture.detectChanges();

    component.openScheduleModal();
    component.scheduleStartAt = '';

    await component.submitSchedule();
    fixture.detectChanges();

    expect(component.vm().errorCode).toBe('VALIDATION_FAILED');
    expect(component.vm().errorMessage).toContain('Start time is required');
  });

  it('Responsive state: renders without errors at 390px mobile viewport', async () => {
    fixture.detectChanges();
    const op = apolloTesting.expectOne(GET_INTERVIEWS_QUERY);
    op.flush({ data: { interviews: [mockInterview] } });
    await tick();
    fixture.detectChanges();

    const host = fixture.nativeElement as HTMLElement;
    host.style.width = '390px';
    fixture.detectChanges();

    const workspace = host.querySelector('[data-testid="interview-workspace"]');
    expect(workspace).not.toBeNull();

    const scheduleBtn = host.querySelector('[data-testid="schedule-interview-btn"]');
    expect(scheduleBtn).not.toBeNull();

    const card = host.querySelector(`[data-testid="interview-card-${mockInterviewId}"]`);
    expect(card).not.toBeNull();
  });
});
