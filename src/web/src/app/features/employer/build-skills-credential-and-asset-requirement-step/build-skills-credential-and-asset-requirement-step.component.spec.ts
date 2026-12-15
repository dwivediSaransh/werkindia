import { ComponentFixture, TestBed } from '@angular/core/testing';
import { BuildSkillsCredentialAndAssetRequirementStepComponent } from './build-skills-credential-and-asset-requirement-step.component';
import { FormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { ApolloTestingModule } from 'apollo-angular/testing';
import 'zone.js';
import 'zone.js/testing';

describe('BuildSkillsCredentialAndAssetRequirementStepComponent', () => {
  let component: BuildSkillsCredentialAndAssetRequirementStepComponent;
  let fixture: ComponentFixture<BuildSkillsCredentialAndAssetRequirementStepComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [
        BuildSkillsCredentialAndAssetRequirementStepComponent,
        FormsModule,
        CommonModule,
        ApolloTestingModule,
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildSkillsCredentialAndAssetRequirementStepComponent);
    component = fixture.componentInstance;
    // Do not call detectChanges here - ngOnInit will be triggered in tests when needed
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should initialize in loading state', () => {
    fixture.detectChanges();
    expect(component.vm().state).toBe('loading');
  });

  it('should transition to wizard state after data loads', async () => {
    fixture.detectChanges(); // trigger ngOnInit
    await fixture.whenStable(); // wait for data to load
    await new Promise((resolve) => setTimeout(resolve, 0)); // additional delay
    fixture.detectChanges(); // update the view

    expect(component.vm().state).toBe('wizard');
    expect(component.vm().skills.length).toBeGreaterThan(0);
    expect(component.vm().credentials.length).toBeGreaterThan(0);
    expect(component.vm().assets.length).toBeGreaterThan(0);
  });

  it('should allow selecting and deselecting skills', async () => {
    fixture.detectChanges(); // trigger ngOnInit
    await fixture.whenStable(); // wait for data to load
    await new Promise((resolve) => setTimeout(resolve, 0)); // additional delay for macrotask
    fixture.detectChanges(); // update the view

    const initialSkills = component.vm().skills;
    const firstSkillId = initialSkills[0].id;

    // Select skill
    component.onSkillSelect(firstSkillId);
    fixture.detectChanges();

    expect(component.vm().selectedSkillIds).toContain(firstSkillId);

    // Deselect skill
    component.onSkillSelect(firstSkillId);
    fixture.detectChanges();

    expect(component.vm().selectedSkillIds).not.toContain(firstSkillId);
  });

  it('should allow setting skill levels', async () => {
    fixture.detectChanges(); // trigger ngOnInit
    await fixture.whenStable(); // wait for data to load
    await new Promise((resolve) => setTimeout(resolve, 0)); // additional delay for macrotask

    const initialSkills = component.vm().skills;
    const firstSkillId = initialSkills[0].id;

    // Set skill to required
    component.setSkillLevel(firstSkillId, 'required');
    fixture.detectChanges();

    expect(component.vm().skillLevels[firstSkillId]).toBeTruthy();

    // Set skill to block
    component.setSkillLevel(firstSkillId, 'block');
    fixture.detectChanges();

    expect(component.vm().skillLevels[firstSkillId]).toBe('block');
  });

  it('should navigate between steps', async () => {
    fixture.detectChanges(); // trigger ngOnInit
    await fixture.whenStable(); // wait for data to load

    // Start at skills step
    expect(component.vm().currentStep).toBe('skills');

    // Go to credentials
    component.onNextStep();
    fixture.detectChanges();
    expect(component.vm().currentStep).toBe('credentials');

    // Go to assets
    component.onNextStep();
    fixture.detectChanges();
    expect(component.vm().currentStep).toBe('assets');

    // Go back to credentials
    component.onBackStep();
    fixture.detectChanges();
    expect(component.vm().currentStep).toBe('credentials');

    // Go back to skills
    component.onBackStep();
    fixture.detectChanges();
    expect(component.vm().currentStep).toBe('skills');
  });

  it('should handle submission loading state', async () => {
    fixture.detectChanges(); // trigger ngOnInit
    await fixture.whenStable(); // wait for data to load

    // Initially not submitting
    expect(component.vm().submitLoading).toBeFalsy();

    // Start submission
    component.onSubmit().then(() => {
      // Submission completes
      fixture.detectChanges();
      expect(component.vm().state).toBe('success');
      expect(component.vm().submitLoading).toBeFalsy();
    });

    // Should show submitting state immediately
    fixture.detectChanges();
    expect(component.vm().submitLoading).toBeTruthy();
    expect(component.vm().state).toBe('submitting');
  });

  it('should reset form to initial state', async () => {
    fixture.detectChanges(); // trigger ngOnInit
    await fixture.whenStable(); // wait for data to load
    await new Promise((resolve) => setTimeout(resolve, 0)); // additional delay for macrotask

    // Make some changes
    const initialSkills = component.vm().skills;
    const firstSkillId = initialSkills[0].id;
    const firstCredId = component.vm().credentials[0].id;

    component.onSkillSelect(firstSkillId);
    component.onCredentialSelect(firstCredId);
    component.setSkillLevel(firstSkillId, 'required');
    component.setCredentialLevel(firstCredId, 'preferred');

    fixture.detectChanges();

    // Verify changes
    expect(component.vm().selectedSkillIds).toContain(firstSkillId);
    expect(component.vm().selectedCredentialIds).toContain(firstCredId);
    expect(component.vm().skillLevels[firstSkillId]).toBe('required');
    expect(component.vm().credentialLevels[firstCredId]).toBe('preferred');

    // Reset
    component.onReset();
    fixture.detectChanges();

    // Verify reset
    expect(component.vm().selectedSkillIds).toEqual([]);
    expect(component.vm().selectedCredentialIds).toEqual([]);
    expect(component.vm().selectedAssetIds).toEqual([]);
    expect(component.vm().skillLevels[firstSkillId]).toBe('optional');
    expect(component.vm().credentialLevels[firstCredId]).toBe('optional');
    expect(component.vm().currentStep).toBe('skills');
  });
});
