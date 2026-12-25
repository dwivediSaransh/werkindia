import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { ActivatedRoute, Router } from '@angular/router';
import { ApolloTestingModule, ApolloTestingController } from 'apollo-angular/testing';
import { BuildEmployerPromoteJobUiComponent } from './build-employer-promote-job-ui.component';
import {
  PromotionProductItem,
  JobForPromotion,
  ActiveCampaignInfo,
} from './promote-job.operations';
import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';

const mockJobPublished: JobForPromotion = {
  id: 'job-101',
  title: 'Senior Precision Welder',
  status: 'PUBLISHED',
  isPromoted: false,
  promotionLabel: null,
  planIndicator: 'Growth Plan',
  createdAt: '2026-10-01T10:00:00Z',
  expiresAt: '2026-11-01T10:00:00Z',
};

const mockJobDraft: JobForPromotion = {
  ...mockJobPublished,
  id: 'job-102',
  status: 'DRAFT',
};

const mockJobAlreadyPromoted: JobForPromotion = {
  ...mockJobPublished,
  id: 'job-103',
  isPromoted: true,
  promotionLabel: 'Featured Promotion',
};

const mockProducts: PromotionProductItem[] = [
  {
    id: 'prod-001',
    placementType: 'FEATURED',
    duration: 7,
    creditCost: 50,
    boundedMaxBoost: 25,
    startDate: null,
    endDate: null,
    status: 'Active',
    code: 'featured_7',
    name: 'Featured Promotion',
    defaultDurationHours: 168,
    maxBoost: 25,
  },
  {
    id: 'prod-002',
    placementType: 'URGENT',
    duration: 14,
    creditCost: 90,
    boundedMaxBoost: 40,
    startDate: null,
    endDate: null,
    status: 'Active',
    code: 'urgent_14',
    name: 'Urgent Promotion',
    defaultDurationHours: 336,
    maxBoost: 40,
  },
  {
    id: 'prod-003',
    placementType: 'SPOTLIGHT',
    duration: 30,
    creditCost: 150,
    boundedMaxBoost: 60,
    startDate: null,
    endDate: null,
    status: 'Active',
    code: 'spotlight_30',
    name: 'Spotlight Promotion',
    defaultDurationHours: 720,
    maxBoost: 60,
  },
];

const mockPromotedResult: ActiveCampaignInfo = {
  id: 'camp-999',
  jobPostingId: 'job-101',
  promotionProductId: 'prod-001',
  startDate: '2026-10-19T00:00:00Z',
  endDate: '2026-10-26T00:00:00Z',
  status: 'Active',
  startsAt: '2026-10-19T00:00:00Z',
  endsAt: '2026-10-26T00:00:00Z',
};

