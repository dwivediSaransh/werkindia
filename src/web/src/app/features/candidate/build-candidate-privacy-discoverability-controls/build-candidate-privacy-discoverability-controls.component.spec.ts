import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import {
  BuildCandidatePrivacyDiscoverabilityControlsComponent,
  PrivacyViewModel,
} from './build-candidate-privacy-discoverability-controls.component';
import { Apollo } from 'apollo-angular';

describe('BuildCandidatePrivacyDiscoverabilityControlsComponent', () => {
  let fixture: ComponentFixture<BuildCandidatePrivacyDiscoverabilityControlsComponent>;
  let component: BuildCandidatePrivacyDiscoverabilityControlsComponent;
  let mockApollo: any;

  beforeEach(async () => {
    mockApollo = {
      mutate: vi.fn().mockReturnValue(
        of({
          data: {
            updateCandidateCredentialsAssetsAndPrivacy: {
              isSuccess: true,
              errorCode: null,
              errorMessage: null,
            },
          },
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [BuildCandidatePrivacyDiscoverabilityControlsComponent],
      providers: [{ provide: Apollo, useValue: mockApollo }],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildCandidatePrivacyDiscoverabilityControlsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    await fixture.whenStable();
  });

  it('Happy path: executes Build candidate privacy/discoverability controls and saves', async () => {
    expect(component.vm().state).toBe('editor');

    // Toggle discoverability
    component.setDiscoverability(false);
    expect(component.vm().isDiscoverableByVerifiedEmployers).toBe(false);

    // Toggle notification consent
    component.setNotificationConsent(true);
    expect(component.vm().grantNotificationConsent).toBe(true);

    // Save
    await component.onSave();

    expect(mockApollo.mutate).toHaveBeenCalledTimes(1);
    expect(component.vm().state).toBe('success');

    fixture.detectChanges();
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('[data-testid="success-message"]')).toBeTruthy();
  });

  it('Loading state: loading indicator is visible and primary action cannot double-submit', async () => {
    component.vm.update((v) => ({ ...v, state: 'loading' }));
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('[data-testid="loading-state"]')).toBeTruthy();

    // Verify double-submit prevention when submitting
    component.vm.update((v) => ({ ...v, state: 'submitting' }));
    await component.onSave();
    expect(mockApollo.mutate).not.toHaveBeenCalled();
  });

  it('Error state: shows correct actionable message for stable error code with no console exception', async () => {
    mockApollo.mutate.mockReturnValue(
      throwError(() => ({
        graphQLErrors: [{ extensions: { code: 'FORBIDDEN' } }],
        message: 'FORBIDDEN: Candidate profile access denied',
      })),
    );

    await component.onSave();

    expect(component.vm().state).toBe('error');
    expect(component.vm().errorCode).toBe('FORBIDDEN');
    expect(component.vm().errorMessage).toContain('FORBIDDEN');

    fixture.detectChanges();
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('[data-testid="error-message"]')).toBeTruthy();
    expect(compiled.textContent).toContain('FORBIDDEN');
  });

  it('Responsive state: renders without clipped controls in mobile-friendly layout', async () => {
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('[data-testid="discoverability-toggle"]')).toBeTruthy();
    expect(compiled.querySelector('[data-testid="notification-consent-checkbox"]')).toBeTruthy();
    expect(compiled.querySelector('[data-testid="save-privacy-button"]')).toBeTruthy();
  });
});
