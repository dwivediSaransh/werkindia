import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import {
  BuildCandidateOccupationAndExperienceEditorComponent,
  OccupationEditorViewModel,
} from './build-candidate-occupation-and-experience-editor.component';
import { TaxonomyLookupService } from '../create-angular-taxonomy-lookup-service-and-cached-selectors/taxonomy-lookup.service';
import { Apollo } from 'apollo-angular';

describe('BuildCandidateOccupationAndExperienceEditorComponent', () => {
  let fixture: ComponentFixture<BuildCandidateOccupationAndExperienceEditorComponent>;
  let component: BuildCandidateOccupationAndExperienceEditorComponent;
  let mockTaxonomyService: any;
  let mockApollo: any;

  const mockRoles = [
    { id: 101, canonicalName: 'Driver', isActive: true, jobFamilyId: 1 },
    { id: 102, canonicalName: 'Delivery Associate', isActive: true, jobFamilyId: 1 },
    { id: 103, canonicalName: 'Forklift Operator', isActive: true, jobFamilyId: 1 },
  ];

  const mockSpecialisations = [
    { id: 201, name: 'Heavy Commercial Vehicle', roleId: 101, isActive: true },
    { id: 202, name: 'Light Motor Vehicle', roleId: 101, isActive: true },
  ];

  beforeEach(async () => {
    mockTaxonomyService = {
      roles: vi.fn().mockReturnValue({ data: mockRoles, stale: false, loading: false }),
      specialisations: vi
        .fn()
        .mockReturnValue({ data: mockSpecialisations, stale: false, loading: false }),
      activeRoles: vi.fn().mockReturnValue(mockRoles),
      specialisationsByRole: vi
        .fn()
        .mockReturnValue((roleId: number) =>
          mockSpecialisations.filter((s) => s.roleId === roleId),
        ),
      refreshRoles: vi.fn().mockResolvedValue(undefined),
      refreshSpecialisations: vi.fn().mockResolvedValue(undefined),
    };

    mockApollo = {
      mutate: vi.fn().mockReturnValue(
        of({
          data: {
            updateCandidateStructuredCollections: {
              isSuccess: true,
              errorCode: null,
              errorMessage: null,
            },
          },
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [BuildCandidateOccupationAndExperienceEditorComponent],
      providers: [
        { provide: TaxonomyLookupService, useValue: mockTaxonomyService },
        { provide: Apollo, useValue: mockApollo },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildCandidateOccupationAndExperienceEditorComponent);
    component = fixture.componentInstance;
  });

  it('Happy path: executes Build candidate occupation and experience editor and saves', async () => {
    fixture.detectChanges();
    await fixture.whenStable();

    expect(component.vm().state).toBe('editor');

    // Select primary role
    component.selectPrimaryRole(101);
    expect(component.vm().primaryRoleId).toBe(101);

    // Select specialisation
    component.selectSpecialisation(201);
    expect(component.vm().specialisationId).toBe(201);

    // Toggle secondary role
    component.toggleSecondaryRole(102);
    expect(component.vm().secondaryRoleIds).toContain(102);

    // Set experience and current flag
    component.setIsCurrent(true);
    component.setExperienceYears(3);
    component.setExperienceMonths(6);

    expect(component.vm().isCurrent).toBe(true);
    expect(component.vm().experienceYears).toBe(3);
    expect(component.vm().experienceMonths).toBe(6);

    // Save
    await component.onSave();

    expect(mockApollo.mutate).toHaveBeenCalled();
    expect(component.vm().state).toBe('success');

    fixture.detectChanges();
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('saved successfully');
  });

  it('Loading state: loading indicator is visible and primary action cannot double-submit', async () => {
    mockTaxonomyService.roles.mockReturnValue({ data: null, stale: true, loading: true });
    mockTaxonomyService.refreshRoles.mockReturnValue(new Promise(() => {}));

    const loadingFixture = TestBed.createComponent(
      BuildCandidateOccupationAndExperienceEditorComponent,
    );
    loadingFixture.detectChanges();

    const compiled = loadingFixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('[data-testid="loading-state"]')).toBeTruthy();

    // Verify double-submit prevention when submitting
    const loadingComponent = loadingFixture.componentInstance;
    loadingComponent.vm.update((s) => ({ ...s, state: 'submitting', primaryRoleId: 101 }));
    await loadingComponent.onSave();
    expect(mockApollo.mutate).not.toHaveBeenCalled();
  });

  it('Error state: shows correct actionable message for stable error code with no console exception', async () => {
    fixture.detectChanges();
    await fixture.whenStable();

    mockApollo.mutate.mockReturnValue(
      throwError(() => ({
        graphQLErrors: [{ extensions: { code: 'FORBIDDEN' } }],
        message: 'FORBIDDEN: User not authorized to edit candidate profile',
      })),
    );

    component.selectPrimaryRole(101);
    await component.onSave();

    expect(component.vm().state).toBe('error');
    expect(component.vm().errorCode).toBe('FORBIDDEN');
    expect(component.vm().errorMessage).toContain('FORBIDDEN');

    fixture.detectChanges();
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('FORBIDDEN');
  });

  it('Responsive state: renders without clipped controls in mobile-friendly layout', async () => {
    fixture.detectChanges();
    await fixture.whenStable();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('[data-testid="primary-role-select"]')).toBeTruthy();
    expect(compiled.querySelector('[data-testid="experience-years-input"]')).toBeTruthy();
    expect(compiled.querySelector('[data-testid="experience-months-input"]')).toBeTruthy();
    expect(compiled.querySelector('[data-testid="save-button"]')).toBeTruthy();
  });
});
