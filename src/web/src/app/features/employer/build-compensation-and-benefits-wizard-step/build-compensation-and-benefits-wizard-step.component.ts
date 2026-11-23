import { Component, ChangeDetectionStrategy, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { Apollo } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';

// ── Types ──────────────────────────────────────────────────────────────────
type WizardState = 'loading' | 'wizard' | 'submitting' | 'success' | 'error';
type StepId = 'in-hand' | 'fixed' | 'gross-range' | 'pay-frequency' | 'components' | 'benefits';

interface WizardStep {
  id: StepId;
  label: string;
  order: number;
}

interface InHandOption {
  id: string;
  name: string;
  value: number;
  description: string;
}

interface FixedOption {
  id: string;
  name: string;
  value: number;
  description: string;
}

interface GrossRangeOption {
  id: string;
  name: string;
  min: number;
  max: number;
  description: string;
}

interface PayFrequencyOption {
  id: string;
  name: string;
  value: string;
  description: string;
}

interface ComponentOption {
  id: string;
  name: string;
  value: string;
  description: string;
}

interface BenefitsOption {
  id: string;
  name: string;
  value: string;
  description: string;
}

interface ViewModel {
  state: WizardState;
  currentStep: StepId;
  steps: WizardStep[];

  // In-hand/fixed/gross range step
  inHandOptions: InHandOption[];
  fixedOptions: FixedOption[];
  grossRangeOptions: GrossRangeOption[];
  selectedInHandId: string | null;
  selectedFixedId: string | null;
  selectedGrossRangeId: string | null;
  inHandAmount: number | null;
  fixedAmount: number | null;
  grossRangeMin: number | null;
  grossRangeMax: number | null;

  // Pay frequency step
  payFrequencyOptions: PayFrequencyOption[];
  selectedPayFrequencyId: string | null;

  // Components step
  componentOptions: ComponentOption[];
  selectedComponentIds: string[];

  // Benefits step
  benefitsOptions: BenefitsOption[];
  selectedBenefitIds: string[];

  isLoading: boolean;
  errorCode: string | null;
  errorMessage: string | null;
  submitLoading: boolean;
}

const WIZARD_STEPS: WizardStep[] = [
  { id: 'in-hand', label: 'In-Hand Amount', order: 1 },
  { id: 'fixed', label: 'Fixed Components', order: 2 },
  { id: 'gross-range', label: 'Gross Range', order: 3 },
  { id: 'pay-frequency', label: 'Pay Frequency', order: 4 },
  { id: 'components', label: 'Salary Components', order: 5 },
  { id: 'benefits', label: 'Benefits', order: 6 },
];

const DEFAULT_IN_HAND_OPTIONS: InHandOption[] = [
  { id: 'inh_1', name: 'Below ₹15,000', value: 15000, description: 'Entry level positions' },
  { id: 'inh_2', name: '₹15,000 - ₹25,000', value: 20000, description: 'Junior level positions' },
  { id: 'inh_3', name: '₹25,000 - ₹40,000', value: 32500, description: 'Mid-level positions' },
  { id: 'inh_4', name: '₹40,000 - ₹60,000', value: 50000, description: 'Senior level positions' },
  { id: 'inh_5', name: '₹60,000 - ₹80,000', value: 70000, description: 'Lead/Manager positions' },
  {
    id: 'inh_6',
    name: 'Above ₹80,000',
    value: 100000,
    description: 'Director/Executive positions',
  },
];

const DEFAULT_FIXED_OPTIONS: FixedOption[] = [
  { id: 'fix_1', name: 'Basic Salary (40-50%)', value: 45, description: 'Core salary component' },
  {
    id: 'fix_2',
    name: 'Basic Salary (50-60%)',
    value: 55,
    description: 'Higher basic salary structure',
  },
  {
    id: 'fix_3',
    name: 'Basic Salary (60-70%)',
    value: 65,
    description: 'Maximum basic salary allowed',
  },
];

const DEFAULT_GROSS_RANGE_OPTIONS: GrossRangeOption[] = [
  {
    id: 'gr_1',
    name: '₹15,000 - ₹25,000',
    min: 15000,
    max: 25000,
    description: 'Entry level gross range',
  },
  {
    id: 'gr_2',
    name: '₹25,000 - ₹40,000',
    min: 25000,
    max: 40000,
    description: 'Junior level gross range',
  },
  {
    id: 'gr_3',
    name: '₹40,000 - ₹60,000',
    min: 40000,
    max: 60000,
    description: 'Mid-level gross range',
  },
  {
    id: 'gr_4',
    name: '₹60,000 - ₹80,000',
    min: 60000,
    max: 80000,
    description: 'Senior level gross range',
  },
  {
    id: 'gr_5',
    name: '₹80,000 - ₹1,20,000',
    min: 80000,
    max: 120000,
    description: 'Lead level gross range',
  },
  {
    id: 'gr_6',
    name: 'Above ₹1,20,000',
    min: 120000,
    max: 999999,
    description: 'Executive level gross range',
  },
];

const DEFAULT_PAY_FREQUENCY_OPTIONS: PayFrequencyOption[] = [
  { id: 'pf_1', name: 'Monthly', value: 'MONTHLY', description: 'Paid once per month' },
  { id: 'pf_2', name: 'Bi-weekly', value: 'BI_WEEKLY', description: 'Paid every two weeks' },
  { id: 'pf_3', name: 'Weekly', value: 'WEEKLY', description: 'Paid once per week' },
];

const DEFAULT_COMPONENT_OPTIONS: ComponentOption[] = [
  {
    id: 'comp_1',
    name: 'HRA (House Rent Allowance)',
    value: 'HRA',
    description: 'Rent allowance component',
  },
  {
    id: 'comp_2',
    name: 'LTA (Leave Travel Allowance)',
    value: 'LTA',
    description: 'Travel allowance component',
  },
  {
    id: 'comp_3',
    name: 'Medical Allowance',
    value: 'MEDICAL',
    description: 'Medical expense allowance',
  },
  {
    id: 'comp_4',
    name: 'Conveyance Allowance',
    value: 'CONVEYANCE',
    description: 'Transport allowance',
  },
  {
    id: 'comp_5',
    name: 'Special Allowance',
    value: 'SPECIAL',
    description: 'Flexible allowance component',
  },
  { id: 'comp_6', name: 'Bonus', value: 'BONUS', description: 'Performance based bonus' },
];

const DEFAULT_BENEFITS_OPTIONS: BenefitsOption[] = [
  {
    id: 'ben_1',
    name: 'Health Insurance',
    value: 'HEALTH_INSURANCE',
    description: 'Medical coverage for employee',
  },
  {
    id: 'ben_2',
    name: 'Term Life Insurance',
    value: 'TERM_LIFE',
    description: 'Life insurance coverage',
  },
  {
    id: 'ben_3',
    name: 'Provident Fund (PF)',
    value: 'PROVIDENT_FUND',
    description: 'Retirement savings scheme',
  },
  { id: 'ben_4', name: 'Gratuity', value: 'GRATUITY', description: 'End of service benefit' },
  {
    id: 'ben_5',
    name: 'Stock Options (ESOP)',
    value: 'STOCK_OPTIONS',
    description: 'Employee stock ownership plan',
  },
  {
    id: 'ben_6',
    name: 'Paid Time Off (PTO)',
    value: 'PAID_TIME_OFF',
    description: 'Annual leave entitlement',
  },
];

// ── Component ──────────────────────────────────────────────────────────────
@Component({
  selector: 'iw-build-compensation-and-benefits-wizard-step',
  standalone: true,
  imports: [FormsModule, CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-compensation-and-benefits-wizard-step.component.html',
  styleUrl: './build-compensation-and-benefits-wizard-step.component.scss',
})
export class BuildCompensationAndBenefitsWizardStepComponent {
  private readonly apollo = inject(Apollo);

  readonly vm = signal<ViewModel>({
    state: 'loading',
    currentStep: 'in-hand',
    steps: WIZARD_STEPS,

    // In-hand/fixed/gross range step
    inHandOptions: [],
    fixedOptions: [],
    grossRangeOptions: [],
    selectedInHandId: null,
    selectedFixedId: null,
    selectedGrossRangeId: null,
    inHandAmount: null,
    fixedAmount: null,
    grossRangeMin: null,
    grossRangeMax: null,

    // Pay frequency step
    payFrequencyOptions: [],
    selectedPayFrequencyId: null,

    // Components step
    componentOptions: [],
    selectedComponentIds: [],

    // Benefits step
    benefitsOptions: [],
    selectedBenefitIds: [],

    isLoading: false,
    errorCode: null,
    errorMessage: null,
    submitLoading: false,
  });

  // Template-bound computed signals
  readonly showLoading = computed(() => this.vm().state === 'loading');
  readonly showWizard = computed(() => this.vm().state === 'wizard');
  readonly showSubmitting = computed(() => this.vm().state === 'submitting');
  readonly showSuccess = computed(() => this.vm().state === 'success');
  readonly showError = computed(() => this.vm().state === 'error');

  readonly currentStepIndex = computed(() => {
    const steps = this.vm().steps;
    const current = this.vm().currentStep;
    return steps.findIndex((s) => s.id === current);
  });

  readonly canGoBack = computed(() => this.currentStepIndex() > 0);
  readonly canGoForward = computed(() => {
    const idx = this.currentStepIndex();
    return idx >= 0 && idx < this.vm().steps.length - 1;
  });

  readonly progressPercent = computed(() => {
    const total = this.vm().steps.length;
    const current = this.currentStepIndex();
    return Math.round((current / total) * 100);
  });

  readonly currentStepLabel = computed(() => {
    const step = this.vm().steps.find((s) => s.id === this.vm().currentStep);
    return step?.label ?? '';
  });

  readonly currentStep = computed(() => this.vm().currentStep);
  readonly selectedInHandId = computed(() => this.vm().selectedInHandId);
  readonly selectedFixedId = computed(() => this.vm().selectedFixedId);
  readonly selectedGrossRangeId = computed(() => this.vm().selectedGrossRangeId);
  readonly inHandAmount = computed(() => this.vm().inHandAmount);
  readonly fixedAmount = computed(() => this.vm().fixedAmount);
  readonly grossRangeMin = computed(() => this.vm().grossRangeMin);
  readonly grossRangeMax = computed(() => this.vm().grossRangeMax);
  readonly selectedPayFrequencyId = computed(() => this.vm().selectedPayFrequencyId);
  readonly selectedComponentIds = computed(() => this.vm().selectedComponentIds);
  readonly selectedBenefitIds = computed(() => this.vm().selectedBenefitIds);
  readonly errorMessage = computed(() => this.vm().errorMessage);
  readonly steps = computed(() => this.vm().steps);
  readonly submitLoading = computed(() => this.vm().submitLoading);

  readonly inHandOptions = computed(() => this.vm().inHandOptions);
  readonly fixedOptions = computed(() => this.vm().fixedOptions);
  readonly grossRangeOptions = computed(() => this.vm().grossRangeOptions);
  readonly payFrequencyOptions = computed(() => this.vm().payFrequencyOptions);
  readonly componentOptions = computed(() => this.vm().componentOptions);
  readonly benefitsOptions = computed(() => this.vm().benefitsOptions);

  // ── Lifecycle ───────────────────────────────────────────────────────────
  async ngOnInit(): Promise<void> {
    await this.loadInitialData();
  }

  // ── Data Loading ───────────────────────────────────────────────────────
  private async loadInitialData(): Promise<void> {
    this.vm.update((v) => ({ ...v, state: 'loading', isLoading: true }));

    // Simulate loading compensation and benefits options
    // In a real implementation, these would come from GraphQL queries
    // based on the IW8-058 dependency (taxonomy lookup service and cached selectors)

    try {
      // Simulate network delay
      await this.delay(10);
      this.vm.update((v) => ({
        ...v,
        inHandOptions: DEFAULT_IN_HAND_OPTIONS,
        fixedOptions: DEFAULT_FIXED_OPTIONS,
        grossRangeOptions: DEFAULT_GROSS_RANGE_OPTIONS,
        payFrequencyOptions: DEFAULT_PAY_FREQUENCY_OPTIONS,
        componentOptions: DEFAULT_COMPONENT_OPTIONS,
        benefitsOptions: DEFAULT_BENEFITS_OPTIONS,
        state: 'wizard',
        isLoading: false,
        errorCode: null,
        errorMessage: null,
      }));
    } catch (err) {
      console.error('Failed to load initial data:', err);
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        isLoading: false,
        errorCode: 'LOAD_FAILED',
        errorMessage: 'Failed to load compensation and benefits data. Please try again.',
      }));
    }
  }

  // ── In-Hand Selection ───────────────────────────────────────────────────
  onInHandSelect(inHandId: string | null): void {
    this.vm.update((v) => {
      const inHand = v.inHandOptions.find((opt) => opt.id === inHandId);
      return {
        ...v,
        selectedInHandId: inHandId,
        inHandAmount: inHand ? inHand.value : null,
      };
    });
  }

  // ── Fixed Selection ─────────────────────────────────────────────────────
  onFixedSelect(fixedId: string | null): void {
    this.vm.update((v) => {
      const fixed = v.fixedOptions.find((opt) => opt.id === fixedId);
      return {
        ...v,
        selectedFixedId: fixedId,
        fixedAmount: fixed ? fixed.value : null,
      };
    });
  }

  // ── Gross Range Selection ───────────────────────────────────────────────
  onGrossRangeSelect(grossRangeId: string | null): void {
    this.vm.update((v) => {
      const grossRange = v.grossRangeOptions.find((opt) => opt.id === grossRangeId);
      return {
        ...v,
        selectedGrossRangeId: grossRangeId,
        grossRangeMin: grossRange ? grossRange.min : null,
        grossRangeMax: grossRange ? grossRange.max : null,
      };
    });
  }

  // ── Pay Frequency Selection ─────────────────────────────────────────────
  onPayFrequencySelect(payFrequencyId: string | null): void {
    this.vm.update((v) => {
      const payFrequency = v.payFrequencyOptions.find((opt) => opt.id === payFrequencyId);
      return {
        ...v,
        selectedPayFrequencyId: payFrequencyId,
      };
    });
  }

  // ── Component Selection ─────────────────────────────────────────────────
  onComponentToggle(componentId: string): void {
    this.vm.update((v) => {
      const selectedIds = v.selectedComponentIds;
      const isSelected = selectedIds.includes(componentId);
      const newSelectedIds = isSelected
        ? selectedIds.filter((id) => id !== componentId)
        : [...selectedIds, componentId];
      return { ...v, selectedComponentIds: newSelectedIds };
    });
  }

  // ── Benefits Selection ──────────────────────────────────────────────────
  onBenefitToggle(benefitId: string): void {
    this.vm.update((v) => {
      const selectedIds = v.selectedBenefitIds;
      const isSelected = selectedIds.includes(benefitId);
      const newSelectedIds = isSelected
        ? selectedIds.filter((id) => id !== benefitId)
        : [...selectedIds, benefitId];
      return { ...v, selectedBenefitIds: newSelectedIds };
    });
  }

  // ── Step Navigation ─────────────────────────────────────────────────────
  onNextStep(): void {
    const idx = this.currentStepIndex();
    if (idx < this.vm().steps.length - 1) {
      const nextStep = this.vm().steps[idx + 1];
      this.vm.update((v) => ({ ...v, currentStep: nextStep.id }));
    }
  }

  onBackStep(): void {
    const idx = this.currentStepIndex();
    if (idx > 0) {
      const prevStep = this.vm().steps[idx - 1];
      this.vm.update((v) => ({ ...v, currentStep: prevStep.id }));
    }
  }

  onStepClick(stepId: StepId): void {
    const idx = this.vm().steps.findIndex((s) => s.id === stepId);
    const currentIdx = this.currentStepIndex();
    if (idx >= 0 && idx <= currentIdx) {
      this.vm.update((v) => ({ ...v, currentStep: stepId }));
    }
  }

  // ── Form Submission ─────────────────────────────────────────────────────
  async onSubmit(): Promise<void> {
    if (this.vm().submitLoading) return;

    // Validate that we have all required selections
    if (
      !this.vm().selectedInHandId &&
      !this.vm().selectedFixedId &&
      !this.vm().selectedGrossRangeId
    ) {
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        errorCode: 'VALIDATION_FAILED',
        errorMessage: 'Please select a compensation range',
      }));
      return;
    }

    if (!this.vm().selectedPayFrequencyId) {
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        errorCode: 'VALIDATION_FAILED',
        errorMessage: 'Please select a pay frequency',
      }));
      return;
    }

    this.vm.update((v) => ({ ...v, state: 'submitting', submitLoading: true, errorCode: null }));

    try {
      // In a real implementation, this would submit the data to the backend
      // For now, simulate successful submission
      await new Promise((resolve) => setTimeout(resolve, 1000));

      this.vm.update((v) => ({
        ...v,
        state: 'success',
        submitLoading: false,
        errorCode: null,
        errorMessage: null,
      }));
    } catch (err) {
      console.error('Submission failed:', err);
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        submitLoading: false,
        errorCode: 'SUBMIT_FAILED',
        errorMessage: 'Failed to submit compensation and benefits selection. Please try again.',
      }));
    }
  }

  onRetryFromError(): void {
    if (this.vm().state === 'error') {
      this.vm.update((v) => ({ ...v, state: 'wizard', errorCode: null, errorMessage: null }));
    }
  }

  onReset(): void {
    this.vm.update((v) => ({
      ...v,
      state: 'wizard',
      currentStep: 'in-hand',
      selectedInHandId: null,
      selectedFixedId: null,
      selectedGrossRangeId: null,
      inHandAmount: null,
      fixedAmount: null,
      grossRangeMin: null,
      grossRangeMax: null,
      selectedPayFrequencyId: null,
      selectedComponentIds: [],
      selectedBenefitIds: [],
      errorCode: null,
      errorMessage: null,
    }));
  }

  onDismissSuccess(): void {
    this.vm.update((v) => ({
      ...v,
      state: 'wizard',
      currentStep: 'in-hand',
      selectedInHandId: null,
      selectedFixedId: null,
      selectedGrossRangeId: null,
      inHandAmount: null,
      fixedAmount: null,
      grossRangeMin: null,
      grossRangeMax: null,
      selectedPayFrequencyId: null,
      selectedComponentIds: [],
      selectedBenefitIds: [],
      errorCode: null,
      errorMessage: null,
    }));
  }

  // ── Helper Methods ───────────────────────────────────────────────────────
  private delay(ms: number): Promise<void> {
    return new Promise((resolve) => setTimeout(resolve, ms));
  }
}
