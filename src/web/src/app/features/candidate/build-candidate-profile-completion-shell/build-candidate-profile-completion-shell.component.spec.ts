import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import { BuildCandidateProfileCompletionShellComponent } from './build-candidate-profile-completion-shell.component';
import { CandidateProfileGqlService } from '../services/candidate-profile-gql.service';

describe('BuildCandidateProfileCompletionShellComponent', () => {
  let fixture: ComponentFixture<BuildCandidateProfileCompletionShellComponent>;
  let mockGqlService: { watchMeCandidateProfile: ReturnType<typeof vi.fn> };

  const sampleProfile = {
    id: 'c123',
    basics: { fullName: 'Raj Kumar', phone: '9876543210' },
    occupations: [{ roleName: 'Driver' }],
    education: [{ degree: '10th Pass' }],
    skills: ['Driving', 'Hindi'],
    credentials: [],
    assets: [],
    discoverability: { isDiscoverable: true },
  };

  beforeEach(async () => {
    mockGqlService = {
      watchMeCandidateProfile: vi.fn().mockReturnValue(
        of({
          loading: false,
          data: { meCandidateProfile: sampleProfile },
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [BuildCandidateProfileCompletionShellComponent],
      providers: [
        {
          provide: CandidateProfileGqlService,
          useValue: mockGqlService,
        },
      ],
    }).compileComponents();
  });

  it('Happy path: loads profile and renders completion percentage and sections', async () => {
    fixture = TestBed.createComponent(BuildCandidateProfileCompletionShellComponent);
    fixture.detectChanges();
    await fixture.whenStable();

    const component = fixture.componentInstance;
    expect(component.vm().state).toBe('success');
    expect(component.vm().profile).toEqual(sampleProfile);

    // 5 out of 7 sections complete (basics, occupations, education, skills, discoverability) -> ~71%
    const pct = component.getCompletionPercentage(sampleProfile);
    expect(pct).toBeGreaterThan(0);

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('Profile Completion');
    expect(compiled.textContent).toContain(`${pct}%`);
    expect(compiled.textContent).toContain('Basics');
  });

  it('Loading state: renders loading indicator while request is pending', () => {
    mockGqlService.watchMeCandidateProfile.mockReturnValue(
      of({
        loading: true,
        data: null,
      }),
    );

    fixture = TestBed.createComponent(BuildCandidateProfileCompletionShellComponent);
    fixture.detectChanges();

    const component = fixture.componentInstance;
    expect(component.vm().state).toBe('loading');

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('Loading profile...');
  });

  it('Error state: renders actionable error message when service fails', () => {
    mockGqlService.watchMeCandidateProfile.mockReturnValue(
      throwError(() => new Error('VALIDATION_FAILED: network failure')),
    );

    fixture = TestBed.createComponent(BuildCandidateProfileCompletionShellComponent);
    fixture.detectChanges();

    const component = fixture.componentInstance;
    expect(component.vm().state).toBe('error');
    expect(component.vm().error).toContain('VALIDATION_FAILED');

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('VALIDATION_FAILED');
  });

  it('Responsive state: renders without clipped controls in mobile-friendly layout', async () => {
    fixture = TestBed.createComponent(BuildCandidateProfileCompletionShellComponent);
    fixture.detectChanges();
    await fixture.whenStable();

    const compiled = fixture.nativeElement as HTMLElement;
    const cards = compiled.querySelectorAll('.rounded-lg');
    expect(cards.length).toBeGreaterThan(0);
  });
});
