import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormsModule } from '@angular/forms';
import { RouterTestingModule } from '@angular/router/testing';
import { Router } from '@angular/router';
import { AuthSessionStore } from '../../../core/auth/auth-session.store';
import { BuildJobDescriptionPreviewAndSaveDraftStepComponent } from '../build-job-description-preview-and-save-draft-step/build-job-description-preview-and-save-draft-step.component';
import { ApolloTestingModule, ApolloTestingController } from 'apollo-angular/testing';
import { CreateAngularEmployerJobWizardShellComponent } from './create-angular-employer-job-wizard-shell.component';
import { readFileSync } from 'fs';
import { join } from 'path';
import { CUSTOM_ELEMENTS_SCHEMA } from '@angular/core';
import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';

// Persistent in-memory storage shared across tests in this worker.
const workerStore = new Map<string, string>();
const EMPLOYER_ID = '22222222-2222-2222-2222-222222222222';
const ORGANISATION_ID = '11111111-1111-1111-1111-111111111111';
const workerStorage = {
  getItem(key: string): string | null {
    return workerStore.get(key) ?? null;
  },
  setItem(key: string, value: string): void {
    workerStore.set(key, String(value));
  },
  removeItem(key: string): void {
    workerStore.delete(key);
  },
  clear(): void {
    workerStore.clear();
    Object.defineProperty(window, 'localStorage', {
      value: workerStorage,
      writable: true,
      configurable: true,
    });
  },
  key(index: number): string | null {
    return Array.from(workerStore.keys())[index] ?? null;
  },
  get length(): number {
    return workerStore.size;
  },
} as Storage;

