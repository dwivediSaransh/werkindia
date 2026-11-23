import { ComponentFixture, TestBed } from '@angular/core/testing';
import { BuildCompensationAndBenefitsWizardStepComponent } from './build-compensation-and-benefits-wizard-step.component';
import { FormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { ApolloTestingModule } from 'apollo-angular/testing';

describe('BuildCompensationAndBenefitsWizardStepComponent', () => {
  let component: BuildCompensationAndBenefitsWizardStepComponent;
  let fixture: ComponentFixture<BuildCompensationAndBenefitsWizardStepComponent>;

  // Helper to wait for async data loading
  async function waitForDataLoad(): Promise<void> {
    // Wait for up to 100ms for data to load
    for (let i = 0; i < 10; i++) {
      if (component.vm().state === 'wizard') {
        return;
      }
      await new Promise((resolve) => setTimeout(resolve, 10));
    }
    throw new Error('Data did not load in time');
  }

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [
        BuildCompensationAndBenefitsWizardStepComponent,
        FormsModule,
        CommonModule,
        ApolloTestingModule,
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildCompensationAndBenefitsWizardStepComponent);
    component = fixture.componentInstance;
    // Trigger ngOnInit to load data
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should initialize with loading state', () => {
    expect(component.vm().state).toBe('loading');
  });

  it('should transition to wizard state after loading data', async () => {
    await waitForDataLoad();
    expect(component.vm().state).toBe('wizard');
    expect(component.vm().inHandOptions.length).toBeGreaterThan(0);
    expect(component.vm().fixedOptions.length).toBeGreaterThan(0);
    expect(component.vm().grossRangeOptions.length).toBeGreaterThan(0);
    expect(component.vm().payFrequencyOptions.length).toBeGreaterThan(0);
    expect(component.vm().componentOptions.length).toBeGreaterThan(0);
    expect(component.vm().benefitsOptions.length).toBeGreaterThan(0);
  });

  it('should select in-hand amount', async () => {
    await waitForDataLoad();
    // Simulate selection
    const firstInHandOption = component.vm().inHandOptions[0];
    component.onInHandSelect(firstInHandOption.id);
    expect(component.vm().selectedInHandId).toBe(firstInHandOption.id);
    expect(component.vm().inHandAmount).toBe(firstInHandOption.value);
  });

  it('should select fixed amount', async () => {
    await waitForDataLoad();
    const firstFixedOption = component.vm().fixedOptions[0];
    component.onFixedSelect(firstFixedOption.id);
    expect(component.vm().selectedFixedId).toBe(firstFixedOption.id);
    expect(component.vm().fixedAmount).toBe(firstFixedOption.value);
  });

  it('should select gross range', async () => {
    await waitForDataLoad();
    const firstGrossRangeOption = component.vm().grossRangeOptions[0];
    component.onGrossRangeSelect(firstGrossRangeOption.id);
    expect(component.vm().selectedGrossRangeId).toBe(firstGrossRangeOption.id);
    expect(component.vm().grossRangeMin).toBe(firstGrossRangeOption.min);
    expect(component.vm().grossRangeMax).toBe(firstGrossRangeOption.max);
  });

  it('should select pay frequency', async () => {
    await waitForDataLoad();
    const firstPayFrequencyOption = component.vm().payFrequencyOptions[0];
    component.onPayFrequencySelect(firstPayFrequencyOption.id);
    expect(component.vm().selectedPayFrequencyId).toBe(firstPayFrequencyOption.id);
  });

  it('should toggle component selection', async () => {
    await waitForDataLoad();
    const firstComponentOption = component.vm().componentOptions[0];
    component.onComponentToggle(firstComponentOption.id);
    expect(component.vm().selectedComponentIds).toContain(firstComponentOption.id);
    // Toggle again to deselect
    component.onComponentToggle(firstComponentOption.id);
    expect(component.vm().selectedComponentIds).not.toContain(firstComponentOption.id);
  });

  it('should toggle benefit selection', async () => {
    await waitForDataLoad();
    const firstBenefitOption = component.vm().benefitsOptions[0];
    component.onBenefitToggle(firstBenefitOption.id);
    expect(component.vm().selectedBenefitIds).toContain(firstBenefitOption.id);
    // Toggle again to deselect
    component.onBenefitToggle(firstBenefitOption.id);
    expect(component.vm().selectedBenefitIds).not.toContain(firstBenefitOption.id);
  });

  it('should navigate to next step', () => {
    fixture.detectChanges();
    // Initially on first step (in-hand)
    expect(component.vm().currentStep).toBe('in-hand');
    component.onNextStep();
    expect(component.vm().currentStep).toBe('fixed');
    component.onNextStep();
    expect(component.vm().currentStep).toBe('gross-range');
  });

  it('should navigate to previous step', () => {
    fixture.detectChanges();
    // Navigate to third step
    component.onNextStep(); // to fixed
    component.onNextStep(); // to gross-range
    expect(component.vm().currentStep).toBe('gross-range');
    // Go back
    component.onBackStep();
    expect(component.vm().currentStep).toBe('fixed');
    component.onBackStep();
    expect(component.vm().currentStep).toBe('in-hand');
  });

  it('should submit successfully when all required fields are selected', async () => {
    await waitForDataLoad();
    // Select required fields: in-hand (or fixed or gross range), pay frequency
    const inHandOption = component.vm().inHandOptions[0];
    const payFrequencyOption = component.vm().payFrequencyOptions[0];
    component.onInHandSelect(inHandOption.id);
    component.onPayFrequencySelect(payFrequencyOption.id);
    await component.onSubmit();
    expect(component.vm().state).toBe('success');
    expect(component.vm().submitLoading).toBe(false);
  });

  it('should show validation error when no compensation range is selected', async () => {
    await waitForDataLoad();
    // Select only pay frequency (missing compensation range)
    const payFrequencyOption = component.vm().payFrequencyOptions[0];
    component.onPayFrequencySelect(payFrequencyOption.id);
    await component.onSubmit();
    expect(component.vm().state).toBe('error');
    expect(component.vm().errorCode).toBe('VALIDATION_FAILED');
    expect(component.vm().errorMessage).toContain('Please select a compensation range');
  });

  it('should show validation error when pay frequency is not selected', async () => {
    await waitForDataLoad();
    // Select only in-hand (missing pay frequency)
    const inHandOption = component.vm().inHandOptions[0];
    component.onInHandSelect(inHandOption.id);
    await component.onSubmit();
    expect(component.vm().state).toBe('error');
    expect(component.vm().errorCode).toBe('VALIDATION_FAILED');
    expect(component.vm().errorMessage).toContain('Please select a pay frequency');
  });

  it('should reset the form', async () => {
    await waitForDataLoad();
    // Set some values
    const inHandOption = component.vm().inHandOptions[0];
    const payFrequencyOption = component.vm().payFrequencyOptions[0];
    component.onInHandSelect(inHandOption.id);
    component.onPayFrequencySelect(payFrequencyOption.id);
    component.onComponentToggle(component.vm().componentOptions[0].id);
    component.onBenefitToggle(component.vm().benefitsOptions[0].id);
    // Navigate to a later step
    component.onNextStep();
    component.onNextStep();
    // Reset
    component.onReset();
    expect(component.vm().state).toBe('wizard');
    expect(component.vm().currentStep).toBe('in-hand');
    expect(component.vm().selectedInHandId).toBeNull();
    expect(component.vm().selectedPayFrequencyId).toBeNull();
    expect(component.vm().selectedComponentIds).toEqual([]);
    expect(component.vm().selectedBenefitIds).toEqual([]);
    expect(component.vm().grossRangeMin).toBeNull();
  });
});