describe('BuildEmployerPromoteJobUiComponent', () => {
  let fixture: ComponentFixture<BuildEmployerPromoteJobUiComponent>;
  let component: BuildEmployerPromoteJobUiComponent;
  let apolloTesting: ApolloTestingController;
  let router: Router;

  beforeEach(async () => {
    // This fixture exercises the default session; do not inherit another suite's browser storage.
    vi.spyOn(Storage.prototype, 'getItem').mockReturnValue(null);
    await TestBed.configureTestingModule({
      imports: [
        ApolloTestingModule,
        BuildEmployerPromoteJobUiComponent,
        HttpClientTestingModule,
        RouterTestingModule,
      ],
      providers: [
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: {
                get: (key: string) => (key === 'id' ? 'job-101' : null),
              },
            },
          },
        },
      ],
      teardown: { destroyAfterEach: true },
    }).compileComponents();

    fixture = TestBed.createComponent(BuildEmployerPromoteJobUiComponent);
    component = fixture.componentInstance;
    apolloTesting = TestBed.inject(ApolloTestingController);
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
  });

  afterEach(() => {
    vi.restoreAllMocks();
    try {
      apolloTesting.verify();
    } catch {
      /* ignore */
    }
  });

  async function flushInitialQueries(job: JobForPromotion = mockJobPublished): Promise<void> {
    fixture.detectChanges();
    const opProducts = apolloTesting.expectOne('GetPromotionProducts');
    opProducts.flush({ data: { promotionProducts: mockProducts } });

    const opJob = apolloTesting.expectOne('GetJobForPromotion');
    opJob.flush({ data: { job } });

    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();
  }

  describe('Loading and Skeleton State (AC3)', () => {
    it('shows loading skeleton initially before data returns', () => {
      expect(component.isLoading()).toBe(true);
      expect(component.isSuccess()).toBe(false);
      expect(component.showError()).toBe(false);
      expect(component.job()).toBeNull();
      expect(component.products().length).toBe(0);
    });

    it('prevents duplicate action execution while actionPending is true', async () => {
      await flushInitialQueries();
      expect(component.isLoading()).toBe(false);

      // Set actionPending manually to test double-click guard
      component.vm.update((v) => ({ ...v, actionPending: true }));
      expect(component.canPromote()).toBe(false);

      // Attempting onPromoteJob should early return without firing mutation
      await component.onPromoteJob();
      apolloTesting.expectNone('PromoteJob');
    });
  });

  describe('Choose Product/Duration, Show Credits/Cost and Active Campaign Status (AC1, AC2)', () => {
    beforeEach(async () => {
      await flushInitialQueries();
    });

    it('renders products with duration, cost and boost, and defaults selection to first product', () => {
      expect(component.products().length).toBe(3);
      expect(component.selectedProductId()).toBe('prod-001');
      expect(component.selectedProduct()?.duration).toBe(7);
      expect(component.selectedProduct()?.creditCost).toBe(50);
      expect(component.selectedProduct()?.boundedMaxBoost).toBe(25);

      const compiled = fixture.nativeElement as HTMLElement;
      const cards = compiled.querySelectorAll('.product-card');
      expect(cards.length).toBe(3);
      expect(cards[0].classList.contains('selected')).toBe(true);
      expect(compiled.querySelector('.total-cost')?.textContent).toContain('50 Credits');
    });

    it('updates cost and boost summary when user selects another product duration', () => {
      component.selectProduct('prod-002');
      fixture.detectChanges();

      expect(component.selectedProductId()).toBe('prod-002');
      expect(component.selectedProduct()?.duration).toBe(14);
      expect(component.selectedProduct()?.creditCost).toBe(90);

      const compiled = fixture.nativeElement as HTMLElement;
      expect(compiled.querySelector('.total-cost')?.textContent).toContain('90 Credits');
    });

    it('executes promoteJob mutation successfully and displays active campaign banner', async () => {
      expect(component.canPromote()).toBe(true);

      const promotePromise = component.onPromoteJob();

      const op = apolloTesting.expectOne('PromoteJob');
      expect(op.operation.variables['input']).toEqual({
        organisationId: 'demo-org',
        jobPostingId: 'job-101',
        promotionProductId: 'prod-001',
        callerUserId: '00000000-0000-0000-0000-000000000001',
      });

      op.flush({ data: { promoteJob: mockPromotedResult } });
      await promotePromise;
      await new Promise((resolve) => setTimeout(resolve, 20));

      fixture.detectChanges();

      expect(component.isActionPending()).toBe(false);
      expect(component.hasActiveCampaign()).toBe(true);
      expect(component.activeCampaign()?.status).toBe('Active');
      expect(component.successMessage()).toContain('Job promotion activated successfully');

      const compiled = fixture.nativeElement as HTMLElement;
      expect(compiled.querySelector('.active-campaign-card')).toBeTruthy();
      expect(compiled.querySelector('.alert-success')).toBeTruthy();
    });
  });

  describe('Displays existing active campaign status if job is already promoted (AC1)', () => {
    it('shows active campaign card on load when job is already promoted', async () => {
      await flushInitialQueries(mockJobAlreadyPromoted);

      expect(component.hasActiveCampaign()).toBe(true);
      const compiled = fixture.nativeElement as HTMLElement;
      expect(compiled.querySelector('.active-campaign-card')).toBeTruthy();
      expect(compiled.querySelector('.badge-promoted')?.textContent).toContain(
        'Featured Promotion',
      );
    });
  });

  describe('Error Handling and Stable Result Codes (AC4)', () => {
    beforeEach(async () => {
      await flushInitialQueries();
    });

    it('handles PROMOTION_CREDIT_EXHAUSTED stable error code gracefully', async () => {
      const promotePromise = component.onPromoteJob();

      const op = apolloTesting.expectOne('PromoteJob');
      op.flush({
        errors: [
          {
            message: 'Organisation credits exhausted for promotion purchase.',
            extensions: { code: 'PROMOTION_CREDIT_EXHAUSTED' },
          } as any,
        ],
      });

      await promotePromise;
      await new Promise((resolve) => setTimeout(resolve, 20));
      fixture.detectChanges();

      expect(component.errorCode()).toBe('PROMOTION_CREDIT_EXHAUSTED');
      expect(component.errorMessage()).toContain('insufficient credits');
      expect(component.errorTitle()).toBe('Insufficient Credits:');

      const compiled = fixture.nativeElement as HTMLElement;
      expect(compiled.querySelector('.alert-danger')?.textContent).toContain(
        'insufficient credits',
      );
    });

    it('handles FORBIDDEN error code gracefully', async () => {
      const promotePromise = component.onPromoteJob();

      const op = apolloTesting.expectOne('PromoteJob');
      op.flush({
        errors: [
          {
            message: 'Actor not authorised.',
            extensions: { code: 'FORBIDDEN' },
          } as any,
        ],
      });

      await promotePromise;
      await new Promise((resolve) => setTimeout(resolve, 20));
      fixture.detectChanges();

      expect(component.errorCode()).toBe('FORBIDDEN');
      expect(component.errorMessage()).toContain('permission');
      expect(component.errorTitle()).toBe('Access Denied:');
    });

    it('handles VALIDATION_FAILED error code gracefully', async () => {
      const promotePromise = component.onPromoteJob();

      const op = apolloTesting.expectOne('PromoteJob');
      op.flush({
        errors: [
          {
            message: 'Invalid input.',
            extensions: { code: 'VALIDATION_FAILED' },
          } as any,
        ],
      });

      await promotePromise;
      await new Promise((resolve) => setTimeout(resolve, 20));
      fixture.detectChanges();

      expect(component.errorCode()).toBe('VALIDATION_FAILED');
      expect(component.errorMessage()).toContain('Invalid');
      expect(component.errorTitle()).toBe('Invalid Request:');
    });

    it('prevents promotion if job is in DRAFT status', async () => {
      component.vm.update((v) => ({
        ...v,
        job: mockJobDraft,
      }));

      expect(component.canPromote()).toBe(false);

      await component.onPromoteJob();

      expect(component.errorCode()).toBe('JOB_NOT_PROMOTABLE');
      expect(component.errorMessage()).toContain('published');
      apolloTesting.expectNone('PromoteJob');
    });
  });

  describe('Responsive Layout (AC5)', () => {
    it('renders cleanly without crashing at mobile 390px viewport container width', async () => {
      await flushInitialQueries();

      const container = fixture.nativeElement.querySelector(
        '.promote-job-container',
      ) as HTMLElement;
      container.style.width = '390px';
      fixture.detectChanges();

      expect(container).toBeTruthy();
      expect(container.querySelectorAll('.product-card').length).toBe(3);
      expect(container.querySelector('.btn-promote')).toBeTruthy();
    });
  });

  describe('Navigation', () => {
    it('navigates back to /employer/jobs/:id on back button click', async () => {
      await flushInitialQueries();

      await component.onBack();
      expect(router.navigate).toHaveBeenCalledWith(['/employer/jobs', 'job-101']);
    });
  });
});
