import { Component, ChangeDetectionStrategy, inject, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { Apollo } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';

// ── Types ──────────────────────────────────────────────────────────────────
type WizardState = 'loading' | 'wizard' | 'submitting' | 'success' | 'error';
type StepId = 'skills' | 'credentials' | 'assets';

interface WizardStep {
  id: StepId;
  label: string;
  order: number;
}

interface SkillOption {
  id: string;
  name: string;
  category: string;
}

interface CredentialOption {
  id: string;
  name: string;
  issuingAuthority: string;
}

interface AssetOption {
  id: string;
  name: string;
  type: string;
}

type RequirementLevel = 'required' | 'preferred' | 'optional';
type BlockWarnLevel = 'block' | 'warn';
type LevelType = RequirementLevel | BlockWarnLevel;

interface ViewModel {
  state: WizardState;
  currentStep: StepId;
  steps: WizardStep[];
  skills: SkillOption[];
  credentials: CredentialOption[];
  assets: AssetOption[];
  selectedSkillIds: string[];
  selectedCredentialIds: string[];
  selectedAssetIds: string[];
  skillSearchQuery: string;
  credentialSearchQuery: string;
  assetSearchQuery: string;
  isLoading: boolean;
  errorCode: string | null;
  errorMessage: string | null;
  submitLoading: boolean;
  // For tracking required/preferred/optional and block/warn levels
  skillLevels: Record<string, RequirementLevel | BlockWarnLevel>;
  credentialLevels: Record<string, RequirementLevel | BlockWarnLevel>;
  assetLevels: Record<string, RequirementLevel | BlockWarnLevel>;
}

const WIZARD_STEPS: WizardStep[] = [
  { id: 'skills', label: 'Skills', order: 1 },
  { id: 'credentials', label: 'Credentials', order: 2 },
  { id: 'assets', label: 'Assets', order: 3 },
];

const DEFAULT_SKILLS: SkillOption[] = [
  { id: 'skill_1', name: 'JavaScript/TypeScript', category: 'Programming' },
  { id: 'skill_2', name: 'Python', category: 'Programming' },
  { id: 'skill_3', name: 'Java', category: 'Programming' },
  { id: 'skill_4', name: 'React', category: 'Frontend' },
  { id: 'skill_5', name: 'Angular', category: 'Frontend' },
  { id: 'skill_6', name: 'Vue.js', category: 'Frontend' },
  { id: 'skill_7', name: 'Node.js', category: 'Backend' },
  { id: 'skill_8', name: 'SQL', category: 'Database' },
  { id: 'skill_9', name: 'AWS', category: 'Cloud' },
  { id: 'skill_10', name: 'Azure', category: 'Cloud' },
  { id: 'skill_11', name: 'Docker', category: 'DevOps' },
  { id: 'skill_12', name: 'Kubernetes', category: 'DevOps' },
];

const DEFAULT_CREDENTIALS: CredentialOption[] = [
  {
    id: 'cred_1',
    name: 'AWS Certified Solutions Architect',
    issuingAuthority: 'Amazon Web Services',
  },
  {
    id: 'cred_2',
    name: 'Microsoft Certified: Azure Administrator Associate',
    issuingAuthority: 'Microsoft',
  },
  {
    id: 'cred_3',
    name: 'Google Cloud Professional Cloud Architect',
    issuingAuthority: 'Google Cloud',
  },
  {
    id: 'cred_4',
    name: 'Oracle Certified Professional, Java SE Programmer',
    issuingAuthority: 'Oracle',
  },
  { id: 'cred_5', name: 'Certified ScrumMaster (CSM)', issuingAuthority: 'Scrum Alliance' },
  { id: 'cred_6', name: 'Project Management Professional (PMP)', issuingAuthority: 'PMI' },
  {
    id: 'cred_7',
    name: 'CISSP: Certified Information Systems Security Professional',
    issuingAuthority: '(ISC)²',
  },
  { id: 'cred_8', name: 'CompTIA Security+', issuingAuthority: 'CompTIA' },
];

const DEFAULT_ASSETS: AssetOption[] = [
  { id: 'asset_1', name: 'GitHub Portfolio', type: 'Code Repository' },
  { id: 'asset_2', name: 'Personal Website/Blog', type: 'Web Presence' },
  { id: 'asset_3', name: 'LinkedIn Profile', type: 'Professional Network' },
  { id: 'asset_4', name: 'Docker Hub Repository', type: 'Container Registry' },
  { id: 'asset_5', name: 'Kaggle Profile', type: 'Data Science Platform' },
  { id: 'asset_6', name: 'Behance Portfolio', type: 'Design Portfolio' },
  { id: 'asset_7', name: 'Figma Community Profile', type: 'Design Tool' },
  { id: 'asset_8', name: 'Postman API Collection', type: 'API Development' },
];

// ── Component ──────────────────────────────────────────────────────────────
@Component({
  selector: 'iw-build-skills-credential-and-asset-requirement-step',
  standalone: true,
  imports: [FormsModule, CommonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './build-skills-credential-and-asset-requirement-step.component.html',
  styleUrl: './build-skills-credential-and-asset-requirement-step.component.scss',
})
export class BuildSkillsCredentialAndAssetRequirementStepComponent {
  private readonly apollo = inject(Apollo);

  readonly vm = signal<ViewModel>({
    state: 'loading',
    currentStep: 'skills',
    steps: WIZARD_STEPS,
    skills: [],
    credentials: [],
    assets: [],
    selectedSkillIds: [],
    selectedCredentialIds: [],
    selectedAssetIds: [],
    skillSearchQuery: '',
    credentialSearchQuery: '',
    assetSearchQuery: '',
    isLoading: false,
    errorCode: null,
    errorMessage: null,
    submitLoading: false,
    skillLevels: {},
    credentialLevels: {},
    assetLevels: {},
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
  readonly skillSearchQuery = computed(() => this.vm().skillSearchQuery);
  readonly credentialSearchQuery = computed(() => this.vm().credentialSearchQuery);
  readonly assetSearchQuery = computed(() => this.vm().assetSearchQuery);
  readonly selectedSkillIds = computed(() => this.vm().selectedSkillIds);
  readonly selectedCredentialIds = computed(() => this.vm().selectedCredentialIds);
  readonly selectedAssetIds = computed(() => this.vm().selectedAssetIds);
  readonly submitLoading = computed(() => this.vm().submitLoading);
  readonly skillLevels = computed(() => this.vm().skillLevels);
  readonly credentialLevels = computed(() => this.vm().credentialLevels);
  readonly assetLevels = computed(() => this.vm().assetLevels);
  readonly errorMessage = computed(() => this.vm().errorMessage);
  readonly steps = computed(() => this.vm().steps);

  readonly filteredSkills = computed(() => {
    const query = this.vm().skillSearchQuery.toLowerCase().trim();
    if (!query) return this.vm().skills;
    return this.vm().skills.filter(
      (skill) =>
        skill.name.toLowerCase().includes(query) || skill.category.toLowerCase().includes(query),
    );
  });

  readonly filteredCredentials = computed(() => {
    const query = this.vm().credentialSearchQuery.toLowerCase().trim();
    if (!query) return this.vm().credentials;
    return this.vm().credentials.filter(
      (cred) =>
        cred.name.toLowerCase().includes(query) ||
        cred.issuingAuthority.toLowerCase().includes(query),
    );
  });

  readonly filteredAssets = computed(() => {
    const query = this.vm().assetSearchQuery.toLowerCase().trim();
    if (!query) return this.vm().assets;
    return this.vm().assets.filter(
      (asset) =>
        asset.name.toLowerCase().includes(query) || asset.type.toLowerCase().includes(query),
    );
  });

  // ── Lifecycle ───────────────────────────────────────────────────────────
  async ngOnInit(): Promise<void> {
    console.log('ngOnInit called');
    await this.loadInitialData();
  }

  // ── Data Loading ───────────────────────────────────────────────────────
  private async loadInitialData(): Promise<void> {
    console.log('loadInitialData: start');
    this.vm.update((v) => ({ ...v, state: 'loading', isLoading: true }));
    console.log('loadInitialData: after first update, state:', this.vm().state);
    try {
      // Simulate async data loading
      await new Promise((resolve) => setTimeout(resolve, 0));
      console.log('loadInitialData: after promise, before second update, state:', this.vm().state);
      // Mock data for demonstration - in real implementation, these would come from GraphQL queries
      // based on the IW8-099 dependency (role/specialisation/work-context wizard step)
      this.vm.update((v) => ({
        ...v,
        skills: DEFAULT_SKILLS,
        credentials: DEFAULT_CREDENTIALS,
        assets: DEFAULT_ASSETS,
        state: 'wizard',
        isLoading: false,
        errorCode: null,
        errorMessage: null,
        // Initialize default levels (all optional by default)
        skillLevels: Object.fromEntries(
          DEFAULT_SKILLS.map((skill) => [skill.id, 'optional'] as const),
        ),
        credentialLevels: Object.fromEntries(
          DEFAULT_CREDENTIALS.map((cred) => [cred.id, 'optional'] as const),
        ),
        assetLevels: Object.fromEntries(
          DEFAULT_ASSETS.map((asset) => [asset.id, 'optional'] as const),
        ),
      }));
      console.log('loadInitialData: after second update, state:', this.vm().state);
    } catch (err) {
      console.error('Failed to load initial data:', err);
      this.vm.update((v) => ({
        ...v,
        state: 'error',
        isLoading: false,
        errorCode: 'LOAD_FAILED',
        errorMessage: 'Failed to load skill/credential/asset data. Please try again.',
      }));
    }
  }

  // ── Skill Search & Selection ──────────────────────────────────────────────────────────────────
  onSkillSearchChange(): void {
    // Reset selections when search changes (optional behavior)
    this.vm.update((v) => ({
      ...v,
      skillSearchQuery: v.skillSearchQuery,
    }));
  }

  onSkillSelect(skillId: string): void {
    this.vm.update((v) => {
      const selectedIds = v.selectedSkillIds.includes(skillId)
        ? v.selectedSkillIds.filter((id) => id !== skillId)
        : [...v.selectedSkillIds, skillId];
      return {
        ...v,
        selectedSkillIds: selectedIds,
      };
    });
  }

  // ── Credential Search & Selection ───────────────────────────────────────
  onCredentialSearchChange(): void {
    this.vm.update((v) => ({
      ...v,
      credentialSearchQuery: v.credentialSearchQuery,
    }));
  }

  onCredentialSelect(credentialId: string): void {
    this.vm.update((v) => {
      const selectedIds = v.selectedCredentialIds.includes(credentialId)
        ? v.selectedCredentialIds.filter((id) => id !== credentialId)
        : [...v.selectedCredentialIds, credentialId];
      return {
        ...v,
        selectedCredentialIds: selectedIds,
      };
    });
  }

  // ── Asset Search & Selection ────────────────────────────────────────────
  onAssetSearchChange(): void {
    this.vm.update((v) => ({
      ...v,
      assetSearchQuery: v.assetSearchQuery,
    }));
  }

  onAssetSelect(assetId: string): void {
    this.vm.update((v) => {
      const selectedIds = v.selectedAssetIds.includes(assetId)
        ? v.selectedAssetIds.filter((id) => id !== assetId)
        : [...v.selectedAssetIds, assetId];
      return {
        ...v,
        selectedAssetIds: selectedIds,
      };
    });
  }

  // ── Requirement Level Setting ───────────────────────────────────────────
  setSkillLevel(skillId: string, level: RequirementLevel | BlockWarnLevel): void {
    this.vm.update((v) => ({
      ...v,
      skillLevels: {
        ...v.skillLevels,
        [skillId]: level,
      },
    }));
  }

  setCredentialLevel(credentialId: string, level: RequirementLevel | BlockWarnLevel): void {
    this.vm.update((v) => ({
      ...v,
      credentialLevels: {
        ...v.credentialLevels,
        [credentialId]: level,
      },
    }));
  }

  setAssetLevel(assetId: string, level: RequirementLevel | BlockWarnLevel): void {
    this.vm.update((v) => ({
      ...v,
      assetLevels: {
        ...v.assetLevels,
        [assetId]: level,
      },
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

    // Validate that we have at least some selections (can be empty based on requirements)
    // In a real implementation, we might have specific validation rules
    this.vm.update((v) => ({ ...v, state: 'submitting', submitLoading: true, errorCode: null }));

    try {
      // In a real implementation, this would submit the data to the backend
      // For now, simulate successful submission
      await new Promise((resolve) => setTimeout(resolve, 1500));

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
        errorMessage: 'Failed to submit skill/credential/asset selections. Please try again.',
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
      currentStep: 'skills',
      selectedSkillIds: [],
      selectedCredentialIds: [],
      selectedAssetIds: [],
      skillSearchQuery: '',
      credentialSearchQuery: '',
      assetSearchQuery: '',
      skillLevels: Object.fromEntries(
        this.vm().skills.map((skill) => [skill.id, 'optional'] as const),
      ),
      credentialLevels: Object.fromEntries(
        this.vm().credentials.map((cred) => [cred.id, 'optional'] as const),
      ),
      assetLevels: Object.fromEntries(
        this.vm().assets.map((asset) => [asset.id, 'optional'] as const),
      ),
      errorCode: null,
      errorMessage: null,
    }));
  }

  // ── Helper Methods ───────────────────────────────────────────────────────
  private delay(ms: number): Promise<void> {
    return new Promise((resolve) => setTimeout(resolve, ms));
  }

  // Helper methods for templates
  isSkillSelected(skillId: string): boolean {
    return this.vm().selectedSkillIds.includes(skillId);
  }

  isCredentialSelected(credentialId: string): boolean {
    return this.vm().selectedCredentialIds.includes(credentialId);
  }

  isAssetSelected(assetId: string): boolean {
    return this.vm().selectedAssetIds.includes(assetId);
  }

  getSkillLevel(skillId: string): LevelType | undefined {
    return this.vm().skillLevels[skillId];
  }

  getCredentialLevel(credentialId: string): LevelType | undefined {
    return this.vm().credentialLevels[credentialId];
  }

  getAssetLevel(assetId: string): LevelType | undefined {
    return this.vm().assetLevels[assetId];
  }

  getSkillName(skillId: string): string {
    const skill = this.vm().skills.find((s) => s.id === skillId);
    return skill ? skill.name : '';
  }

  getSkillLevelDisplay(level: LevelType | undefined): string {
    return level ?? '';
  }

  getCredentialName(credentialId: string): string {
    const cred = this.vm().credentials.find((c) => c.id === credentialId);
    return cred ? cred.name : '';
  }

  getCredentialLevelDisplay(level: LevelType | undefined): string {
    return level ?? '';
  }

  getAssetName(assetId: string): string {
    const asset = this.vm().assets.find((a) => a.id === assetId);
    return asset ? asset.name : '';
  }

  getAssetLevelDisplay(level: LevelType | undefined): string {
    return level ?? '';
  }
}
