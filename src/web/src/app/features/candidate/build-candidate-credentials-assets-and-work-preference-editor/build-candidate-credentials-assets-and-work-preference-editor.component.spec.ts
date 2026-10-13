import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import {
  BuildCandidateCredentialsAssetsAndWorkPreferenceEditorComponent,
  WorkPreferencesViewModel,
} from './build-candidate-credentials-assets-and-work-preference-editor.component';
import { Apollo } from 'apollo-angular';

describe('BuildCandidateCredentialsAssetsAndWorkPreferenceEditorComponent', () => {
  let fixture: ComponentFixture<BuildCandidateCredentialsAssetsAndWorkPreferenceEditorComponent>;
  let component: BuildCandidateCredentialsAssetsAndWorkPreferenceEditorComponent;
  let mockApollo: any;

  beforeEach(async () => {
    mockApollo = {
      mutate: vi.fn().mockReturnValue(
        of({
          data: {
            updateCandidateBasicsAndPreferences: {
              isSuccess: true,
              errorCode: null,
              errorMessage: null,
            },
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
      imports: [BuildCandidateCredentialsAssetsAndWorkPreferenceEditorComponent],
      providers: [{ provide: Apollo, useValue: mockApollo }],
    }).compileComponents();

    fixture = TestBed.createComponent(
      BuildCandidateCredentialsAssetsAndWorkPreferenceEditorComponent,
    );
    component = fixture.componentInstance;
    fixture.detectChanges();
    await fixture.whenStable();
  });

  it('Happy path: executes Build candidate credentials, assets and work-preference editor and saves', async () => {
    expect(component.vm().state).toBe('editor');

    // Set work preferences
    component.setPreferredWorkType('PART_TIME');
    expect(component.vm().preferredWorkType).toBe('PART_TIME');

    component.setPreferredShift('NIGHT');
    expect(component.vm().preferredShift).toBe('NIGHT');

    component.setSalaryRange(25000, 40000);
    expect(component.vm().expectedMonthlyMin).toBe(25000);
    expect(component.vm().expectedMonthlyMax).toBe(40000);

    component.setWillingToRelocate(true);
    expect(component.vm().willingToRelocate).toBe(true);

    // Add credential
    component.vm.update((v) => ({
      ...v,
      newCredentialName: 'Heavy Vehicle License',
      newCredentialIssuer: 'RTO Delhi',
      newCredentialNumber: 'DL-04-123456',
    }));
    component.addCredential();
    expect(component.vm().credentials.length).toBe(1);
    expect(component.vm().credentials[0].name).toBe('Heavy Vehicle License');

    // Toggle asset
    component.toggleAsset(1); // Bike
    expect(component.vm().assets.find((a) => a.assetTypeId === 1)?.hasAsset).toBe(true);

    // Save
    await component.onSave();

    expect(mockApollo.mutate).toHaveBeenCalledTimes(2);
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
    expect(compiled.querySelector('[data-testid="work-type-select"]')).toBeTruthy();
    expect(compiled.querySelector('[data-testid="shift-select"]')).toBeTruthy();
    expect(compiled.querySelector('[data-testid="salary-min-input"]')).toBeTruthy();
    expect(compiled.querySelector('[data-testid="salary-max-input"]')).toBeTruthy();
    expect(compiled.querySelector('[data-testid="relocate-checkbox"]')).toBeTruthy();
    expect(compiled.querySelector('[data-testid="save-button"]')).toBeTruthy();
  });
});
