import { ComponentFixture, TestBed } from '@angular/core/testing';
import { BuildExperienceEducationAndLanguageRequirementStepComponent } from './build-experience-education-and-language-requirement-step.component';

describe('BuildExperienceEducationAndLanguageRequirementStepComponent', () => {
  let component: BuildExperienceEducationAndLanguageRequirementStepComponent;
  let fixture: ComponentFixture<BuildExperienceEducationAndLanguageRequirementStepComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [BuildExperienceEducationAndLanguageRequirementStepComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildExperienceEducationAndLanguageRequirementStepComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should initialize in loading state', () => {
    expect(component.vm().state).toBe('loading');
  });

  it('should transition to wizard state with requirement options', async () => {
    await settleLoading();

    expect(component.vm().state).toBe('wizard');
    expect(component.qualifications().length).toBeGreaterThan(0);
    expect(component.languages().length).toBeGreaterThan(0);
    expect(component.proficiencyLevels().length).toBeGreaterThan(0);
  });

  it('should reset min and max months when experience is not experienced', async () => {
    await settleLoading();

    component.onExperienceLevelChange('experienced');
    component.onMinMonthsChange('12');
    component.onMaxMonthsChange('24');
    component.onExperienceLevelChange('fresher');

    expect(component.vm().experienceLevel).toBe('fresher');
    expect(component.vm().minMonths).toBeNull();
    expect(component.vm().maxMonths).toBeNull();
  });

  it('should save valid experience, education and language selections', async () => {
    await settleLoading();

    component.onExperienceLevelChange('experienced');
    component.onMinMonthsChange('12');
    component.onMaxMonthsChange('24');
    component.onQualificationToggle('qual_2');
    component.onCourseChange('Electrical maintenance');
    component.onLanguageToggle('lang_2');
    component.onProficiencyChange('prof_3');

    await component.onSubmit();

    expect(component.vm().state).toBe('success');
    expect(component.vm().submitLoading).toBeFalsy();
    expect(component.vm().errorCode).toBeNull();
  });

  it('should reject invalid month ranges with a stable validation code', async () => {
    await settleLoading();

    component.onExperienceLevelChange('experienced');
    component.onMinMonthsChange('24');
    component.onMaxMonthsChange('12');
    component.onQualificationToggle('qual_2');
    component.onLanguageToggle('lang_2');
    component.onProficiencyChange('prof_3');

    await component.onSubmit();

    expect(component.vm().state).toBe('error');
    expect(component.vm().errorCode).toBe('VALIDATION_FAILED');
    expect(component.vm().errorMessage).toContain('Minimum months');
  });

  it('should reject missing education or language controls with stable validation codes', async () => {
    await settleLoading();

    await component.onSubmit();

    expect(component.vm().state).toBe('error');
    expect(component.vm().errorCode).toBe('VALIDATION_FAILED');
    expect(component.vm().errorMessage).toContain('qualification');

    component.onRetryFromError();
    component.onQualificationToggle('qual_1');
    await component.onSubmit();

    expect(component.vm().state).toBe('error');
    expect(component.vm().errorCode).toBe('VALIDATION_FAILED');
    expect(component.vm().errorMessage).toContain('language');
  });

  it('should render the required responsive controls', async () => {
    await settleLoading();
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelectorAll('input[name="experienceLevel"]').length).toBe(3);
    expect(element.querySelector('#course')).not.toBeNull();
    expect(element.querySelector('#proficiency')).not.toBeNull();
    expect(element.querySelectorAll('input[type="checkbox"]').length).toBeGreaterThan(2);
  });

  async function settleLoading(): Promise<void> {
    await fixture.whenStable();
    await new Promise((resolve) => setTimeout(resolve, 0));
    fixture.detectChanges();
  }
});
