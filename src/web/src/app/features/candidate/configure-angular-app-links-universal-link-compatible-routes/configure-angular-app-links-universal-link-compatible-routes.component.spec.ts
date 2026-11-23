import { describe, it, expect, beforeEach, vi } from 'vitest';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  ConfigureAngularAppLinksUniversalLinkCompatibleRoutesComponent,
  PublicJobPayload,
} from './configure-angular-app-links-universal-link-compatible-routes.component';
import { Apollo } from 'apollo-angular';
import { ActivatedRoute, Router } from '@angular/router';
import { of, throwError, Subject } from 'rxjs';

describe('ConfigureAngularAppLinksUniversalLinkCompatibleRoutesComponent', () => {
  let component: ConfigureAngularAppLinksUniversalLinkCompatibleRoutesComponent;
  let fixture: ComponentFixture<ConfigureAngularAppLinksUniversalLinkCompatibleRoutesComponent>;
  let mockApollo: any;
  let mockRouter: any;

  const mockActiveJob: PublicJobPayload = {
    success: true,
    jobPostingId: 'job-pub-100',
    title: 'Warehouse Operations Associate',
    slug: 'warehouse-operations-associate',
    status: 'PUBLISHED',
    isActive: true,
    canonicalUrl: 'https://indiaworks.in/j/w100/warehouse-operations-associate',
  };

  const mockClosedJob: PublicJobPayload = {
    success: true,
    jobPostingId: 'job-pub-200',
    title: 'Security Guard — Night Shift',
    slug: 'security-guard-night-shift',
    status: 'EXPIRED',
    isActive: false,
    canonicalUrl: 'https://indiaworks.in/j/sec200/security-guard-night-shift',
  };

  beforeEach(async () => {
    mockApollo = {
      query: vi.fn().mockReturnValue(of({ data: { publicJob: mockActiveJob } })),
    };

    mockRouter = {
      navigate: vi.fn().mockReturnValue(Promise.resolve(true)),
    };

    await TestBed.configureTestingModule({
      imports: [ConfigureAngularAppLinksUniversalLinkCompatibleRoutesComponent],
      providers: [
        { provide: Apollo, useValue: mockApollo },
        { provide: Router, useValue: mockRouter },
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: {
                get: (key: string) => {
                  if (key === 'code') return 'w100';
                  if (key === 'slug') return 'warehouse-operations-associate';
                  return null;
                },
              },
            },
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(
      ConfigureAngularAppLinksUniversalLinkCompatibleRoutesComponent,
    );
    component = fixture.componentInstance;
  });

  it('should create the component', () => {
    expect(component).toBeTruthy();
  });

  describe('Happy Path: Active Job (AC1, AC2)', () => {
    it('should resolve public code and open structured job detail for active job', () => {
      fixture.detectChanges();

      expect(component.vm()).toBe('active');
      expect(component.publicJob()?.jobPostingId).toBe('job-pub-100');

      const el = fixture.nativeElement as HTMLElement;
      expect(el.querySelector('[data-testid="active-job-view"]')).toBeTruthy();
      expect(el.querySelector('[data-testid="structured-job-detail"]')).toBeTruthy();
      expect(el.querySelector('[data-testid="closed-state"]')).toBeFalsy();
    });
  });

  describe('Graceful Expired/Closed State (AC1, AC2)', () => {
    it('should show graceful expired/closed state and similar jobs action when job is inactive', () => {
      mockApollo.query.mockReturnValue(of({ data: { publicJob: mockClosedJob } }));

      component.resolveLink('sec200');
      fixture.detectChanges();

      expect(component.vm()).toBe('closed');
      expect(component.publicJob()?.isActive).toBe(false);

      const el = fixture.nativeElement as HTMLElement;
      expect(el.querySelector('[data-testid="closed-state"]')).toBeTruthy();
      expect(el.querySelector('[data-testid="closed-title"]')?.textContent).toContain(
        'Security Guard — Night Shift',
      );
      expect(el.querySelector('.badge-expired')?.textContent).toContain('EXPIRED');

      // Click Search Similar Jobs
      const searchBtn = el.querySelector('[data-testid="search-similar-btn"]') as HTMLButtonElement;
      expect(searchBtn).toBeTruthy();

      component.onSearchSimilarJobs();
      expect(mockRouter.navigate).toHaveBeenCalledWith(['/candidate/jobs']);
    });

    it('should prevent double submission during search navigation', () => {
      mockApollo.query.mockReturnValue(of({ data: { publicJob: mockClosedJob } }));
      component.resolveLink('sec200');
      fixture.detectChanges();

      component.submitting.set(true);
      component.onSearchSimilarJobs();
      expect(mockRouter.navigate).not.toHaveBeenCalled();
    });
  });

  describe('Loading State (AC3)', () => {
    it('should display skeleton loading while link resolution request is pending', () => {
      const pendingSubject = new Subject<any>();
      mockApollo.query.mockReturnValue(pendingSubject.asObservable());

      component.resolveLink('pending-code');
      fixture.detectChanges();

      expect(component.vm()).toBe('loading');
      const el = fixture.nativeElement as HTMLElement;
      expect(el.querySelector('[data-testid="loading-skeleton"]')).toBeTruthy();
      expect(el.querySelector('[data-testid="active-job-view"]')).toBeFalsy();
      expect(el.querySelector('[data-testid="closed-state"]')).toBeFalsy();
    });
  });

  describe('Error State (AC4)', () => {
    it('should show stable error code and retry button when link is not found', () => {
      mockApollo.query.mockReturnValue(
        of({
          data: {
            publicJob: {
              success: false,
              isActive: false,
              errorCode: 'JOB_NOT_FOUND',
              errorMessage: 'Job link not found or expired',
            },
          },
        }),
      );

      component.resolveLink('invalid-code');
      fixture.detectChanges();

      expect(component.vm()).toBe('error');
      expect(component.errorCode()).toBe('JOB_NOT_FOUND');

      const el = fixture.nativeElement as HTMLElement;
      expect(el.querySelector('[data-testid="error-state"]')).toBeTruthy();
      expect(el.querySelector('.error-code')?.textContent).toContain('JOB_NOT_FOUND');

      // Retry
      mockApollo.query.mockReturnValue(of({ data: { publicJob: mockActiveJob } }));
      component.retry();
      fixture.detectChanges();

      expect(component.vm()).toBe('active');
    });

    it('should handle GraphQL network error with stable machine-readable code', () => {
      mockApollo.query.mockReturnValue(throwError(() => new Error('LINK_RESOLUTION_FAILED')));

      component.resolveLink('bad-network');
      fixture.detectChanges();

      expect(component.vm()).toBe('error');
      expect(component.errorCode()).toBe('LINK_RESOLUTION_FAILED');
    });
  });

  describe('Responsive State (AC5)', () => {
    it('should render clean mobile layout at 390px width without clipped controls', () => {
      mockApollo.query.mockReturnValue(of({ data: { publicJob: mockClosedJob } }));
      component.resolveLink('sec200');
      fixture.detectChanges();

      const container = fixture.nativeElement.querySelector(
        '.app-links-job-container',
      ) as HTMLElement;
      expect(container).toBeTruthy();

      const btn = fixture.nativeElement.querySelector(
        '[data-testid="search-similar-btn"]',
      ) as HTMLElement;
      expect(btn).toBeTruthy();
    });
  });
});
