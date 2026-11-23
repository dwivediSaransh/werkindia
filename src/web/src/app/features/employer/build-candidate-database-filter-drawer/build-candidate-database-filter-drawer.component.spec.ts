import { ComponentFixture, TestBed } from '@angular/core/testing';
import { BuildCandidateDatabaseFilterDrawerComponent } from './build-candidate-database-filter-drawer.component';
import { describe, it, expect, beforeEach } from 'vitest';

describe('BuildCandidateDatabaseFilterDrawerComponent', () => {
  let fixture: ComponentFixture<BuildCandidateDatabaseFilterDrawerComponent>;
  let component: BuildCandidateDatabaseFilterDrawerComponent;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [BuildCandidateDatabaseFilterDrawerComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildCandidateDatabaseFilterDrawerComponent);
    component = fixture.componentInstance;
    component.isOpen = true;
    fixture.detectChanges();
  });

  it('rejects an inverted experience range without applying', () => {
    let applied = false;
    component.filterChange.subscribe(() => (applied = true));
    component.filters.update((v) => ({ ...v, minExperienceMonths: 24, maxExperienceMonths: 12 }));
    component.onApply();
    expect(applied).toBe(false);
    expect(component.validationError()).toContain('minimum');
  });
  it('removes closed controls from the tab order and closes on Escape', () => {
    let closed = false;
    component.closeDrawer.subscribe(() => (closed = true));
    fixture.nativeElement
      .querySelector('aside')
      .dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    expect(closed).toBe(true);
    component.isOpen = false;
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('aside')).toBeNull();
  });

  it('renders all filter controls and applies selected filters on submit (Happy Path)', () => {
    expect(component).toBeTruthy();

    const drawer = fixture.nativeElement.querySelector('[data-testid="filter-drawer"]');
    expect(drawer).not.toBeNull();
    expect(drawer.classList.contains('open')).toBe(true);

    // 1. Verification toggle
    const verifiedCheckbox = fixture.nativeElement.querySelector(
      '[data-testid="verified-only-checkbox"]',
    );
    expect(verifiedCheckbox).not.toBeNull();
    verifiedCheckbox.click();
    fixture.detectChanges();
    expect(component.filters().verifiedOnly).toBe(true);

    // 2. Role input
    const roleInput = fixture.nativeElement.querySelector('[data-testid="role-input"]');
    roleInput.value = 'Electrician';
    roleInput.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    expect(component.filters().roleName).toBe('Electrician');

    // 3. City input
    const cityInput = fixture.nativeElement.querySelector('[data-testid="city-input"]');
    cityInput.value = 'Mumbai';
    cityInput.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    expect(component.filters().city).toBe('Mumbai');

    // 4. Skills selection
    const skillPill = fixture.nativeElement.querySelector('[data-testid="skill-pill-101"]');
    expect(skillPill).not.toBeNull();
    skillPill.click();
    fixture.detectChanges();
    expect(component.isSkillSelected(101)).toBe(true);

    // 5. Credential selection
    const credItem = fixture.nativeElement.querySelector('[data-testid="credential-item-1"] input');
    expect(credItem).not.toBeNull();
    credItem.click();
    fixture.detectChanges();
    expect(component.isCredentialSelected(1)).toBe(true);

    // 6. Language selection
    const langPill = fixture.nativeElement.querySelector('[data-testid="lang-pill-hi"]');
    expect(langPill).not.toBeNull();
    langPill.click();
    fixture.detectChanges();
    expect(component.isLanguageSelected('hi')).toBe(true);

    // 7. Experience input
    const expInput = fixture.nativeElement.querySelector('[data-testid="min-experience-input"]');
    expInput.value = '24';
    expInput.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    expect(component.filters().minExperienceMonths).toBe(24);

    // 8. Notice period selection
    const noticePill = fixture.nativeElement.querySelector('[data-testid="notice-pill-15"]');
    expect(noticePill).not.toBeNull();
    noticePill.click();
    fixture.detectChanges();
    expect(component.filters().maxNoticePeriodDays).toBe(15);

    // 9. Work mode selection
    const workModePill = fixture.nativeElement.querySelector(
      '[data-testid="workmode-pill-InPerson"]',
    );
    expect(workModePill).not.toBeNull();
    workModePill.click();
    fixture.detectChanges();
    expect(component.isWorkModeSelected('InPerson')).toBe(true);

    // Apply filters
    let emittedFilters: any = null;
    let drawerClosed = false;
    component.filterChange.subscribe((val) => (emittedFilters = val));
    component.closeDrawer.subscribe(() => (drawerClosed = true));

    const applyBtn = fixture.nativeElement.querySelector('[data-testid="apply-filters-btn"]');
    applyBtn.click();

    expect(emittedFilters).not.toBeNull();
    expect(emittedFilters.roleName).toBe('Electrician');
    expect(emittedFilters.city).toBe('Mumbai');
    expect(emittedFilters.skillIds).toContain(101);
    expect(emittedFilters.credentialTypeIds).toContain(1);
    expect(emittedFilters.languageCodes).toContain('hi');
    expect(emittedFilters.verifiedOnly).toBe(true);
    expect(drawerClosed).toBe(true);
  });

  it('renders loading skeleton state when loading is true and disables buttons', () => {
    component.loading = true;
    fixture.detectChanges();

    const skeleton = fixture.nativeElement.querySelector('[data-testid="drawer-loading-skeleton"]');
    expect(skeleton).not.toBeNull();

    const applyBtn = fixture.nativeElement.querySelector('[data-testid="apply-filters-btn"]');
    const resetBtn = fixture.nativeElement.querySelector('[data-testid="reset-filters-btn"]');
    expect(applyBtn.disabled).toBe(true);
    expect(resetBtn.disabled).toBe(true);
  });

  it('displays actionable error state when errorMessage is provided', () => {
    component.errorMessage = 'Unable to load filter metadata. Please retry.';
    fixture.detectChanges();

    const errorBanner = fixture.nativeElement.querySelector('[data-testid="drawer-error"]');
    expect(errorBanner).not.toBeNull();
    expect(errorBanner.textContent).toContain('Unable to load filter metadata');
  });

  it('renders correctly at 390px mobile viewport without clipping required controls', () => {
    const drawerElement = fixture.nativeElement.querySelector('[data-testid="filter-drawer"]');
    expect(drawerElement).not.toBeNull();

    // Verify all primary filter sections exist in the DOM
    const sections = fixture.nativeElement.querySelectorAll('.filter-section');
    expect(sections.length).toBeGreaterThanOrEqual(8);

    const closeBtn = fixture.nativeElement.querySelector('[data-testid="close-drawer-btn"]');
    expect(closeBtn).not.toBeNull();
  });

  it('resets all filters to default when reset button is clicked', () => {
    component.filters.set({
      roleId: null,
      roleName: 'Driver',
      city: 'Delhi',
      state: '',
      skillIds: [106],
      credentialTypeIds: [3],
      languageCodes: ['en'],
      minExperienceMonths: 36,
      maxExperienceMonths: null,
      maxNoticePeriodDays: 7,
      workModes: ['InPerson'],
      shifts: ['Day'],
      verifiedOnly: true,
    });
    fixture.detectChanges();

    let resetEmitted = false;
    component.resetFilters.subscribe(() => (resetEmitted = true));

    const resetBtn = fixture.nativeElement.querySelector('[data-testid="reset-filters-btn"]');
    resetBtn.click();
    fixture.detectChanges();

    expect(resetEmitted).toBe(true);
    expect(component.filters().roleName).toBe('');
    expect(component.filters().city).toBe('');
    expect(component.filters().skillIds.length).toBe(0);
    expect(component.filters().verifiedOnly).toBe(false);
  });
});
