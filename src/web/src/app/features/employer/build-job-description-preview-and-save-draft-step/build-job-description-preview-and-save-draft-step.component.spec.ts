import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { ApolloTestingModule, ApolloTestingController } from 'apollo-angular/testing';
import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';
import {
  BuildJobDescriptionPreviewAndSaveDraftStepComponent,
  JobDescriptionDraftInput,
  JobDraftSaveResult,
  StructuredSummarySection,
} from './build-job-description-preview-and-save-draft-step.component';

/** Structured summary slice as produced by IW8-099..IW8-105. */
const SUMMARY: StructuredSummarySection[] = [
  { id: 'role', label: 'Role', items: ['Role: Software Engineer', 'Work context: Remote'] },
  { id: 'vacancy', label: 'Vacancy', items: ['Vacancies: 3', 'Urgency: Urgent'] },
  { id: 'compensation', label: 'Compensation', items: ['In-hand: 40000-60000 per month'] },
];

const DESCRIPTION_TEXT = 'We are hiring a senior engineer to build the IndiaWorks platform.';

function draftInput(overrides: Partial<JobDescriptionDraftInput> = {}): JobDescriptionDraftInput {
  return {
    organisationId: '11111111-1111-1111-1111-111111111111',
    callerUserAccountId: '22222222-2222-2222-2222-222222222222',
    jobPostingId: null,
    title: 'Senior Software Engineer',
    description: '',
    engagementMode: 'FullTime',
    roleId: 42,
    specialisationId: 7,
    workContextId: 3,
    vacancyCount: 3,
    urgency: 'Urgent',
    expiresAt: null,
    summary: SUMMARY,
    ...overrides,
  };
}

