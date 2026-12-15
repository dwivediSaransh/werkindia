import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';
import {
  BuildScheduleAndContactPolicyWizardStepComponent,
  ScheduleContactPolicyResult,
} from './build-schedule-and-contact-policy-wizard-step.component';

describe('BuildScheduleAndContactPolicyWizardStepComponent', () => {
  let component: BuildScheduleAndContactPolicyWizardStepComponent;
  let fixture: ComponentFixture<BuildScheduleAndContactPolicyWizardStepComponent>;
  let originalConsoleError: typeof console.error;

  beforeEach(async () => {
    originalConsoleError = console.error;
    console.error = () => {};

    await TestBed.configureTestingModule({
      imports: [BuildScheduleAndContactPolicyWizardStepComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildScheduleAndContactPolicyWizardStepComponent);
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

  /** Selects a valid combination of schedule + contact policy values. */
  function selectValidPolicy(): void {
    component.onTimingSelect('full_time');
    component.onWeekdayToggle('monday');
    component.onWeekdayToggle('tuesday');
    component.onChannelToggle('call');
    component.onWindowSelect('business_hours');
  }

  // ── Loading / happy path ────────────────────────────────────────────────

  it('starts in the loading state before reference data resolves', () => {
    const fresh = TestBed.createComponent(BuildScheduleAndContactPolicyWizardStepComponent);
    expect(fresh.componentInstance.vm().state).toBe('loading');
    expect(fresh.componentInstance.showLoading()).toBe(true);
    expect(fresh.componentInstance.showWizard()).toBe(false);
  });

  it('moves to the wizard state once the step data is loaded', () => {
    expect(component.vm().state).toBe('wizard');
    expect(component.showForm()).toBe(true);
    expect(component.timingOptions().length).toBeGreaterThan(0);
    expect(component.weekdayOptions().length).toBe(7);
    expect(component.channelOptions().length).toBeGreaterThan(0);
    expect(component.windowOptions().length).toBeGreaterThan(0);
  });

  it('captures shift timing, shift times, weekdays and contact policy', () => {
    component.onTimingSelect('rotational_shift');
    expect(component.selectedTimingId()).toBe('rotational_shift');
    expect(component.requiresShiftTimes()).toBe(true);

    component.onShiftStartChange('22:00');
    component.onShiftEndChange('06:00');
    expect(component.shiftStartTime()).toBe('22:00');
    expect(component.shiftEndTime()).toBe('06:00');

    component.onWeekdayToggle('monday');
    expect(component.isWeekdaySelected('monday')).toBe(true);
    component.onWeekdayToggle('monday');
    expect(component.isWeekdaySelected('monday')).toBe(false);

    component.onChannelToggle('message');
    expect(component.isChannelSelected('message')).toBe(true);

    component.onWindowSelect('evening');
    expect(component.selectedWindowId()).toBe('evening');
    expect(component.contactWindowSummary()).toContain('17:00');
  });

  it('resolves the custom contact window from the custom start/end times', () => {
    component.onWindowSelect('custom');
    expect(component.isCustomWindow()).toBe(true);

    component.onCustomWindowStartChange('10:00');
    component.onCustomWindowEndChange('15:00');
    expect(component.activeWindow()?.startTime).toBe('10:00');
    expect(component.activeWindow()?.endTime).toBe('15:00');
  });

  it('navigates between steps and clamps progress', () => {
    expect(component.currentStep()).toBe('timing');
    expect(component.canGoBack()).toBe(false);

    component.onNextStep();
    expect(component.currentStep()).toBe('weekdays');
    expect(component.canGoBack()).toBe(true);

    component.onNextStep();
    expect(component.currentStep()).toBe('contact-policy');
    expect(component.canGoForward()).toBe(false);
    expect(component.progressPercent()).toBe(67);

    component.onBackStep();
    expect(component.currentStep()).toBe('weekdays');
  });

  it('saves the schedule and contact policy on the happy path and emits the result', async () => {
    const persistSpy = vi
      .spyOn(
        component as unknown as { persistSchedulePolicy: () => Promise<void> },
        'persistSchedulePolicy',
      )
      .mockResolvedValue(undefined);
    const emitted: ScheduleContactPolicyResult[] = [];
    component.completed.subscribe((value) => emitted.push(value));

    selectValidPolicy();
    await component.onSubmit();

    expect(component.vm().state).toBe('success');
    expect(component.submitLoading()).toBe(false);
    expect(persistSpy).toHaveBeenCalledTimes(1);

    const result = component.lastResult();
    expect(result).not.toBeNull();
    expect(result?.timingId).toBe('full_time');
    expect(result?.weekdayIds).toEqual(['monday', 'tuesday']);
    expect(result?.channelIds).toEqual(['call']);
    expect(result?.windowId).toBe('business_hours');
    expect(result?.windowStartTime).toBe('09:00');
    expect(result?.windowEndTime).toBe('18:00');
    expect(result?.maxContactsPerWeek).toBe(3);
    expect(emitted).toHaveLength(1);
    expect(emitted[0]).toEqual(result);
  });

  // ── Failure / edge cases ────────────────────────────────────────────────

  it('blocks submission with a stable VALIDATION_FAILED code when no weekday is selected', async () => {
    const persistSpy = vi
      .spyOn(
        component as unknown as { persistSchedulePolicy: () => Promise<void> },
        'persistSchedulePolicy',
      )
      .mockResolvedValue(undefined);

    component.onTimingSelect('full_time');
    component.onChannelToggle('call');
    component.onWindowSelect('business_hours');

    await component.onSubmit();

    expect(persistSpy).not.toHaveBeenCalled();
    expect(component.vm().state).toBe('wizard');
    expect(component.validationErrorCode()).toBe('VALIDATION_FAILED');
    expect(component.validationErrorMessage()).toContain('at least one weekday');
  });

  it('rejects a contact window outside the permitted hours with OUTSIDE_CONTACT_WINDOW', async () => {
    selectValidPolicy();
    component.onWindowSelect('custom');
    component.onCustomWindowStartChange('05:00');
    component.onCustomWindowEndChange('23:30');

    await component.onSubmit();

    expect(component.vm().state).toBe('wizard');
    expect(component.validationErrorCode()).toBe('OUTSIDE_CONTACT_WINDOW');
    expect(component.validationErrorMessage()).toContain('07:00');
    expect(component.lastResult()).toBeNull();
  });

  it('guards against duplicate submission while a save is in flight', async () => {
    let release: (() => void) | undefined;
    const pending = new Promise<void>((resolve) => {
      release = resolve;
    });
    const persistSpy = vi
      .spyOn(
        component as unknown as { persistSchedulePolicy: () => Promise<void> },
        'persistSchedulePolicy',
      )
      .mockReturnValue(pending);

    selectValidPolicy();
    const first = component.onSubmit();
    expect(component.submitLoading()).toBe(true);

    await component.onSubmit();
    expect(persistSpy).toHaveBeenCalledTimes(1);

    release?.();
    await first;
    expect(component.vm().state).toBe('success');
  });

  it('maps a stable backend error code to an actionable error state', async () => {
    vi.spyOn(
      component as unknown as { persistSchedulePolicy: () => Promise<void> },
      'persistSchedulePolicy',
    ).mockRejectedValue({ errorCode: 'CONTACT_REVEAL_NOT_ALLOWED' });

    selectValidPolicy();
    await component.onSubmit();

    expect(component.vm().state).toBe('error');
    expect(component.errorCode()).toBe('CONTACT_REVEAL_NOT_ALLOWED');
    expect(component.errorMessage()).toContain('not permitted');

    component.onRetryFromError();
    expect(component.vm().state).toBe('wizard');
    expect(component.errorCode()).toBeNull();
  });

  it('resets the step back to a clean timing state', async () => {
    selectValidPolicy();
    await component.onSubmit();
    expect(component.vm().state).toBe('success');

    component.onReset();
    expect(component.vm().state).toBe('wizard');
    expect(component.currentStep()).toBe('timing');
    expect(component.selectedTimingId()).toBeNull();
    expect(component.selectedWeekdayIds()).toEqual([]);
    expect(component.selectedChannelIds()).toEqual([]);
    expect(component.selectedWindowId()).toBeNull();
    expect(component.lastResult()).toBeNull();
  });

  // ── Rendering / responsive ──────────────────────────────────────────────

  it('renders the required controls without clipping at mobile width', () => {
    window.innerWidth = 390;
    window.dispatchEvent(new Event('resize'));
    fixture.detectChanges();

    expect(fixture.debugElement.query(By.css('form'))).toBeTruthy();
    expect(fixture.debugElement.queryAll(By.css('[data-testid="timing-option"]')).length).toBe(5);
    expect(fixture.debugElement.query(By.css('[data-testid="next-step"]'))).toBeTruthy();
    expect(fixture.debugElement.query(By.css('[data-testid="submit-step"]'))).toBeTruthy();
    expect(fixture.nativeElement).toBeTruthy();
  });

  it('renders the required controls at desktop width', () => {
    window.innerWidth = 1280;
    window.dispatchEvent(new Event('resize'));
    fixture.detectChanges();

    expect(fixture.debugElement.queryAll(By.css('[data-testid="step-button"]')).length).toBe(3);
    expect(fixture.debugElement.query(By.css('[data-testid="submit-step"]'))).toBeTruthy();
  });

  it('never writes a contact or identity value into the error text or result payload', async () => {
    vi.spyOn(
      component as unknown as { persistSchedulePolicy: () => Promise<void> },
      'persistSchedulePolicy',
    ).mockRejectedValue({ errorCode: 'OUTSIDE_CONTACT_WINDOW' });

    selectValidPolicy();
    await component.onSubmit();

    const message = component.errorMessage() ?? '';
    expect(message).not.toMatch(/@/);
    expect(message).not.toMatch(/\b\d{10}\b/);

    component.onRetryFromError();
    selectValidPolicy();
    await component.onSubmit();

    const serialised = JSON.stringify(component.lastResult());
    expect(serialised).not.toMatch(/@/);
    expect(serialised).not.toMatch(/\b\d{10}\b/);
    expect(serialised).not.toMatch(/aadhaar|pan|token|otp/i);
  });
});
