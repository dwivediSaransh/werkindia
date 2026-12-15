import { ComponentFixture, TestBed } from '@angular/core/testing';
import { BuildVacancyUrgencyAndJobLocationWizardStepComponent } from './build-vacancy-urgency-and-job-location-wizard-step.component';
import { FormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { Apollo } from 'apollo-angular';

describe('BuildVacancyUrgencyAndJobLocationWizardStepComponent', () => {
  let component: BuildVacancyUrgencyAndJobLocationWizardStepComponent;
  let fixture: ComponentFixture<BuildVacancyUrgencyAndJobLocationWizardStepComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [BuildVacancyUrgencyAndJobLocationWizardStepComponent, FormsModule, CommonModule],
      providers: [{ provide: Apollo, useValue: {} }],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildVacancyUrgencyAndJobLocationWizardStepComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should transition to wizard state after loading data', async () => {
    // Wait for ngOnInit to complete and then wait for the delay in loadInitialData
    await fixture.whenStable();
    // Wait for the delay (10ms) plus a bit more to ensure the state update has happened
    await new Promise((resolve) => setTimeout(resolve, 20));
    expect(component.vm().state).toBe('wizard');
  });

  it('should update vacancy count when a vacancy is selected', async () => {
    // Trigger ngOnInit to load data
    await fixture.whenStable();
    // Wait for data to load (10ms delay in loadInitialData plus a bit more)
    await new Promise((resolve) => setTimeout(resolve, 20));
    console.log('vacancies:', component.vm().vacancies);
    component.onVacancySelect('vac_3');
    expect(component.vm().vacancyCount).toBe('6-10 positions');
  });

  it('should update urgency level when an urgency is selected', async () => {
    await fixture.whenStable();
    // Wait for the data to load (vacancies, urgencies, jobLocations arrays to be non-empty)
    let attempts = 0;
    let dataLoaded = false;
    while (attempts < 10) {
      const vacancies = component.vm().vacancies;
      const urgencies = component.vm().urgencies;
      const jobLocations = component.vm().jobLocations;
      if (vacancies.length > 0 && urgencies.length > 0 && jobLocations.length > 0) {
        dataLoaded = true;
        break;
      }
      await new Promise((resolve) => setTimeout(resolve, 10));
      attempts++;
    }
    expect(dataLoaded).toBeTruthy();

    component.onUrgencySelect('urg_2');
    expect(component.vm().urgencyLevel).toBe('Within 1 month');
  });

  it('should update job location details when a location is selected', async () => {
    await fixture.whenStable();
    // Wait for the data to load (vacancies, urgencies, jobLocations arrays to be non-empty)
    let attempts = 0;
    let dataLoaded = false;
    while (attempts < 10) {
      const vacancies = component.vm().vacancies;
      const urgencies = component.vm().urgencies;
      const jobLocations = component.vm().jobLocations;
      if (vacancies.length > 0 && urgencies.length > 0 && jobLocations.length > 0) {
        dataLoaded = true;
        break;
      }
      await new Promise((resolve) => setTimeout(resolve, 10));
      attempts++;
    }
    expect(dataLoaded).toBeTruthy();

    component.onJobLocationSelect('loc_4');
    expect(component.vm().jobLocationDetails?.type).toBe('locality');
    expect(component.vm().jobLocationDetails?.value).toBe('Connaught Place');
  });

  it('should show loading state initially', async () => {
    await fixture.whenStable();
    // Initially loading, then after data load becomes wizard
    // We can check the showLoading signal
    expect(component.showLoading()).toBeTruthy();
  });

  it('should handle submit with valid selections', async () => {
    await fixture.whenStable();
    // Wait for data to load (10ms delay in loadInitialData plus a bit more)
    await new Promise((resolve) => setTimeout(resolve, 20));
    component.onVacancySelect('vac_1');
    component.onUrgencySelect('urg_1');
    component.onJobLocationSelect('loc_1');
    // Submit
    component.onSubmit();
    // Wait for submitting to complete
    await fixture.whenStable();
    await new Promise((resolve) => setTimeout(resolve, 1200)); // 1000ms submit delay + 200ms buffer
    expect(component.vm().state).toBe('success');
  });

  it('should show error when submitting without vacancy count', async () => {
    await fixture.whenStable();
    // Wait for data to load (10ms delay in loadInitialData plus a bit more)
    await new Promise((resolve) => setTimeout(resolve, 20));
    // Don't select vacancy
    component.onUrgencySelect('urg_1');
    component.onJobLocationSelect('loc_1');
    component.onSubmit();
    expect(component.vm().state).toBe('error');
    expect(component.vm().errorCode).toBe('VALIDATION_FAILED');
    expect(component.vm().errorMessage).toContain('Please select a vacancy count');
  });

  it('should reset form to initial state', async () => {
    await fixture.whenStable();
    // Wait for data to load (10ms delay in loadInitialData plus a bit more)
    await new Promise((resolve) => setTimeout(resolve, 20));
    // Set some state
    component.onVacancySelect('vac_2');
    component.onUrgencySelect('urg_2');
    component.onJobLocationSelect('loc_2');
    component.onSubmit();
    // Wait for success
    await fixture.whenStable();
    await new Promise((resolve) => setTimeout(resolve, 1200)); // 1000ms submit delay + 200ms buffer
    expect(component.vm().state).toBe('success');
    // Reset
    component.onReset();
    await fixture.whenStable();
    expect(component.vm().state).toBe('wizard');
    expect(component.vm().currentStep).toBe('vacancy');
    expect(component.vm().selectedVacancyId).toBeNull();
    expect(component.vm().selectedUrgencyId).toBeNull();
    expect(component.vm().selectedJobLocationId).toBeNull();
    expect(component.vm().vacancyCount).toBeNull();
    expect(component.vm().urgencyLevel).toBeNull();
    expect(component.vm().jobLocationDetails).toBeNull();
  });
});

// ── Helper Functions ───────────────────────────────────────────────────────
function delay(ms: number): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, ms));
}
