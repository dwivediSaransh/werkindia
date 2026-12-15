import { ComponentFixture, TestBed, fakeAsync, tick } from '@angular/core/testing';
import { Apollo } from 'apollo-angular';
import { BuildRoleSpecialisationWorkContextWizardStepComponent } from './build-role-specialisation-work-context-wizard-step.component';

describe('BuildRoleSpecialisationWorkContextWizardStepComponent', () => {
  let component: BuildRoleSpecialisationWorkContextWizardStepComponent;
  let fixture: ComponentFixture<BuildRoleSpecialisationWorkContextWizardStepComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [BuildRoleSpecialisationWorkContextWizardStepComponent],
      providers: [{ provide: Apollo, useValue: {} }],
    }).compileComponents();
    fixture = TestBed.createComponent(BuildRoleSpecialisationWorkContextWizardStepComponent);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should initialize in loading state', async () => {
    // Check initial state before change detection
    expect(component.vm().state).toBe('loading');
    expect(component.showLoading()).toBeTruthy();
  });

  it('should transition to wizard state after loading', async () => {
    const fixture = TestBed.createComponent(BuildRoleSpecialisationWorkContextWizardStepComponent);
    const component = fixture.componentInstance;
    await fixture.whenStable(); // Wait for ngOnInit to complete
    fixture.detectChanges();
    expect(component.vm().state).toBe('wizard');
    expect(component.showWizard()).toBeTruthy();
    expect(component.vm().roles.length).toBeGreaterThan(0);
  });

  it('should allow role selection', async () => {
    await fixture.whenStable();
    fixture.detectChanges();

    const roles = component.vm().roles;
    expect(roles.length).toBeGreaterThan(0);

    // Select first role
    const firstRole = roles[0];
    component.onRoleSelect(firstRole.id);
    fixture.detectChanges();

    expect(component.vm().selectedRoleId).toBe(firstRole.id);
    expect(component.selectedRole()?.name).toBe(firstRole.name); // Should have enabled forward navigation
    const canGo = component.canGoForward();
    if (!canGo) {
      throw new Error(
        `canGoForward is false. currentStep: ${component.vm().currentStep}, currentStepIndex: ${component.currentStepIndex()}, steps.length: ${component.vm().steps.length}`,
      );
    }
    expect(canGo).toBeTruthy();
  });

  it('should filter roles based on search query', async () => {
    await fixture.whenStable();
    fixture.detectChanges();

    const roles = component.vm().roles;
    expect(roles.length).toBeGreaterThan(0);

    // Search for a term that should match some roles
    component.vm.update((v) => ({ ...v, roleSearchQuery: 'Engineer' }));
    fixture.detectChanges();

    const filtered = component.filteredRoles();
    // Should have at least one match (Software Engineer, DevOps Engineer)
    expect(filtered.length).toBeGreaterThan(0);

    // All filtered roles should contain "engineer" in name or code (case insensitive)
    filtered.forEach((role) => {
      const lowerName = role.name.toLowerCase();
      const lowerCode = role.code.toLowerCase();
      const query = 'engineer';
      expect(lowerName.includes(query) || lowerCode.includes(query)).toBeTruthy();
    });
  });

  it('should allow specialisation selection after role selection', async () => {
    await fixture.whenStable();
    fixture.detectChanges();

    const roles = component.vm().roles;
    expect(roles.length).toBeGreaterThan(0);

    // Select first role
    const firstRole = roles[0];
    component.onRoleSelect(firstRole.id);
    fixture.detectChanges();

    // Should have specialisations available for this role
    const specialisations = component.filteredSpecialisations();
    expect(specialisations.length).toBeGreaterThan(0);

    // Select first specialisation
    const firstSpecialisation = specialisations[0];
    component.onSpecialisationSelect(firstSpecialisation.id);
    fixture.detectChanges();

    expect(component.vm().selectedSpecialisationId).toBe(firstSpecialisation.id);
    expect(component.selectedSpecialisation()?.name).toBe(firstSpecialisation.name); // Should have enabled forward navigation
    const canGo = component.canGoForward();
    if (!canGo) {
      throw new Error(
        `canGoForward is false. currentStep: ${component.vm().currentStep}, currentStepIndex: ${component.currentStepIndex()}, steps.length: ${component.vm().steps.length}`,
      );
    }
    expect(canGo).toBeTruthy();
  });

  it('should allow work context selection after specialisation selection', async () => {
    await fixture.whenStable();
    fixture.detectChanges();

    const roles = component.vm().roles;
    expect(roles.length).toBeGreaterThan(0);

    // Select first role
    const firstRole = roles[0];
    component.onRoleSelect(firstRole.id);
    fixture.detectChanges();

    // Select first specialisation for that role
    const specialisations = component.filteredSpecialisations();
    const firstSpecialisation = specialisations[0];
    component.onSpecialisationSelect(firstSpecialisation.id);
    fixture.detectChanges();

    // Should have work contexts available for this specialisation
    const workContexts = component.filteredWorkContexts();
    expect(workContexts.length).toBeGreaterThan(0);

    // Select first work context
    const firstWorkContext = workContexts[0];
    component.onWorkContextSelect(firstWorkContext.id);
    fixture.detectChanges();

    expect(component.vm().selectedWorkContextId).toBe(firstWorkContext.id);

    // Should be able to submit now
    expect(component.vm().selectedRoleId).not.toBeNull();
    expect(component.vm().selectedSpecialisationId).not.toBeNull();
    expect(component.vm().selectedWorkContextId).not.toBeNull();
  });

  it('should apply role template defaults when role is selected', async () => {
    await fixture.whenStable();
    fixture.detectChanges();

    const roles = component.vm().roles;
    expect(roles.length).toBeGreaterThan(0);

    // Select Software Engineer role (should be first in mock data)
    const softwareEngineerRole = roles.find((r) => r.name === 'Software Engineer');
    expect(softwareEngineerRole).toBeTruthy();

    if (softwareEngineerRole) {
      component.onRoleSelect(softwareEngineerRole.id);
      fixture.detectChanges(); // Should have role template defaults applied
      expect(component.roleTemplateDefaults()).not.toBeNull();
      const defaults = component.roleTemplateDefaults();
      expect(defaults).not.toBeNull();

      // Check that defaults contain expected values for Software Engineer
      expect(defaults?.requirements.experience).toContain('years');
      expect(defaults?.requirements.education).toContain('Bachelors');
      expect(defaults?.skills.length).toBeGreaterThan(0);
      expect(defaults?.credentials.length).toBeGreaterThan(0);
    }
  });

  it('should handle form submission with valid selections', async () => {
    await fixture.whenStable();
    fixture.detectChanges();

    const roles = component.vm().roles;
    expect(roles.length).toBeGreaterThan(0);

    // Make all required selections
    const firstRole = roles[0];
    component.onRoleSelect(firstRole.id);
    fixture.detectChanges();

    const specialisations = component.filteredSpecialisations();
    expect(specialisations.length).toBeGreaterThan(0);
    const firstSpecialisation = specialisations[0];
    component.onSpecialisationSelect(firstSpecialisation.id);
    fixture.detectChanges();

    const workContexts = component.filteredWorkContexts();
    expect(workContexts.length).toBeGreaterThan(0);
    const firstWorkContext = workContexts[0];
    component.onWorkContextSelect(firstWorkContext.id);
    fixture.detectChanges();

    // Submit the form
    await component.onSubmit();
    fixture.detectChanges();

    // Should be in success state
    expect(component.vm().state).toBe('success');
    expect(component.showSuccess()).toBeTruthy();
    expect(component.vm().submitLoading).toBeFalsy();
  });

  it('should show validation error when submitting without role selection', async () => {
    await fixture.whenStable();
    fixture.detectChanges();

    // Try to submit without selecting anything
    await component.onSubmit();
    fixture.detectChanges();

    // Should show validation error
    expect(component.vm().state).toBe('error');
    expect(component.showError()).toBeTruthy();
    expect(component.vm().errorCode).toBe('VALIDATION_FAILED');
    expect(component.vm().errorMessage).toContain('Please select a role');
  });

  it('should show validation error when submitting without specialisation selection', async () => {
    await fixture.whenStable();
    fixture.detectChanges();

    // Select role but not specialisation
    const roles = component.vm().roles;
    expect(roles.length).toBeGreaterThan(0);
    const firstRole = roles[0];
    component.onRoleSelect(firstRole.id);
    fixture.detectChanges();

    // Try to submit without specialisation
    await component.onSubmit();
    fixture.detectChanges();

    // Should show validation error
    expect(component.vm().state).toBe('error');
    expect(component.showError()).toBeTruthy();
    expect(component.vm().errorCode).toBe('VALIDATION_FAILED');
    expect(component.vm().errorMessage).toContain('Please select a specialisation');
  });

  it('should show validation error when submitting without work context selection', async () => {
    await fixture.whenStable();
    fixture.detectChanges();

    // Select role and specialisation but not work context
    const roles = component.vm().roles;
    expect(roles.length).toBeGreaterThan(0);
    const firstRole = roles[0];
    component.onRoleSelect(firstRole.id);
    fixture.detectChanges();

    const specialisations = component.filteredSpecialisations();
    expect(specialisations.length).toBeGreaterThan(0);
    const firstSpecialisation = specialisations[0];
    component.onSpecialisationSelect(firstSpecialisation.id);
    fixture.detectChanges();

    // Try to submit without work context
    await component.onSubmit();
    fixture.detectChanges();

    // Should show validation error
    expect(component.vm().state).toBe('error');
    expect(component.showError()).toBeTruthy();
    expect(component.vm().errorCode).toBe('VALIDATION_FAILED');
    expect(component.vm().errorMessage).toContain('Please select a work context');
  });

  it('should navigate between steps correctly', async () => {
    await fixture.whenStable();
    fixture.detectChanges();

    // Start at role step (index 0)
    expect(component.vm().currentStep).toBe('role');
    expect(component.currentStepIndex()).toBe(0);

    // Go to specialisation step (index 1)
    component.onNextStep();
    fixture.detectChanges();
    expect(component.vm().currentStep).toBe('specialisation');
    expect(component.currentStepIndex()).toBe(1);

    // Go to work context step (index 2)
    component.onNextStep();
    fixture.detectChanges();
    expect(component.vm().currentStep).toBe('work-context');
    expect(component.currentStepIndex()).toBe(2);

    // Go back to specialisation step (index 1)
    component.onBackStep();
    fixture.detectChanges();
    expect(component.vm().currentStep).toBe('specialisation');
    expect(component.currentStepIndex()).toBe(1);

    // Go back to role step (index 0)
    component.onBackStep();
    fixture.detectChanges();
    expect(component.vm().currentStep).toBe('role');
    expect(component.currentStepIndex()).toBe(0);
  });

  it('should handle error state and retry', async () => {
    await fixture.whenStable();
    fixture.detectChanges();

    // Simulate an error
    component.vm.update((v) => ({
      ...v,
      state: 'error',
      errorCode: 'TEST_ERROR',
      errorMessage: 'Test error message',
    }));
    fixture.detectChanges();

    expect(component.vm().state).toBe('error');
    expect(component.showError()).toBeTruthy();
    expect(component.vm().errorMessage).toBe('Test error message');

    // Retry from error
    component.onRetryFromError();
    fixture.detectChanges();

    expect(component.vm().state).toBe('wizard');
    expect(component.showWizard()).toBeTruthy();
    expect(component.vm().errorCode).toBeNull();
    expect(component.vm().errorMessage).toBeNull();
  });

  it('should reset form to initial state', async () => {
    await fixture.whenStable();
    fixture.detectChanges();

    // Make some selections
    const roles = component.vm().roles;
    expect(roles.length).toBeGreaterThan(0);
    const firstRole = roles[0];
    component.onRoleSelect(firstRole.id);
    fixture.detectChanges();

    const specialisations = component.filteredSpecialisations();
    expect(specialisations.length).toBeGreaterThan(0);
    const firstSpecialisation = specialisations[0];
    component.onSpecialisationSelect(firstSpecialisation.id);
    fixture.detectChanges();

    // Verify selections are made
    expect(component.vm().selectedRoleId).not.toBeNull();
    expect(component.vm().selectedSpecialisationId).not.toBeNull();

    // Reset form
    component.onReset();
    fixture.detectChanges();

    // Verify reset state
    expect(component.vm().selectedRoleId).toBeNull();
    expect(component.vm().selectedSpecialisationId).toBeNull();
    expect(component.vm().selectedWorkContextId).toBeNull();
    expect(component.vm().roleSearchQuery).toBe('');
    expect(component.vm().roleTemplateDefaults).toBeNull();
    expect(component.vm().currentStep).toBe('role');
    expect(component.vm().state).toBe('wizard');
  });
});
