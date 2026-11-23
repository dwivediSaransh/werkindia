import { Component, ChangeDetectionStrategy, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { Apollo } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';

// ── Types ──────────────────────────────────────────────────────────────────
type WizardState = 'loading' | 'wizard' | 'submitting' | 'success' | 'error';
type StepId = 'role' | 'specialisation' | 'work-context';

interface WizardStep {
  id: StepId;
  label: string;
  order: number;
}

interface RoleSearchResult {
  id: string;
  name: string;
  code: string;
}

interface SpecialisationOption {
  id: string;
  name: string;
  roleId: string;
}

interface WorkContextOption {
  id: string;
  name: string;
  specialisationId: string;
}

interface RoleTemplateDefaults {
  requirements: {
    experience: string;
    education: string;
    language: string;
  };
  skills: string[];
  credentials: string[];
  assets: string[];
  screening: string[];
}

interface ViewModel {
  state: WizardState;
  currentStep: StepId;
  steps: WizardStep[];
  roles: RoleSearchResult[];
  specialisations: SpecialisationOption[];
  workContexts: WorkContextOption[];
  selectedRoleId: string | null;
  selectedSpecialisationId: string | null;
  selectedWorkContextId: string | null;
  roleSearchQuery: string;
  isLoading: boolean;
  roleTemplateDefaults: RoleTemplateDefaults | null;
  errorCode: string | null;
  errorMessage: string | null;
  submitLoading: boolean;
}

const WIZARD_STEPS: WizardStep[] = [
  { id: 'role', label: 'Role', order: 1 },
  { id: 'specialisation', label: 'Specialisation', order: 2 },
  { id: 'work-context', label: 'Work Context', order: 3 },
];

const DEFAULT_ROLE_TEMPLATE_DEFAULTS: RoleTemplateDefaults = {
  requirements: {
    experience: 'Not specified',
    education: 'Not specified',
    language: 'Not specified',
  },
  skills: [],
  credentials: [],
  assets: [],
  screening: [],
};

// ── Component ──────────────────────────────────────────────────────────────
@Component({
  selector: 'iw-build-role-specialisation-work-context-wizard-step',
  standalone: true,
  imports: [FormsModule, CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-role-specialisation-work-context-wizard-step.component.html',
  styleUrl: './build-role-specialisation-work-context-wizard-step.component.scss',
})
export class BuildRoleSpecialisationWorkContextWizardStepComponent {
  private readonly apollo = inject(Apollo);

  readonly vm = signal<ViewModel>({
    state: 'loading',
    currentStep: 'role',
    steps: WIZARD_STEPS,
    roles: [],
    specialisations: [],
    workContexts: [],
    selectedRoleId: null,
    selectedSpecialisationId: null,
    selectedWorkContextId: null,
    roleSearchQuery: '',
    isLoading: false,
    roleTemplateDefaults: null,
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
  readonly roleSearchQuery = computed(() => this.vm().roleSearchQuery);
  readonly selectedRoleId = computed(() => this.vm().selectedRoleId);
  readonly selectedSpecialisationId = computed(() => this.vm().selectedSpecialisationId);
  readonly selectedWorkContextId = computed(() => this.vm().selectedWorkContextId);
  readonly roleTemplateDefaults = computed(() => this.vm().roleTemplateDefaults);
  readonly errorMessage = computed(() => this.vm().errorMessage);
  readonly steps = computed(() => this.vm().steps);
  readonly submitLoading = computed(() => this.vm().submitLoading);

  readonly selectedRole = computed(() => {
    return this.vm().roles.find((r) => r.id === this.vm().selectedRoleId) ?? null;
  });

  readonly selectedSpecialisation = computed(() => {
    return (
      this.vm().specialisations.find((s) => s.id === this.vm().selectedSpecialisationId) ?? null
    );
  });

  readonly selectedWorkContext = computed(() => {
    return this.vm().workContexts.find((w) => w.id === this.vm().selectedWorkContextId) ?? null;
  });

  readonly filteredRoles = computed(() => {
    const query = this.vm().roleSearchQuery.toLowerCase().trim();
    if (!query) return this.vm().roles;
    return this.vm().roles.filter(
      (role) => role.name.toLowerCase().includes(query) || role.code.toLowerCase().includes(query),
    );
  });

  readonly filteredSpecialisations = computed(() => {
    const selectedRoleId = this.vm().selectedRoleId;
    if (!selectedRoleId) return [];
    return this.vm().specialisations.filter((s) => s.roleId === selectedRoleId);
  });

  readonly filteredWorkContexts = computed(() => {
    const selectedSpecialisationId = this.vm().selectedSpecialisationId;
    if (!selectedSpecialisationId) return [];
    return this.vm().workContexts.filter((w) => w.specialisationId === selectedSpecialisationId);
  });

  // ── Lifecycle ───────────────────────────────────────────────────────────
  async ngOnInit(): Promise<void> {
    await this.loadInitialData();
  }

  // ── Data Loading ───────────────────────────────────────────────────────
  private async loadInitialData(): Promise<void> {
    this.vm.update((v) => ({ ...v, state: 'loading', isLoading: true }));

    try {
      // Simulate loading roles, specialisations, and work contexts
      // In a real implementation, these would come from GraphQL queries
      // based on the IW8-096 dependency (role-template defaults GraphQL query)

      // Mock data for demonstration - in real implementation, replace with actual GraphQL calls
      const mockRoles: RoleSearchResult[] = [
        { id: 'role_1', name: 'Software Engineer', code: 'SE' },
        { id: 'role_2', name: 'Data Scientist', code: 'DS' },
        { id: 'role_3', name: 'Product Manager', code: 'PM' },
        { id: 'role_4', name: 'DevOps Engineer', code: 'DE' },
        { id: 'role_5', name: 'UX Designer', code: 'UX' },
      ];

      const mockSpecialisations: SpecialisationOption[] = [
        { id: 'spec_1', name: 'Frontend Development', roleId: 'role_1' },
        { id: 'spec_2', name: 'Backend Development', roleId: 'role_1' },
        { id: 'spec_3', name: 'Fullstack Development', roleId: 'role_1' },
        { id: 'spec_4', name: 'Machine Learning', roleId: 'role_2' },
        { id: 'spec_5', name: 'Data Analysis', roleId: 'role_2' },
        { id: 'spec_6', name: 'Product Strategy', roleId: 'role_3' },
        { id: 'spec_7', name: 'Product Analytics', roleId: 'role_3' },
        { id: 'spec_8', name: 'Cloud Infrastructure', roleId: 'role_4' },
        { id: 'spec_9', name: 'Site Reliability', roleId: 'role_4' },
        { id: 'spec_10', name: 'User Research', roleId: 'role_5' },
        { id: 'spec_11', name: 'Interaction Design', roleId: 'role_5' },
      ];

      const mockWorkContexts: WorkContextOption[] = [
        { id: 'wc_1', name: 'Remote', specialisationId: 'spec_1' },
        { id: 'wc_2', name: 'Hybrid', specialisationId: 'spec_1' },
        { id: 'wc_3', name: 'On-site', specialisationId: 'spec_1' },
        { id: 'wc_4', name: 'Remote', specialisationId: 'spec_2' },
        { id: 'wc_5', name: 'Hybrid', specialisationId: 'spec_2' },
        { id: 'wc_6', name: 'On-site', specialisationId: 'spec_2' },
        { id: 'wc_7', name: 'Remote', specialisationId: 'spec_3' },
        { id: 'wc_8', name: 'Hybrid', specialisationId: 'spec_3' },
        { id: 'wc_9', name: 'On-site', specialisationId: 'spec_3' },
        { id: 'wc_10', name: 'Remote', specialisationId: 'spec_4' },
        { id: 'wc_11', name: 'Hybrid', specialisationId: 'spec_4' },
        { id: 'wc_12', name: 'On-site', specialisationId: 'spec_4' },
      ];

      this.vm.update((v) => ({
        ...v,
        roles: mockRoles,
        specialisations: mockSpecialisations,
        workContexts: mockWorkContexts,
        state: 'wizard',
        isLoading: false,
        errorCode: null,
        errorMessage: null,
      }));

      // Apply role-template defaults when a role is selected (this would come from IW8-096)
      // For now, we'll simulate this behavior
    } catch (err) {
      console.error('Failed to load initial data:', err);
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        isLoading: false,
        errorCode: 'LOAD_FAILED',
        errorMessage: 'Failed to load role data. Please try again.',
      }));
    }
  }

  // ── Role Search ─────────────────────────────────────────────────────────
  onRoleSearchChange(): void {
    // Reset specialisation and work context when role search changes
    // (unless there's an active selection that still matches)
    this.vm.update((v) => ({
      ...v,
      roleSearchQuery: v.roleSearchQuery,
      selectedSpecialisationId: null,
      selectedWorkContextId: null,
      roleTemplateDefaults: null,
    }));
  }

  onRoleSelect(roleId: string): void {
    this.vm.update((v) => ({
      ...v,
      selectedRoleId: roleId,
      selectedSpecialisationId: null,
      selectedWorkContextId: null,
      roleTemplateDefaults: null,
    }));

    // In a real implementation, we would fetch role-template defaults here
    // using the GraphQL query from IW8-096
    this.applyRoleTemplateDefaults(roleId);
  }

  private async applyRoleTemplateDefaults(roleId: string): Promise<void> {
    // This would call the GraphQL query exposed by IW8-096
    // For now, simulate with mock data based on roleId

    const roleTemplateDefaultsMap: Record<string, RoleTemplateDefaults> = {
      role_1: {
        // Software Engineer
        requirements: {
          experience: '2-5 years',
          education: 'Bachelors in Computer Science or related',
          language: 'English proficiency',
        },
        skills: ['JavaScript/TypeScript', 'React/Angular/Vue', 'Node.js', 'REST APIs', 'Git'],
        credentials: [
          'AWS Certified Developer',
          'Azure Developer Associate',
          'Google Cloud Professional Developer',
        ],
        assets: ['GitHub portfolio', 'Personal website', 'Open source contributions'],
        screening: [
          'Technical coding assessment',
          'System design interview',
          'Behavioral interview',
        ],
      },
      role_2: {
        // Data Scientist
        requirements: {
          experience: '3-7 years',
          education: 'Masters in Statistics, Mathematics, or Data Science',
          language: 'English proficiency',
        },
        skills: [
          'Python/R',
          'SQL',
          'Machine Learning',
          'Statistical analysis',
          'Data visualization',
        ],
        credentials: [
          'AWS Certified Machine Learning Specialty',
          'Google Professional Data Engineer',
          'Azure Data Scientist Associate',
        ],
        assets: ['Kaggle profile', 'GitHub ML projects', 'Published research papers'],
        screening: [
          'Technical case study',
          'Machine learning technical interview',
          'Product sense interview',
        ],
      },
      role_3: {
        // Product Manager
        requirements: {
          experience: '4-8 years',
          education: 'Bachelors in Business, Engineering, or related field',
          language: 'English proficiency',
        },
        skills: [
          'Product strategy',
          'Roadmap planning',
          'User story writing',
          'Agile/Scrum',
          'Data analysis',
        ],
        credentials: [
          'Certified Scrum Product Owner (CSPO)',
          'Pragmatic Marketing Certified',
          'AIPMM Certified Product Manager',
        ],
        assets: [
          'Product portfolio',
          'Case studies of launched products',
          'Metrics demonstrating impact',
        ],
        screening: [
          'Product design exercise',
          'Strategy case study',
          'Leadership and communication interview',
        ],
      },
      // Default for other roles
    };

    const defaults = roleTemplateDefaultsMap[roleId] || {
      requirements: {
        experience: 'Not specified',
        education: 'Not specified',
        language: 'Not specified',
      },
      skills: [],
      credentials: [],
      assets: [],
      screening: [],
    };

    this.vm.update((v) => ({
      ...v,
      roleTemplateDefaults: defaults,
    }));
  }

  // ── Specialisation Selection ────────────────────────────────────────────
  onSpecialisationSelect(specialisationId: string): void {
    this.vm.update((v) => ({
      ...v,
      selectedSpecialisationId: specialisationId,
      selectedWorkContextId: null,
    }));
  }

  // ── Work Context Selection ──────────────────────────────────────────────
  onWorkContextSelect(workContextId: string): void {
    this.vm.update((v) => ({
      ...v,
      selectedWorkContextId: workContextId,
    }));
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
    if (!this.vm().selectedRoleId) {
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        errorCode: 'VALIDATION_FAILED',
        errorMessage: 'Please select a role',
      }));
      return;
    }

    if (!this.vm().selectedSpecialisationId) {
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        errorCode: 'VALIDATION_FAILED',
        errorMessage: 'Please select a specialisation',
      }));
      return;
    }

    if (!this.vm().selectedWorkContextId) {
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        errorCode: 'VALIDATION_FAILED',
        errorMessage: 'Please select a work context',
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
        errorMessage:
          'Failed to submit role/specialisation/work-context selection. Please try again.',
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
      currentStep: 'role',
      selectedRoleId: null,
      selectedSpecialisationId: null,
      selectedWorkContextId: null,
      roleSearchQuery: '',
      roleTemplateDefaults: null,
      errorCode: null,
      errorMessage: null,
    }));
  }

  // ── Helper Methods ───────────────────────────────────────────────────────
  private delay(ms: number): Promise<void> {
    return new Promise((resolve) => setTimeout(resolve, ms));
  }
}