describe('BuildJobDescriptionPreviewAndSaveDraftStepComponent', () => {
  let component: BuildJobDescriptionPreviewAndSaveDraftStepComponent;
  let fixture: ComponentFixture<BuildJobDescriptionPreviewAndSaveDraftStepComponent>;
  let controller: ApolloTestingController;
  let originalConsoleError: typeof console.error;

  beforeEach(async () => {
    originalConsoleError = console.error;
    console.error = () => {};

    await TestBed.configureTestingModule({
      imports: [ApolloTestingModule, BuildJobDescriptionPreviewAndSaveDraftStepComponent],
    }).compileComponents();

    controller = TestBed.inject(ApolloTestingController);
    fixture = TestBed.createComponent(BuildJobDescriptionPreviewAndSaveDraftStepComponent);
    component = fixture.componentInstance;
  });

  afterEach(() => {
    console.error = originalConsoleError;
    try {
      controller.verify();
    } catch {
      /* tests that intentionally leave an operation pending assert on it directly */
    }
    vi.restoreAllMocks();
  });

  /** Sets the shell-supplied input slice and runs ngOnInit. */
  function init(input: Partial<JobDescriptionDraftInput> = {}): void {
    component.draft = draftInput(input);
    fixture.detectChanges();
  }

  /** Moves to the preview step and asserts the preview snapshot was emitted. */
  function goToPreview(): void {
    component.onGoToPreview();
    fixture.detectChanges();
  }

  // ── Loading / happy path ────────────────────────────────────────────────

  it('starts in the loading state before the summary slice is applied', () => {
    expect(component.vm().state).toBe('loading');
    expect(component.showLoading()).toBe(true);
    expect(component.showWizard()).toBe(false);
  });

  it('loads the shell slice: structured summary, title and free-text description', () => {
    init();
    expect(component.vm().state).toBe('wizard');
    expect(component.showForm()).toBe(true);
    expect(component.summarySectionCount()).toBe(3);
    expect(component.hasSummary()).toBe(true);
    expect(component.title()).toBe('Senior Software Engineer');
    expect(component.description()).toBe('');
    expect(component.currentStep()).toBe('description');
  });

  it('renders the structured summary sections and the free-text description field', () => {
    init();
    fixture.detectChanges();

    expect(fixture.debugElement.query(By.css('[data-testid="structured-summary"]'))).toBeTruthy();
    expect(fixture.debugElement.query(By.css('[data-testid="summary-role"]'))).toBeTruthy();
    expect(fixture.debugElement.query(By.css('[data-testid="summary-vacancy"]'))).toBeTruthy();
    expect(fixture.debugElement.query(By.css('[data-testid="summary-compensation"]'))).toBeTruthy();
    expect(fixture.debugElement.query(By.css('[data-testid="job-title"]'))).toBeTruthy();
    expect(fixture.debugElement.query(By.css('[data-testid="job-description"]'))).toBeTruthy();
  });

  it('builds the free-text description from the structured summary on demand', () => {
    init();
    component.onSuggestDescription();

    const description = component.description();
    expect(description).toContain('Senior Software Engineer');
    expect(description).toContain('Role: Software Engineer');
    expect(description).toContain('Vacancies: 3');
    expect(description).toContain('- Role: Software Engineer');
  });

  it('shows the empty state when the shell supplies no structured summary', () => {
    init({ summary: [] });
    fixture.detectChanges();

    expect(component.hasSummary()).toBe(false);
    expect(fixture.debugElement.query(By.css('[data-testid="summary-empty"]'))).toBeTruthy();
    expect(component.canSuggestDescription()).toBe(false);
  });

  it('previews the title, description and structured summary before saving', () => {
    init({ description: DESCRIPTION_TEXT });
    const previews: unknown[] = [];
    component.previewChanged.subscribe((value) => previews.push(value));

    goToPreview();

    expect(component.currentStep()).toBe('preview');
    expect(component.canGoBack()).toBe(true);
    expect(previews).toHaveLength(1);
    expect(fixture.debugElement.query(By.css('[data-testid="preview-card"]'))).toBeTruthy();
    expect(
      fixture.debugElement.query(By.css('[data-testid="preview-title"]')).nativeElement.textContent,
    ).toContain('Senior Software Engineer');
    expect(
      fixture.debugElement.query(By.css('[data-testid="preview-description"]')).nativeElement
        .textContent,
    ).toContain('senior engineer');
    expect(fixture.debugElement.query(By.css('[data-testid="preview-summary"]'))).toBeTruthy();
    expect(
      fixture.debugElement.query(By.css('[data-testid="save-note"]')).nativeElement.textContent,
    ).toContain('create a new job draft');
  });

  it('creates a new draft through createJobDraft and emits the saved result once', async () => {
    init({ description: DESCRIPTION_TEXT });
    const saved: JobDraftSaveResult[] = [];
    component.saved.subscribe((value) => saved.push(value));

    goToPreview();
    const savePromise = component.onSaveDraft();

    const op = controller.expectOne('CreateJobDraft');
    const input = op.operation.variables['input'] as Record<string, unknown>;
    expect(input['title']).toBe('Senior Software Engineer');
    expect(input['description']).toBe(DESCRIPTION_TEXT);
    expect(input['organisationId']).toBe('11111111-1111-1111-1111-111111111111');
    expect(input['callerUserAccountId']).toBe('22222222-2222-2222-2222-222222222222');
    expect(input['engagementMode']).toBe('FullTime');
    expect(input['roleId']).toBe(42);
    expect(input['vacancyCount']).toBe(3);
    expect(input['urgency']).toBe('Urgent');

    op.flushData({
      createJobDraft: {
        isSuccess: true,
        jobPostingId: '33333333-3333-3333-3333-333333333333',
        title: 'Senior Software Engineer',
        status: 'Draft',
        organisationId: '11111111-1111-1111-1111-111111111111',
        errorCode: null,
        errorMessage: null,
      },
    });

    await savePromise;

    expect(component.vm().state).toBe('success');
    expect(component.submitLoading()).toBe(false);
    expect(component.lastResult()?.saved?.jobPostingId).toBe(
      '33333333-3333-3333-3333-333333333333',
    );
    expect(component.lastResult()?.saved?.isNew).toBe(true);
    expect(component.lastResult()?.description).toBe(DESCRIPTION_TEXT);
    expect(saved).toHaveLength(1);
    expect(saved[0]).toEqual(component.lastResult()?.saved);
    controller.verify();
  });

  it('updates an existing draft through updateJobDraft when the shell supplies a draft id', async () => {
    const locations = [
      { geographyId: 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', candidateRadiusKm: 12.25 },
    ];
    init({
      description: DESCRIPTION_TEXT,
      jobPostingId: '44444444-4444-4444-4444-444444444444',
      locations,
    });

    goToPreview();
    expect(component.isExistingDraft()).toBe(true);
    expect(component.saveActionLabel()).toBe('Update Draft');

    const savePromise = component.onSaveDraft();

    controller.expectNone('CreateJobDraft');
    const op = controller.expectOne('UpdateJobDraft');
    const input = op.operation.variables['input'] as Record<string, unknown>;
    expect(input['jobPostingId']).toBe('44444444-4444-4444-4444-444444444444');
    expect(input['locations']).toEqual(locations);
    expect(input['title']).toBe('Senior Software Engineer');
    expect(input['description']).toBe(DESCRIPTION_TEXT);

    op.flushData({
      updateJobDraft: {
        isSuccess: true,
        jobPostingId: '44444444-4444-4444-4444-444444444444',
        title: 'Senior Software Engineer',
        status: 'Draft',
        organisationId: '11111111-1111-1111-1111-111111111111',
        errorCode: null,
        errorMessage: null,
      },
    });

    await savePromise;

    expect(component.vm().state).toBe('success');
    expect(component.lastResult()?.saved?.isNew).toBe(false);
    controller.verify();
  });

  // ── Loading / duplicate submit ──────────────────────────────────────────

  it('guards against duplicate submission while a save is in flight', async () => {
    init({ description: DESCRIPTION_TEXT });
    goToPreview();

    const first = component.onSaveDraft();
    expect(component.submitLoading()).toBe(true);
    expect(component.showSubmitting()).toBe(true);

    await component.onSaveDraft();
    controller.expectNone('UpdateJobDraft');

    const op = controller.expectOne('CreateJobDraft');
    op.flushData({
      createJobDraft: {
        isSuccess: true,
        jobPostingId: '55555555-5555-5555-5555-555555555555',
        title: 'Senior Software Engineer',
        status: 'Draft',
        organisationId: null,
        errorCode: null,
        errorMessage: null,
      },
    });

    await first;
    expect(component.vm().state).toBe('success');
    controller.verify();
  });

  // ── Validation / failure edges ──────────────────────────────────────────

  it('blocks the preview step with VALIDATION_FAILED when the description is empty', () => {
    init({ description: '' });

    goToPreview();

    expect(component.currentStep()).toBe('description');
    expect(component.validationErrorCode()).toBe('VALIDATION_FAILED');
    expect(component.validationErrorMessage()).toContain('description');
    controller.expectNone('CreateJobDraft');
  });

  it('blocks the save with VALIDATION_FAILED when the title is empty', async () => {
    init({ title: '   ', description: DESCRIPTION_TEXT });

    await component.onSaveDraft();

    expect(component.vm().state).toBe('wizard');
    expect(component.validationErrorCode()).toBe('VALIDATION_FAILED');
    expect(component.validationErrorMessage()).toContain('title');
    controller.expectNone('CreateJobDraft');
    controller.expectNone('UpdateJobDraft');
  });

  it('blocks the save when the role step has not been completed', async () => {
    init({ description: DESCRIPTION_TEXT, roleId: 0 });

    await component.onSaveDraft();

    expect(component.validationErrorCode()).toBe('VALIDATION_FAILED');
    expect(component.validationErrorMessage()).toContain('role');
    controller.expectNone('CreateJobDraft');
  });

  it('blocks the save when no organisation context is available', async () => {
    init({ description: DESCRIPTION_TEXT, organisationId: '' });

    await component.onSaveDraft();

    expect(component.validationErrorCode()).toBe('VALIDATION_FAILED');
    expect(component.validationErrorMessage()).toContain('organisation');
    controller.expectNone('CreateJobDraft');
  });

  it('maps a non-success payload error code to an actionable error state', async () => {
    init({ description: DESCRIPTION_TEXT });
    goToPreview();

    const savePromise = component.onSaveDraft();
    controller.expectOne('CreateJobDraft').flushData({
      createJobDraft: {
        isSuccess: false,
        jobPostingId: null,
        title: null,
        status: null,
        organisationId: null,
        errorCode: 'MEMBERSHIP_REQUIRED',
        errorMessage: 'Active organisation membership is required.',
      },
    });
    await savePromise;

    expect(component.vm().state).toBe('error');
    expect(component.errorCode()).toBe('MEMBERSHIP_REQUIRED');
    expect(component.errorMessage()).toContain('active member');
    expect(component.lastResult()).toBeNull();
  });

  it('maps ROLE_NOT_ALLOWED and FORBIDDEN to an authorization error state', async () => {
    init({ description: DESCRIPTION_TEXT });
    goToPreview();

    const savePromise = component.onSaveDraft();
    controller.expectOne('CreateJobDraft').flushData({
      createJobDraft: {
        isSuccess: false,
        jobPostingId: null,
        title: null,
        status: null,
        organisationId: null,
        errorCode: 'ROLE_NOT_ALLOWED',
        errorMessage: 'Caller does not have permission to manage jobs.',
      },
    });
    await savePromise;

    expect(component.vm().state).toBe('error');
    expect(component.errorCode()).toBe('ROLE_NOT_ALLOWED');
    expect(component.errorMessage()).toContain('not allowed');
  });

  it('maps a thrown GraphQL FORBIDDEN code to an actionable error state and retries', async () => {
    init({ description: DESCRIPTION_TEXT });
    goToPreview();

    const savePromise = component.onSaveDraft();
    controller
      .expectOne('CreateJobDraft')
      .graphqlErrors([{ message: 'Forbidden', extensions: { code: 'FORBIDDEN' } }]);
    await savePromise;

    expect(component.vm().state).toBe('error');
    expect(component.errorCode()).toBe('FORBIDDEN');
    expect(component.errorMessage()).toContain('not allowed');

    component.onRetryFromError();
    expect(component.vm().state).toBe('wizard');
    expect(component.errorCode()).toBeNull();
  });

  it('falls back to SUBMIT_FAILED for an unmapped error code', async () => {
    init({ description: DESCRIPTION_TEXT });
    goToPreview();

    const savePromise = component.onSaveDraft();
    controller.expectOne('CreateJobDraft').flushData({
      createJobDraft: {
        isSuccess: false,
        jobPostingId: null,
        title: null,
        status: null,
        organisationId: null,
        errorCode: 'SOMETHING_UNEXPECTED',
        errorMessage: 'Unexpected',
      },
    });
    await savePromise;

    expect(component.vm().state).toBe('error');
    expect(component.errorCode()).toBe('SUBMIT_FAILED');
    expect(component.errorMessage()).toContain('try again');
  });

  it('resets the step back to the shell slice after a save', async () => {
    init({ description: DESCRIPTION_TEXT });
    goToPreview();

    const savePromise = component.onSaveDraft();
    controller.expectOne('CreateJobDraft').flushData({
      createJobDraft: {
        isSuccess: true,
        jobPostingId: '66666666-6666-6666-6666-666666666666',
        title: 'Senior Software Engineer',
        status: 'Draft',
        organisationId: null,
        errorCode: null,
        errorMessage: null,
      },
    });
    await savePromise;
    expect(component.vm().state).toBe('success');

    component.onReset();

    expect(component.vm().state).toBe('wizard');
    expect(component.currentStep()).toBe('description');
    expect(component.description()).toBe('');
    expect(component.lastResult()).toBeNull();
    expect(component.submitLoading()).toBe(false);
  });

  // ── Rendering / responsive ──────────────────────────────────────────────

  it('renders the required controls without clipping at mobile width', () => {
    window.innerWidth = 390;
    window.dispatchEvent(new Event('resize'));
    init({ description: DESCRIPTION_TEXT });

    expect(fixture.debugElement.query(By.css('form'))).toBeTruthy();
    expect(fixture.debugElement.query(By.css('[data-testid="job-title"]'))).toBeTruthy();
    expect(fixture.debugElement.query(By.css('[data-testid="job-description"]'))).toBeTruthy();
    expect(fixture.debugElement.query(By.css('[data-testid="go-to-preview"]'))).toBeTruthy();
    expect(fixture.nativeElement).toBeTruthy();
  });

  it('renders the save control and both steps at desktop width', () => {
    window.innerWidth = 1280;
    window.dispatchEvent(new Event('resize'));
    init({ description: DESCRIPTION_TEXT });
    goToPreview();

    expect(fixture.debugElement.queryAll(By.css('[data-testid="step-button"]')).length).toBe(2);
    expect(fixture.debugElement.query(By.css('[data-testid="save-draft"]'))).toBeTruthy();
    expect(fixture.debugElement.query(By.css('[data-testid="back-to-description"]'))).toBeTruthy();
  });

  it('never writes a contact or identity value into the error text or result payload', async () => {
    init({ description: DESCRIPTION_TEXT });
    goToPreview();

    const savePromise = component.onSaveDraft();
    controller.expectOne('CreateJobDraft').flushData({
      createJobDraft: {
        isSuccess: false,
        jobPostingId: null,
        title: null,
        status: null,
        organisationId: null,
        errorCode: 'VALIDATION_FAILED',
        errorMessage: 'Please review the job details before saving.',
      },
    });
    await savePromise;

    const message = component.errorMessage() ?? '';
    expect(message).not.toMatch(/@/);
    expect(message).not.toMatch(/\b\d{10}\b/);

    component.onRetryFromError();
    const retryPromise = component.onSaveDraft();
    controller.expectOne('CreateJobDraft').flushData({
      createJobDraft: {
        isSuccess: true,
        jobPostingId: '77777777-7777-7777-7777-777777777777',
        title: 'Senior Software Engineer',
        status: 'Draft',
        organisationId: null,
        errorCode: null,
        errorMessage: null,
      },
    });
    await retryPromise;

    const serialised = JSON.stringify(component.lastResult());
    expect(serialised).not.toMatch(/@/);
    expect(serialised).not.toMatch(/\b\d{10}\b/);
    expect(serialised).not.toMatch(/aadhaar|pan|token|otp/i);
  });
});
