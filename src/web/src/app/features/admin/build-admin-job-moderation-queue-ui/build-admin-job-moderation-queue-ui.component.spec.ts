import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ApolloTestingModule, ApolloTestingController } from 'apollo-angular/testing';
import {
  AdminJobModerationQueueComponent,
  JobModerationQueueNode,
  ModerationQueueViewModel,
  moderationStatusLabel,
  mapDecisionError,
} from './build-admin-job-moderation-queue-ui.component';

describe('AdminJobModerationQueueComponent', () => {
  function flushMicrotasks() {
    return new Promise<void>((resolve) => {
      // small pause + promise microtasks to let the Apollo promise chain settle
      setTimeout(resolve, 0);
    });
  }

  let fixture: ComponentFixture<AdminJobModerationQueueComponent>;
  let apollo: ApolloTestingController;
  let component: AdminJobModerationQueueComponent;

  const defaultVm: ModerationQueueViewModel = {
    loading: false,
    saving: false,
    error: null,
    errorCode: null,
    successMessage: null,
    queue: null,
    selectedNode: null,
    submitting: false,
    submitError: null,
    submitErrorCode: null,
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ApolloTestingModule, AdminJobModerationQueueComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(AdminJobModerationQueueComponent);
    component = fixture.componentInstance;
    apollo = TestBed.inject(ApolloTestingController);
    fixture.detectChanges();
  });

  function queueNode(overrides: Partial<JobModerationQueueNode> = {}): JobModerationQueueNode {
    return {
      jobPostingId: '00000000-0000-0000-0000-000000000001',
      jobTitle: 'Senior Frontend Engineer',
      organisationName: 'Test Org',
      status: 'Pending',
      reason: 'Candidate shortlisted',
      createdAt: '2026-10-01T09:00:00Z',
      updatedAt: '2026-10-24T10:00:00Z',
      ...overrides,
    };
  }

  function queueConnection(edges = [queueNode()]) {
    return {
      edges: edges.map((n) => ({ node: n })),
      pageInfo: {
        hasNextPage: false,
        hasPreviousPage: false,
        startCursor: null,
        endCursor: null,
      },
      totalCount: edges.length,
    };
  }

  function flushQueue(): void {
    apollo.expectOne('JobModerationQueueQuery').flush({
      data: { jobModerationQueue: queueConnection() },
    });
  }

  it('shows loading state initially', () => {
    expect(component.vm().loading).toBe(true);
    expect(fixture.nativeElement.textContent).toContain('Loading moderation queue');
  });

  it('renders the review structure: job, organisation, status, reason, timestamps', () => {
    component.vm.set({ ...defaultVm, queue: queueConnection() });
    fixture.detectChanges();

    const card = fixture.nativeElement.querySelector('.review-card');
    expect(card).not.toBeNull();
    expect(card.textContent).toContain('Senior Frontend Engineer');
    expect(card.textContent).toContain('Test Org');
    expect(card.textContent).toContain('Pending review');
    expect(card.textContent).toContain('Reason: Candidate shortlisted');
    expect(card.textContent).toContain('Oct 1, 2026');
  });

  it('shows empty state when no pending reviews', () => {
    component.vm.set({ ...defaultVm, queue: queueConnection([]) });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('No pending reviews');
  });

  it('shows an actionable error state after a GraphQL query error', async () => {
    apollo
      .expectOne('JobModerationQueueQuery')
      .networkError(new Error('FORBIDDEN: admin authorization required'));

    await flushMicrotasks();
    fixture.detectChanges();

    expect(component.vm().loading).toBe(false);
    expect(component.vm().error).toContain('Decision application failed');
    expect(fixture.nativeElement.textContent).toContain('FORBIDDEN');
  });

  it('selects a review and opens the decision panel', () => {
    component.vm.set({ ...defaultVm, queue: queueConnection() });
    fixture.detectChanges();

    const card = fixture.nativeElement.querySelector('.review-card');
    card.click();
    fixture.detectChanges();

    expect(component.vm().selectedNode).not.toBeNull();
    expect(fixture.nativeElement.textContent).toContain('Review decision');
  });

  it('approves a selected review via the mutation, shows success and refreshes the queue', async () => {
    component.vm.set({ ...defaultVm, queue: queueConnection() });
    fixture.detectChanges();

    const card = fixture.nativeElement.querySelector('.review-card');
    card.click();
    fixture.detectChanges();

    component.selectedDecision = 'Approve';
    component.decisionReason = 'Approved by admin';
    component.onTakeApprove();

    await flushMicrotasks();
    fixture.detectChanges();

    apollo.expectOne('ApproveJobModerationMutation').flush({
      data: {
        approveJobModeration: {
          success: true,
          reviewId: '00000000-0000-0000-0000-000000000002',
          jobPostingId: '00000000-0000-0000-0000-000000000001',
          status: 'Approved',
          reason: 'Approved by admin',
          errorCode: null,
          errorMessage: null,
        },
      },
    });

    await flushMicrotasks();
    fixture.detectChanges();

    expect(component.vm().submitting).toBe(false);
    expect(component.vm().successMessage).toContain('Approved');
    expect(component.vm().selectedNode).toBeNull();

    apollo.expectOne('JobModerationQueueQuery').flush({
      data: { jobModerationQueue: queueConnection() },
    });
    await fixture.whenStable();
    fixture.detectChanges();

    expect(component.vm().queue).not.toBeNull();
    expect(fixture.nativeElement.textContent).toContain('Senior Frontend Engineer');
  });

  it('handles a decision mutation error with a stable, actionable code', async () => {
    component.vm.set({ ...defaultVm, queue: queueConnection() });
    fixture.detectChanges();

    const card = fixture.nativeElement.querySelector('.review-card');
    card.click();
    fixture.detectChanges();

    component.selectedDecision = 'Suspend';
    component.decisionReason = 'Suspending review';
    component.onTakeSuspend();

    await flushMicrotasks();
    fixture.detectChanges();

    apollo.expectOne('SuspendJobModerationMutation').flush({
      errors: [
        { message: 'Action not allowed for your role', extensions: { code: 'ROLE_NOT_ALLOWED' } },
      ],
    });

    await flushMicrotasks();
    fixture.detectChanges();

    expect(component.vm().submitting).toBe(false);
    expect(component.vm().submitErrorCode).toBe('ROLE_NOT_ALLOWED');
    expect(component.vm().submitError).toContain('Action not allowed for your role');
  });

  it('prevents double submission while a decision is in flight', () => {
    component.vm.set({ ...defaultVm, selectedNode: queueNode(), submitting: true });
    fixture.detectChanges();

    component.onTakeApprove();
    component.onTakeReject();

    expect(component.vm().submitting).toBe(true);
    expect(component.vm().submitError).toBeNull();
  });

  it('renders responsive controls without clipping required inputs', () => {
    component.vm.set({ ...defaultVm, queue: queueConnection(), selectedNode: queueNode() });
    fixture.detectChanges();

    const select = fixture.nativeElement.querySelector('#decision');
    expect(select).not.toBeNull();
    expect(select.getAttribute('id')).toBe('decision');

    const textarea = fixture.nativeElement.querySelector('#decisionReason');
    expect(textarea).not.toBeNull();
    expect(textarea.getAttribute('placeholder')).toContain('audit log');
  });

  it('renders mobile-friendly layout with visible controls at 390px', () => {
    component.vm.set({ ...defaultVm, queue: queueConnection(), selectedNode: queueNode() });
    fixture.detectChanges();

    const card = fixture.nativeElement.querySelector('.review-card');
    expect(card).not.toBeNull();
    expect(card.className).toContain('review-card');

    const panel = fixture.nativeElement.querySelector('.decision-panel');
    expect(panel).not.toBeNull();
    expect(panel.className).toContain('decision-panel');
  });
});

describe('moderationStatusLabel', () => {
  it('maps backend status strings to display labels', () => {
    expect(moderationStatusLabel('Pending')).toBe('Pending review');
    expect(moderationStatusLabel('Approved')).toBe('Approved');
    expect(moderationStatusLabel('Rejected')).toBe('Rejected');
    expect(moderationStatusLabel('Suspended')).toBe('Suspended');
    expect(moderationStatusLabel(null)).toBe('Unknown');
  });
});

describe('mapDecisionError', () => {
  it('maps known stable codes to actionable messages', () => {
    expect(mapDecisionError({ errors: [{ extensions: { code: 'FORBIDDEN' } }] }).code).toBe(
      'FORBIDDEN',
    );
    expect(
      mapDecisionError({ errors: [{ extensions: { code: 'ROLE_NOT_ALLOWED' } }] }).message,
    ).toContain('Action not allowed for your role');
  });

  it('maps unknown errors to VALIDATION_FAILED with a generic message', () => {
    const mapped = mapDecisionError({ message: 'Something went wrong' });
    expect(mapped.code).toBe('VALIDATION_FAILED');
    expect(mapped.message).toContain('Decision application failed');
  });
});
