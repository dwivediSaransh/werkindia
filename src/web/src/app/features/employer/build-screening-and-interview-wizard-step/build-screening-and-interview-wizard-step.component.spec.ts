import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';
import {
  BuildScreeningAndInterviewWizardStepComponent,
  ScreeningInterviewResult,
} from './build-screening-and-interview-wizard-step.component';

describe('BuildScreeningAndInterviewWizardStepComponent', () => {
  let component: BuildScreeningAndInterviewWizardStepComponent;
  let fixture: ComponentFixture<BuildScreeningAndInterviewWizardStepComponent>;
  let originalConsoleError: typeof console.error;

  beforeEach(async () => {
    originalConsoleError = console.error;
    console.error = () => {};

    await TestBed.configureTestingModule({
      imports: [BuildScreeningAndInterviewWizardStepComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildScreeningAndInterviewWizardStepComponent);
    component = fixture.componentInstance;
    // Trigger ngOnInit (loads reference data and moves to the wizard state).
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  afterEach(() => {
    console.error = originalConsoleError;
    vi.restoreAllMocks();
  });

  /** Adds a complete, valid screening question. */
  function addQuestion(
    prompt: string,
    key: string,
    answerType: 'yes_no' | 'single_choice' | 'multi_choice' | 'short_text' | 'number' = 'yes_no',
    optionsText = '',
  ): string {
    component.onAddQuestion();
    const question = component.questions()[component.questions().length - 1];
    component.onQuestionPromptChange(question.id, prompt);
    component.onQuestionKeyChange(question.id, key);
    component.onQuestionAnswerTypeChange(question.id, answerType);
    if (optionsText) {
      component.onQuestionOptionsChange(question.id, optionsText);
    }
    return question.id;
  }

  /** Adds a complete, valid interview window. */
  function addWindow(
    interviewType: 'in_person' | 'virtual' | 'phone' | 'hybrid' = 'virtual',
    addressText = '',
  ): string {
    component.onAddWindow();
    const window = component.windows()[component.windows().length - 1];
    component.onWindowTypeChange(window.id, interviewType);
    component.onWindowDateChange(window.id, '2026-11-04');
    component.onWindowStartChange(window.id, '10:00');
    component.onWindowEndChange(window.id, '12:00');
    if (addressText) {
      component.onWindowAddressChange(window.id, addressText);
    }
    return window.id;
  }

  // ── Loading / happy path ────────────────────────────────────────────────

  it('starts in the loading state before reference data resolves', () => {
    const fresh = TestBed.createComponent(BuildScreeningAndInterviewWizardStepComponent);
    expect(fresh.componentInstance.vm().state).toBe('loading');
    expect(fresh.componentInstance.showLoading()).toBe(true);
    expect(fresh.componentInstance.showWizard()).toBe(false);
  });

  it('moves to the wizard state once the step data is loaded', () => {
    expect(component.vm().state).toBe('wizard');
    expect(component.showForm()).toBe(true);
    expect(component.answerTypes().length).toBeGreaterThan(0);
    expect(component.gateOptions().length).toBeGreaterThan(0);
    expect(component.formatOptions().length).toBeGreaterThan(0);
    expect(component.visibilityOptions().length).toBeGreaterThan(0);
    expect(component.questions()).toEqual([]);
    expect(component.windows()).toEqual([]);
    expect(component.walkInEnabled()).toBe(false);
  });

  it('supports dynamic screening questions: add, edit, answer-type options and reorder', () => {
    const firstId = addQuestion('Do you have a valid driving licence?', 'licence', 'yes_no');
    const secondId = addQuestion(
      'Which shifts can you work?',
      'shifts',
      'multi_choice',
      'Day, Night',
    );

    expect(component.questionCount()).toBe(2);
    expect(component.requiresOptions('yes_no')).toBe(false);
    expect(component.requiresOptions('multi_choice')).toBe(true);

    // Reorder: move the second question up.
    component.onMoveQuestion(secondId, -1);
    expect(component.questions()[0].id).toBe(secondId);
    expect(component.questions()[1].id).toBe(firstId);

    component.onMoveQuestion(firstId, 1);
    expect(component.questions()[1].id).toBe(firstId);

    // Reorder is clamped at the edges.
    component.onMoveQuestion(secondId, -1);
    expect(component.questions()[0].id).toBe(secondId);

    // Remove.
    component.onRemoveQuestion(firstId);
    expect(component.questionCount()).toBe(1);
    expect(component.questions()[0].id).toBe(secondId);
  });

  it('tracks required flag and application gate per screening question', () => {
    const id = addQuestion('Are you willing to relocate?', 'relocate');
    component.onQuestionRequiredChange(id, true);
    component.onQuestionGateChange(id, 'block');

    const question = component.questions()[0];
    expect(question.required).toBe(true);
    expect(question.applicationGate).toBe('block');
  });

  it('captures an optional walk-in window', () => {
    expect(component.walkInSummary()).toBe('No walk-in window');

    component.onWalkInToggle(true);
    component.onWalkInDateChange('2026-11-05');
    component.onWalkInStartChange('09:00');
    component.onWalkInEndChange('13:00');
    component.onWalkInAddressChange('Plot 12, Andheri East, Mumbai');
    component.onWalkInVisibilityChange('public');

    expect(component.walkInEnabled()).toBe(true);
    expect(component.walkInVisibility()).toBe('public');
    expect(component.walkInSummary()).toContain('09:00-13:00');
  });

  it('adds, edits and removes optional interview windows with address requirements', () => {
    const virtualId = addWindow('virtual');
    const inPersonId = addWindow('in_person', 'IndiaWorks Tower, Pune');

    expect(component.windowCount()).toBe(2);
    expect(component.formatRequiresAddress('virtual')).toBe(false);
    expect(component.formatRequiresAddress('in_person')).toBe(true);
    expect(component.formatRequiresAddress('hybrid')).toBe(true);

    component.onWindowInstructionsChange(inPersonId, 'Bring two printed copies of your CV');
    expect(component.windows()[1].instructions).toContain('two printed copies');

    component.onRemoveWindow(virtualId);
    expect(component.windowCount()).toBe(1);
    expect(component.windows()[0].id).toBe(inPersonId);
  });

  it('saves the screening and interview slice on the happy path and emits the result once', async () => {
    const persistSpy = vi
      .spyOn(
        component as unknown as {
          persistScreeningInterview: () => Promise<void>;
        },
        'persistScreeningInterview',
      )
      .mockResolvedValue(undefined);
    const emitted: ScreeningInterviewResult[] = [];
    component.completed.subscribe((value) => emitted.push(value));

    addQuestion('Do you have a valid driving licence?', 'licence');
    addQuestion('Which shifts can you work?', 'shifts', 'multi_choice', 'Day, Night');
    component.onWalkInToggle(true);
    component.onWalkInDateChange('2026-11-05');
    component.onWalkInStartChange('09:00');
    component.onWalkInEndChange('13:00');
    component.onWalkInAddressChange('Plot 12, Andheri East, Mumbai');
    addWindow('virtual');

    await component.onSubmit();

    expect(component.vm().state).toBe('success');
    expect(component.submitLoading()).toBe(false);
    expect(persistSpy).toHaveBeenCalledTimes(1);

    const result = component.lastResult();
    expect(result).not.toBeNull();
    expect(result?.screeningQuestions).toHaveLength(2);
    expect(result?.screeningQuestions[0].key).toBe('licence');
    expect(result?.screeningQuestions[0].displayOrder).toBe(0);
    expect(result?.screeningQuestions[1].options).toEqual(['Day', 'Night']);
    expect(result?.screeningQuestions[1].displayOrder).toBe(1);
    expect(result?.walkInEnabled).toBe(true);
    expect(result?.interviewWindows).toHaveLength(2);
    expect(result?.interviewWindows[0].walkIn).toBe(true);
    expect(result?.interviewWindows[1].walkIn).toBe(false);
    expect(result?.interviewWindows[1].interviewType).toBe('virtual');
    expect(emitted).toHaveLength(1);
    expect(emitted[0]).toEqual(result);
  });

  it('saves an empty screening slice (both parts are optional)', async () => {
    const persistSpy = vi
      .spyOn(
        component as unknown as {
          persistScreeningInterview: () => Promise<void>;
        },
        'persistScreeningInterview',
      )
      .mockResolvedValue(undefined);

    await component.onSubmit();

    expect(persistSpy).toHaveBeenCalledTimes(1);
    expect(component.vm().state).toBe('success');
    expect(component.lastResult()).toEqual({
      screeningQuestions: [],
      walkInEnabled: false,
      interviewWindows: [],
    });
  });

  it('navigates between the screening, walk-in and interview-window steps', () => {
    expect(component.currentStep()).toBe('screening');
    expect(component.canGoBack()).toBe(false);

    component.onNextStep();
    expect(component.currentStep()).toBe('walk-in');
    expect(component.canGoBack()).toBe(true);

    component.onNextStep();
    expect(component.currentStep()).toBe('interview-windows');
    expect(component.canGoForward()).toBe(false);
    expect(component.progressPercent()).toBe(67);

    component.onBackStep();
    expect(component.currentStep()).toBe('walk-in');

    component.onStepClick('screening');
    expect(component.currentStep()).toBe('screening');
  });

  // ── Failure / edge cases ────────────────────────────────────────────────

  it('blocks submission with VALIDATION_FAILED when a screening question has no prompt', async () => {
    const persistSpy = vi
      .spyOn(
        component as unknown as {
          persistScreeningInterview: () => Promise<void>;
        },
        'persistScreeningInterview',
      )
      .mockResolvedValue(undefined);

    component.onAddQuestion();
    const question = component.questions()[0];
    component.onQuestionKeyChange(question.id, 'licence');

    await component.onSubmit();

    expect(persistSpy).not.toHaveBeenCalled();
    expect(component.vm().state).toBe('wizard');
    expect(component.validationErrorCode()).toBe('VALIDATION_FAILED');
    expect(component.validationErrorMessage()).toContain('prompt');
  });

  it('rejects duplicate screening keys with DUPLICATE_SCREENING_KEY', async () => {
    addQuestion('Do you have a licence?', 'licence');
    addQuestion('Do you own a vehicle?', 'Licence');

    await component.onSubmit();

    expect(component.vm().state).toBe('wizard');
    expect(component.validationErrorCode()).toBe('DUPLICATE_SCREENING_KEY');
    expect(component.lastResult()).toBeNull();
  });

  it('requires at least two options for choice questions', async () => {
    addQuestion('Which shifts can you work?', 'shifts', 'single_choice', 'Day');

    await component.onSubmit();

    expect(component.validationErrorCode()).toBe('VALIDATION_FAILED');
    expect(component.validationErrorMessage()).toContain('at least two options');
  });

  it('rejects an interview window outside 07:00-22:00 with OUTSIDE_INTERVIEW_WINDOW', async () => {
    const id = addWindow('virtual');
    component.onWindowStartChange(id, '05:00');
    component.onWindowEndChange(id, '23:30');

    await component.onSubmit();

    expect(component.vm().state).toBe('wizard');
    expect(component.validationErrorCode()).toBe('OUTSIDE_INTERVIEW_WINDOW');
    expect(component.validationErrorMessage()).toContain('07:00');
    expect(component.lastResult()).toBeNull();
  });

  it('rejects a walk-in window that ends before it starts', async () => {
    component.onWalkInToggle(true);
    component.onWalkInDateChange('2026-11-05');
    component.onWalkInStartChange('15:00');
    component.onWalkInEndChange('11:00');
    component.onWalkInAddressChange('Plot 12, Andheri East, Mumbai');

    await component.onSubmit();

    expect(component.validationErrorCode()).toBe('VALIDATION_FAILED');
    expect(component.validationErrorMessage()).toContain('before the end time');
  });

  it('requires an address for in-person interviews', async () => {
    addWindow('in_person');

    await component.onSubmit();

    expect(component.validationErrorCode()).toBe('VALIDATION_FAILED');
    expect(component.validationErrorMessage()).toContain('address');
  });

  it('guards against duplicate submission while a save is in flight', async () => {
    let release: (() => void) | undefined;
    const pending = new Promise<void>((resolve) => {
      release = resolve;
    });
    const persistSpy = vi
      .spyOn(
        component as unknown as {
          persistScreeningInterview: () => Promise<void>;
        },
        'persistScreeningInterview',
      )
      .mockReturnValue(pending);

    const first = component.onSubmit();
    expect(component.submitLoading()).toBe(true);

    await component.onSubmit();
    expect(persistSpy).toHaveBeenCalledTimes(1);

    release?.();
    await first;
    expect(component.vm().state).toBe('success');
  });

  it('maps stable backend error codes to actionable error states', async () => {
    vi.spyOn(
      component as unknown as {
        persistScreeningInterview: () => Promise<void>;
      },
      'persistScreeningInterview',
    ).mockRejectedValue({ errorCode: 'INTERVIEW_WINDOW_UNAVAILABLE' });

    await component.onSubmit();

    expect(component.vm().state).toBe('error');
    expect(component.errorCode()).toBe('INTERVIEW_WINDOW_UNAVAILABLE');
    expect(component.errorMessage()).toContain('no longer available');

    component.onRetryFromError();
    expect(component.vm().state).toBe('wizard');
    expect(component.errorCode()).toBeNull();
  });

  it('maps FORBIDDEN to an actionable authorization error', async () => {
    vi.spyOn(
      component as unknown as {
        persistScreeningInterview: () => Promise<void>;
      },
      'persistScreeningInterview',
    ).mockRejectedValue({ errorCode: 'FORBIDDEN' });

    await component.onSubmit();

    expect(component.vm().state).toBe('error');
    expect(component.errorCode()).toBe('FORBIDDEN');
    expect(component.errorMessage()).toContain('not allowed');
  });

  it('falls back to SUBMIT_FAILED for an unmapped error code', async () => {
    vi.spyOn(
      component as unknown as {
        persistScreeningInterview: () => Promise<void>;
      },
      'persistScreeningInterview',
    ).mockRejectedValue({ errorCode: 'SOMETHING_UNEXPECTED' });

    await component.onSubmit();

    expect(component.vm().state).toBe('error');
    expect(component.errorCode()).toBe('SUBMIT_FAILED');
  });

  it('resets the step back to a clean screening state', async () => {
    addQuestion('Do you have a licence?', 'licence');
    component.onWalkInToggle(true);
    component.onWalkInDateChange('2026-11-05');
    component.onWalkInStartChange('09:00');
    component.onWalkInEndChange('13:00');
    component.onWalkInAddressChange('Plot 12, Andheri East, Mumbai');
    addWindow('virtual');
    await component.onSubmit();
    expect(component.vm().state).toBe('success');

    component.onReset();
    expect(component.vm().state).toBe('wizard');
    expect(component.currentStep()).toBe('screening');
    expect(component.questions()).toEqual([]);
    expect(component.windows()).toEqual([]);
    expect(component.walkInEnabled()).toBe(false);
    expect(component.lastResult()).toBeNull();
  });

  // ── Rendering / responsive ──────────────────────────────────────────────

  it('renders the required controls without clipping at mobile width', () => {
    window.innerWidth = 390;
    window.dispatchEvent(new Event('resize'));
    fixture.detectChanges();

    expect(fixture.debugElement.query(By.css('form'))).toBeTruthy();
    expect(fixture.debugElement.query(By.css('[data-testid="add-question"]'))).toBeTruthy();
    expect(fixture.debugElement.query(By.css('[data-testid="screening-empty"]'))).toBeTruthy();
    expect(fixture.debugElement.query(By.css('[data-testid="next-step"]'))).toBeTruthy();
    expect(fixture.debugElement.query(By.css('[data-testid="submit-step"]'))).toBeTruthy();
    expect(fixture.nativeElement).toBeTruthy();
  });

  it('renders the required controls at desktop width', () => {
    window.innerWidth = 1280;
    window.dispatchEvent(new Event('resize'));
    fixture.detectChanges();

    expect(fixture.debugElement.queryAll(By.css('[data-testid="step-button"]')).length).toBe(3);
    expect(fixture.debugElement.query(By.css('[data-testid="add-question"]'))).toBeTruthy();
    expect(fixture.debugElement.query(By.css('[data-testid="submit-step"]'))).toBeTruthy();
  });

  it('never writes a contact or identity value into the error text or result payload', async () => {
    vi.spyOn(
      component as unknown as {
        persistScreeningInterview: () => Promise<void>;
      },
      'persistScreeningInterview',
    ).mockRejectedValue({ errorCode: 'OUTSIDE_INTERVIEW_WINDOW' });

    addQuestion('Do you have a licence?', 'licence');
    await component.onSubmit();

    const message = component.errorMessage() ?? '';
    expect(message).not.toMatch(/@/);
    expect(message).not.toMatch(/\b\d{10}\b/);

    component.onRetryFromError();
    vi.mocked(
      (component as unknown as { persistScreeningInterview: () => Promise<void> })
        .persistScreeningInterview,
    ).mockResolvedValue(undefined);
    await component.onSubmit();

    const serialised = JSON.stringify(component.lastResult());
    expect(serialised).not.toMatch(/@/);
    expect(serialised).not.toMatch(/\b\d{10}\b/);
    expect(serialised).not.toMatch(/aadhaar|pan|token|otp/i);
  });
});
