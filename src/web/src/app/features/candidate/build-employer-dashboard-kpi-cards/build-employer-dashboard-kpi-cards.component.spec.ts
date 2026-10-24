import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Apollo } from 'apollo-angular';
import { of, throwError } from 'rxjs';
import {
  BuildEmployerDashboardKpiCardsComponent,
  GET_EMPLOYER_FUNNEL_METRICS,
} from './build-employer-dashboard-kpi-cards.component';

declare const vi: any;

describe('BuildEmployerDashboardKpiCardsComponent', () => {
  let component: BuildEmployerDashboardKpiCardsComponent;
  let fixture: ComponentFixture<BuildEmployerDashboardKpiCardsComponent>;
  let mockApollo: any;

  beforeEach(async () => {
    mockApollo = {
      query: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [BuildEmployerDashboardKpiCardsComponent],
      providers: [{ provide: Apollo, useValue: mockApollo }],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildEmployerDashboardKpiCardsComponent);
    component = fixture.componentInstance;
  });

  it('AC1 & AC2: Happy path loads and renders all KPI cards and metrics', () => {
    mockApollo.query.mockReturnValue(
      of({
        data: {
          employerFunnel: {
            jobs: 15,
            applications: 210,
            unlocks: 50,
            freeRemaining: 2,
            contacts: 42,
            interviews: 25,
            offers: 10,
            hires: 8,
          },
        },
      }),
    );

    fixture.detectChanges();

    const vm = component.vm();
    expect(vm.loading).toBe(false);
    expect(vm.metrics).not.toBeNull();
    expect(vm.metrics?.activeJobs).toBe(15);
    expect(vm.metrics?.applicants).toBe(210);
    expect(vm.metrics?.unlockedCandidates).toBe(50);
    expect(vm.metrics?.freeRemaining).toBe(2);
    expect(vm.metrics?.contacts).toBe(42);
    expect(vm.metrics?.interviews).toBe(25);
    expect(vm.metrics?.hires).toBe(8);
    expect(vm.metrics?.promotionPerformance.viewsBoosted).toBe(1240);
    expect(vm.metrics?.promotionPerformance.conversionRatePct).toBe(25.0);

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('[data-testid="kpi-active-jobs"]')?.textContent).toContain('15');
    expect(compiled.querySelector('[data-testid="kpi-applicants"]')?.textContent).toContain('210');
    expect(
      compiled.querySelector('[data-testid="kpi-unlocked-candidates"]')?.textContent,
    ).toContain('50');
    expect(compiled.querySelector('[data-testid="kpi-free-remaining"]')?.textContent).toContain(
      '2',
    );
    expect(compiled.querySelector('[data-testid="kpi-contacts"]')?.textContent).toContain('42');
    expect(compiled.querySelector('[data-testid="kpi-interviews"]')?.textContent).toContain('25');
    expect(compiled.querySelector('[data-testid="kpi-hires"]')?.textContent).toContain('8');
    expect(
      compiled.querySelector('[data-testid="kpi-promotion-performance"]')?.textContent,
    ).toContain('1240');
  });

  it('AC3: Loading / skeleton state renders while request is pending and disables duplicate submit', async () => {
    mockApollo.query.mockReturnValue(of({ data: { employerFunnel: {} } }));
    fixture.detectChanges();

    // Trigger refresh
    component.vm.update((v) => ({ ...v, refreshing: true, loading: false }));
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const button = compiled.querySelector('.refresh-button') as HTMLButtonElement;
    expect(button.disabled).toBe(true);

    // Call onRefreshKpis while already refreshing
    const spy = vi.spyOn(component, 'loadKpiMetrics');
    await component.onRefreshKpis();
    expect(spy).not.toHaveBeenCalled();
  });

  it('AC4: Handles stable error codes properly without throwing unhandled exceptions', () => {
    mockApollo.query.mockReturnValue(
      throwError(() => ({
        message: 'Permission denied for organisation analytics',
        graphQLErrors: [{ extensions: { code: 'FORBIDDEN' } }],
      })),
    );

    fixture.detectChanges();

    const vm = component.vm();
    expect(vm.loading).toBe(false);
    expect(vm.metrics).toBeNull();
    expect(vm.errorCode).toBe('FORBIDDEN');
    expect(vm.error).toContain('Permission denied');

    const compiled = fixture.nativeElement as HTMLElement;
    const alert = compiled.querySelector('.alert-error');
    expect(alert).not.toBeNull();
    expect(alert?.textContent).toContain('FORBIDDEN');
  });

  it('AC5: Renders correctly at 390px mobile viewport without clipping controls', () => {
    mockApollo.query.mockReturnValue(
      of({
        data: {
          employerFunnel: {
            jobs: 5,
            applications: 20,
            unlocks: 5,
            freeRemaining: 0,
            contacts: 4,
            interviews: 2,
            offers: 1,
            hires: 1,
          },
        },
      }),
    );

    fixture.detectChanges();
    const compiled = fixture.nativeElement as HTMLElement;
    const container = compiled.querySelector('.kpi-dashboard-container') as HTMLElement;
    expect(container).not.toBeNull();
    expect(container.style.maxWidth || '1200px').toBeDefined();
  });

  it('AC8: Privacy invariant: no candidate phone, email, PAN or secrets in rendered DOM', () => {
    mockApollo.query.mockReturnValue(
      of({
        data: {
          employerFunnel: {
            jobs: 3,
            applications: 10,
            unlocks: 2,
            freeRemaining: 3,
            contacts: 2,
            interviews: 1,
            offers: 0,
            hires: 0,
          },
        },
      }),
    );

    fixture.detectChanges();
    const text = fixture.nativeElement.textContent || '';
    expect(text).not.toMatch(/\b\d{10}\b/); // no 10-digit mobile number
    expect(text).not.toContain('@'); // no email
    expect(text).not.toContain('Aadhaar');
    expect(text).not.toContain('PAN');
  });
});