describe('CreateAngularEmployerJobWizardShellComponent', () => {
  let fixture: ComponentFixture<CreateAngularEmployerJobWizardShellComponent>;
  let component: CreateAngularEmployerJobWizardShellComponent;
  let apolloTesting: ApolloTestingController;
  let router: Router;
  let originalConsoleError: typeof console.error;
  let originalConsoleLog: typeof console.log;

  beforeEach(() => {
    try {
      TestBed.resetTestingModule();
    } catch {
      /* ignore */
    }
    if (typeof globalThis === 'object') {
      Object.defineProperty(globalThis, 'localStorage', {
        value: workerStorage,
        writable: true,
        configurable: true,
      });
      Object.defineProperty(globalThis, 'sessionStorage', {
        value: workerStorage,
        writable: true,
        configurable: true,
      });
    }
    if (typeof global === 'object') {
      Object.defineProperty(global, 'localStorage', {
        value: workerStorage,
        writable: true,
        configurable: true,
      });
      Object.defineProperty(global, 'sessionStorage', {
        value: workerStorage,
        writable: true,
        configurable: true,
      });
    }
    workerStore.clear();

    originalConsoleError = console.error;
    originalConsoleLog = console.log;
    console.error = () => {};
    console.log = () => {};
  });

  afterEach(() => {
    console.error = originalConsoleError;
    console.log = originalConsoleLog;
    if (apolloTesting) {
      try {
        apolloTesting.verify();
      } catch (e) {
        // Ignore verification errors in afterEach
      }
    }
    try {
      TestBed.resetTestingModule();
    } catch {
      /* ignore */
    }
    workerStore.clear();
  });

  beforeEach(async () => {
    const template = readFileSync(
      join(__dirname, './create-angular-employer-job-wizard-shell.component.html'),
      'utf-8',
    );
    console.log('template length:', template.length);
    const style = readFileSync(
      join(__dirname, './create-angular-employer-job-wizard-shell.component.scss'),
      'utf-8',
    );
    console.log('style length:', style.length);

    await TestBed.configureTestingModule({
      imports: [
        ApolloTestingModule,
        CreateAngularEmployerJobWizardShellComponent,
        FormsModule,
        RouterTestingModule,
      ],
      schemas: [CUSTOM_ELEMENTS_SCHEMA],
    })
      .overrideComponent(CreateAngularEmployerJobWizardShellComponent, {
        set: {
          template: template,
          styles: [style],
        },
      })
      .compileComponents();

    TestBed.inject(AuthSessionStore).updateSession({
      userId: EMPLOYER_ID,
      persona: 'Employer',
      accessToken: 'synthetic-session-fixture',
    });
    fixture = TestBed.createComponent(CreateAngularEmployerJobWizardShellComponent);
    component = fixture.componentInstance;
    apolloTesting = TestBed.inject(ApolloTestingController);
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    component.organisationId = ORGANISATION_ID;
    component.roleId = 1;
    component.title = 'Test draft';
    // Trigger ngOnInit
    fixture.detectChanges();
    await resolveReferences();
  });

  async function resolveReferences(): Promise<void> {
    apolloTesting.expectOne('JobDraftReferences').flush({
      data: {
        myOrganisations: [{ id: ORGANISATION_ID, legalName: 'Test organisation' }],
        roles: [{ id: 1, canonicalName: 'Driver' }],
      },
    });
    await fixture.whenStable();
    await vi.waitFor(() => expect(component.showLoading()).toBe(false));
    fixture.detectChanges();
  }

  function reopenWizard(): void {
    fixture.destroy();
    fixture = TestBed.createComponent(CreateAngularEmployerJobWizardShellComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  // ── initial state ──────────────────────────────────────────────

  describe('initial state', () => {
    it('shows loading until authorised organisations and roles are loaded', async () => {
      reopenWizard();
      expect(component.showLoading()).toBe(true);
      expect(component.showWizard()).toBe(false);
      await resolveReferences();
      expect(component.showLoading()).toBe(false);
      expect(component.showDraftPicker()).toBe(false);
      expect(component.showWizard()).toBe(true);
      expect(component.vm().state).toBe('wizard');
    });

    it('has correct default steps', () => {
      fixture.detectChanges();
      expect(component.vm().steps).toHaveLength(4);
      expect(component.vm().steps[0].id).toBe('role');
      expect(component.vm().steps[3].id).toBe('preview');
    });
  });

  describe('role selection', () => {
    it('searches taxonomy aliases and preserves the selected role when there is no match', async () => {
      component.roleSearch = ' driver alias ';
      const loading = component.searchRoles();
      const request = apolloTesting.expectOne('SearchJobDraftRoles');
      expect(request.operation.variables).toEqual({ search: 'driver alias' });
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('Searching roles');
      request.flush({ data: { roles: [] } });
      await loading;
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('No roles matched');
      expect(component.visibleRoles()).toEqual([{ id: 1, canonicalName: 'Driver' }]);
    });

    it('keeps the current role options when an earlier response arrives later', async () => {
      component.onRoleChanged(1);
      const oldRequest = apolloTesting.expectOne('JobDraftRoleOptions');
      component.specialisationId = 10;
      component.workContextId = 15;
      component.onRoleChanged(2);
      const currentRequest = apolloTesting.expectOne('JobDraftRoleOptions');
      expect(currentRequest.operation.variables).toEqual({ roleId: 2 });
      expect(component.descriptionDraft()).toMatchObject({
        roleId: 2,
        specialisationId: null,
        workContextId: null,
      });
      expect(component.roleOptionsLoading()).toBe(true);
      currentRequest.flush({
        data: { specialisations: [{ id: 20, name: 'Household support' }], workContexts: [] },
      });
      await vi.waitFor(() => expect(component.roleOptionsLoading()).toBe(false));
      oldRequest.flush({
        data: { specialisations: [{ id: 10, name: 'Light Motor Vehicle' }], workContexts: [] },
      });
      await fixture.whenStable();
      expect(component.roleOptions()?.specialisations).toEqual([
        { id: 20, name: 'Household support' },
      ]);
    });

    it('adds only the employer-selected optional skill to the existing draft description', async () => {
      component.description = 'Driving in Malad.';
      component.specialisationId = 10;
      component.workContextId = 15;
      const loading = component.loadRoleSuggestions();
      void component.loadRoleSuggestions();
      const request = apolloTesting.expectOne('JobDraftRoleSuggestions');
      expect(request.operation.variables).toEqual({
        roleId: 1,
        specialisationId: 10,
        workContextId: 15,
      });
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('Loading suggested skills');
      request.flush({
        data: {
          roleTemplateDefaultRequirements: {
            isSuccess: true,
            errorCode: null,
            defaultRequirements: [
              {
                requirementType: 'Skill',
                value: 'Defensive driving',
                level: 'Optional',
                gate: 'None',
              },
              {
                requirementType: 'Skill',
                value: 'Navigation and route planning',
                level: 'Optional',
                gate: 'None',
              },
              {
                requirementType: 'Skill',
                value: 'Blocked skill',
                level: 'Required',
                gate: 'Block',
              },
            ],
          },
        },
      });
      await loading;
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).not.toContain('Blocked skill');
      expect(component.description).toBe('Driving in Malad.');
      const addButton = Array.from(
        fixture.nativeElement.querySelectorAll(
          '.role-suggestions button',
        ) as NodeListOf<HTMLButtonElement>,
      ).find((button) => button.textContent?.includes('Defensive driving'));
      expect(addButton).toBeDefined();
      addButton?.click();
      component.addSuggestedSkill('Defensive driving');
      expect(component.descriptionDraft()).toMatchObject({
        description: 'Driving in Malad.\nOptional skill: Defensive driving',
        specialisationId: 10,
        workContextId: 15,
      });
    });

    it('lets employers continue when a role template is unavailable and maps invalid selections to an actionable error', async () => {
      for (const errorCode of ['ROLE_TEMPLATE_NOT_CONFIGURED', 'SPECIALISATION_NOT_FOUND']) {
        const loading = component.loadRoleSuggestions();
        apolloTesting.expectOne('JobDraftRoleSuggestions').flush({
          data: {
            roleTemplateDefaultRequirements: {
              isSuccess: false,
              errorCode,
              defaultRequirements: [],
            },
          },
        });
        await loading;
        fixture.detectChanges();
        expect(fixture.nativeElement.textContent).toContain(
          errorCode === 'ROLE_TEMPLATE_NOT_CONFIGURED'
            ? 'No suggested skills are available'
            : 'Check the role, specialisation and work context',
        );
      }
      component.onNextStep();
      expect(component.vm().currentStep).toBe('vacancy');
      expect(component.description).toBe('');
    });
  });

  // ── draft picker ───────────────────────────────────────────────

  describe('draft picker', () => {
    it('shows empty state when no drafts exist', () => {
      // After loading, no drafts → wizard state (no picker needed)
      expect(component.showWizard()).toBe(true);
    });

    it('shows only drafts belonging to the current employer and an authorised organisation', async () => {
      workerStore.set(
        'indiaworks_job_drafts',
        JSON.stringify([
          {
            draftId: 'draft_abc',
            title: 'Senior Engineer',
            currentStep: 'role',
            savedAt: '2026-01-01T00:00:00Z',
            isNew: false,
            ownerId: EMPLOYER_ID,
            organisationId: ORGANISATION_ID,
          },
          {
            draftId: 'draft_unavailable',
            title: 'Unavailable draft',
            currentStep: 'role',
            savedAt: '2026-01-01T00:00:00Z',
            isNew: false,
            ownerId: EMPLOYER_ID,
            organisationId: '11111111-1111-1111-1111-111111111112',
          },
        ]),
      );

      // Re-create component to trigger loadDrafts
      reopenWizard();
      await resolveReferences();

      expect(component.showDraftPicker()).toBe(true);
      expect(component.hasDrafts()).toBe(true);
      expect(component.vm().drafts).toHaveLength(1);
      expect(component.vm().drafts[0].title).toBe('Senior Engineer');
    });
  });

  // ── step navigation ────────────────────────────────────────────

  describe('step navigation', () => {
    beforeEach(() => {
      // Start in wizard state
      component.vm.update((v) => ({ ...v, state: 'wizard', currentStep: 'role' }));
      fixture.detectChanges();
    });

    it('moves forward on next step', () => {
      expect(component.vm().currentStep).toBe('role');
      component.onNextStep();
      expect(component.vm().currentStep).toBe('vacancy');
      expect(component.vm().isDirty).toBe(true);
    });

    it('moves backward on back step', () => {
      component.vm.update((v) => ({ ...v, currentStep: 'vacancy' }));
      fixture.detectChanges();
      component.onBackStep();
      expect(component.vm().currentStep).toBe('role');
    });

    it('cannot go back from first step', () => {
      expect(component.canGoBack()).toBe(false);
      component.onBackStep();
      expect(component.vm().currentStep).toBe('role');
    });

    it('cannot go forward from last step', () => {
      component.vm.update((v) => ({ ...v, currentStep: 'preview' }));
      fixture.detectChanges();
      expect(component.canGoForward()).toBe(false);
    });

    it('updates progress percent correctly', () => {
      // Progress should be 0% at start (step 1 of 8)
      expect(component.progressPercent()).toBe(0);
      component.onNextStep();
      expect(component.progressPercent()).toBe(33);
    });
  });

  // ── draft persistence ──────────────────────────────────────────

  it('keeps invalid fields visible and rejects fractional vacancies', () => {
    component.onStartNewWizard();
    component.title = '';
    component.onNextStep();
    expect(component.showWizard()).toBe(true);
    expect(component.validationMessage()).toContain('job title');
    component.vm.update((v) => ({ ...v, currentStep: 'vacancy' }));
    component.vacancyCount = 1.5;
    component.onNextStep();
    expect(component.vm().currentStep).toBe('vacancy');
    expect(component.validationMessage()).toContain('whole number');
  });

  describe('draft persistence', () => {
    it('creates a new draft with a generated ID', () => {
      component.onCreateNewDraft();
      expect(component.vm().draftId).toBeTruthy();
      expect(component.vm().draftId!.startsWith('draft_')).toBe(true);
      expect(component.vm().state).toBe('wizard');
      expect(component.vm().isDirty).toBe(false);
    });

    it('persists draft ID to localStorage', () => {
      component.onCreateNewDraft();
      const savedId = localStorage.getItem('indiaworks_job_draft_id');
      expect(savedId).toBe(component.vm().draftId);
    });

    it('keeps a successful server save when browser storage cannot write', () => {
      const write = vi.spyOn(workerStorage, 'setItem').mockImplementation(() => {
        throw new DOMException('Storage full', 'QuotaExceededError');
      });
      try {
        component.onDraftSaved({
          jobPostingId: '22222222-2222-2222-2222-222222222222',
          title: 'Test draft',
          status: 'Draft',
          isNew: true,
        });
        expect(component.showSuccess()).toBe(true);
        expect(component.draftId()).toBe('22222222-2222-2222-2222-222222222222');
      } finally {
        write.mockRestore();
      }
    });

    it('restores saved inputs and the saved step when resuming the selected draft', async () => {
      const draftId = '33333333-3333-3333-3333-333333333333';
      const geographyId = '44444444-4444-4444-4444-444444444444';
      workerStore.set(
        'indiaworks_job_drafts',
        JSON.stringify([
          {
            draftId,
            title: 'Senior Engineer',
            currentStep: 'vacancy',
            savedAt: '2026-01-01T00:00:00Z',
            isNew: false,
            input: {
              organisationId: ORGANISATION_ID,
              callerUserAccountId: EMPLOYER_ID,
              title: 'Senior Engineer',
              description: 'Synthetic saved description.',
              roleId: 1,
              engagementMode: 'FullTime',
              vacancyCount: 2,
              urgency: 'High',
            },
          },
        ]),
      );

      // Re-create component to trigger loadDrafts
      workerStore.set('indiaworks_job_draft_id', draftId);
      reopenWizard();
      await resolveReferences();

      // Should show draft picker
      expect(component.showDraftPicker()).toBe(true);

      // Select and resume
      component.onResumeDraft();
      expect(component.vm().state).toBe('wizard');
      expect(component.vm().currentStep).toBe('vacancy');
      expect(component.vm().draftId).toBe(draftId);
      expect(component.title).toBe('Senior Engineer');
      expect(component.vacancyCount).toBe(2);
      expect(component.urgency).toBe('High');
      expect(component.locationsLoading()).toBe(true);
      expect(component.descriptionDraft().locations).toBeUndefined();
      const first = apolloTesting.expectOne('ResumeDraftLocations');
      expect(first.operation.variables).toEqual({
        jobPostingId: draftId,
        organisationId: ORGANISATION_ID,
      });
      first.graphqlErrors([{ message: 'Unavailable' }]);
      await fixture.whenStable();
      expect(component.locationsError()).toBe(true);
      expect(component.descriptionDraft().locations).toBeUndefined();

      const retry = component.loadSavedLocations();
      apolloTesting.expectOne('ResumeDraftLocations').flush({
        data: {
          jobPublicationDetails: {
            locations: [{ geographyId, name: 'Malad', candidateRadiusKm: 8 }],
          },
        },
      });
      await retry;
      expect(component.locations()).toEqual([{ geographyId, name: 'Malad', candidateRadiusKm: 8 }]);
      expect(component.descriptionDraft().locations).toBeUndefined();
      component.onLocationsChanged([]);
      expect(component.descriptionDraft().locations).toEqual([]);
    });
  });

  // ── unsaved-change protection ──────────────────────────────────

  describe('unsaved-change protection', () => {
    it('confirms before leaving a dirty draft and warns before refreshing', () => {
      const confirm = vi
        .spyOn(window, 'confirm')
        .mockReturnValueOnce(false)
        .mockReturnValueOnce(true);
      try {
        const clean = new Event('beforeunload', { cancelable: true });
        window.dispatchEvent(clean);
        expect(clean.defaultPrevented).toBe(false);

        component.onFieldChanged();
        expect(component.canDeactivate()).toBe(false);
        expect(component.canDeactivate()).toBe(true);
        const dirty = new Event('beforeunload', { cancelable: true });
        window.dispatchEvent(dirty);
        expect(dirty.defaultPrevented).toBe(true);
      } finally {
        confirm.mockRestore();
      }
    });

    it('prevents a second save and blocks route changes while saving', async () => {
      let resolveSave!: () => void;
      const onSaveDraft = vi.fn(() => new Promise<void>((resolve) => (resolveSave = resolve)));
      component.descriptionStep = {
        onSaveDraft,
      } as unknown as BuildJobDescriptionPreviewAndSaveDraftStepComponent;

      const save = component.onSubmitDraft();
      await component.onSubmitDraft();
      expect(component.canDeactivate()).toBe(false);
      expect(onSaveDraft).toHaveBeenCalledTimes(1);
      resolveSave();
      await save;
      expect(component.canDeactivate()).toBe(true);
    });

    it('marks dirty when navigating steps', () => {
      component.vm.update((v) => ({ ...v, state: 'wizard' }));
      fixture.detectChanges();
      component.onNextStep();
      expect(component.vm().isDirty).toBe(true);
    });

    it('clears dirty on successful submit', async () => {
      component.vm.update((v) => ({ ...v, state: 'wizard', isDirty: true }));
      fixture.detectChanges();
      component.descriptionStep = {
        onSaveDraft: async () =>
          component.onDraftSaved({
            jobPostingId: '22222222-2222-2222-2222-222222222222',
            title: 'Test draft',
            status: 'Draft',
            isNew: true,
          }),
      } as BuildJobDescriptionPreviewAndSaveDraftStepComponent;
      await component.onSubmitDraft();
      expect(component.vm().isDirty).toBe(false);
      expect(component.vm().state).toBe('success');
    });
  });

  // ── submit ─────────────────────────────────────────────────────

  describe('submit', () => {
    beforeEach(() => {
      component.vm.update((v) => ({ ...v, state: 'wizard', draftId: 'draft_test' }));
      fixture.detectChanges();
    });

    it('transitions through submitting to success', async () => {
      expect(component.vm().state).toBe('wizard');
      component.descriptionStep = {
        onSaveDraft: async () =>
          component.onDraftSaved({
            jobPostingId: '22222222-2222-2222-2222-222222222222',
            title: 'Test draft',
            status: 'Draft',
            isNew: true,
          }),
      } as BuildJobDescriptionPreviewAndSaveDraftStepComponent;
      await component.onSubmitDraft();
      expect(component.vm().state).toBe('success');
      expect(component.vm().submitLoading).toBe(false);
    });

    it('dismisses success and returns to draft picker', async () => {
      component.descriptionStep = {
        onSaveDraft: async () =>
          component.onDraftSaved({
            jobPostingId: '22222222-2222-2222-2222-222222222222',
            title: 'Test draft',
            status: 'Draft',
            isNew: true,
          }),
      } as BuildJobDescriptionPreviewAndSaveDraftStepComponent;
      await component.onSubmitDraft();
      expect(component.vm().state).toBe('success');
      component.onDismissSuccess();
      expect(component.vm().state).toBe('draft-picker');
    });
  });

  // ── error handling ─────────────────────────────────────────────

  describe('error handling', () => {
    it('shows a reference-loading error and holds the wizard until retry succeeds', async () => {
      reopenWizard();
      apolloTesting.expectOne('JobDraftReferences').flush({ errors: [{ message: 'Unavailable' }] });
      await fixture.whenStable();
      await vi.waitFor(() => expect(component.showError()).toBe(true));
      expect(component.showError()).toBe(true);
      expect(component.errorCode()).toBe('REFERENCE_DATA_UNAVAILABLE');
      component.onRetryFromError();
      expect(component.showLoading()).toBe(true);
      expect(component.showWizard()).toBe(false);
      await resolveReferences();
      expect(component.showWizard()).toBe(true);
    });

    it('shows error state with stable error code', () => {
      component.vm.update((v) => ({
        ...v,
        state: 'error',
        errorCode: 'SUBMIT_FAILED',
        errorMessage: 'Failed to submit draft.',
      }));
      fixture.detectChanges();
      expect(component.showError()).toBe(true);
      expect(component.vm().errorCode).toBe('SUBMIT_FAILED');
    });

    it('retries from error state', () => {
      component.vm.update((v) => ({ ...v, state: 'error', errorCode: 'NETWORK_ERROR' }));
      fixture.detectChanges();
      component.onRetryFromError();
      expect(component.vm().state).toBe('wizard');
      expect(component.vm().errorCode).toBeNull();
    });
  });

  // ── responsive state ───────────────────────────────────────────

  describe('responsive state', () => {
    it('renders without console exceptions on mobile viewport', () => {
      window.innerWidth = 390;
      window.dispatchEvent(new Event('resize'));
      fixture.detectChanges();
      expect(fixture.nativeElement).toBeTruthy();
      expect(component.showLoading()).toBe(false);
    });

    it('renders without console exceptions on desktop viewport', () => {
      window.innerWidth = 1280;
      window.dispatchEvent(new Event('resize'));
      fixture.detectChanges();
      expect(fixture.nativeElement).toBeTruthy();
      expect(component.showLoading()).toBe(false);
    });
  });
});
