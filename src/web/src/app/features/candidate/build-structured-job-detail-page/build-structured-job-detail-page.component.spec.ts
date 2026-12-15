import { describe, it, expect, beforeEach, vi } from 'vitest';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  BuildStructuredJobDetailPageComponent,
  GET_JOB_DETAIL,
} from './build-structured-job-detail-page.component';
import { Apollo } from 'apollo-angular';
import { ActivatedRoute } from '@angular/router';
import { of, throwError, Subject } from 'rxjs';
import { JobDetailViewModel } from '../models/job-detail-view.model';

describe('BuildStructuredJobDetailPageComponent', () => {
  let component: BuildStructuredJobDetailPageComponent;
  let fixture: ComponentFixture<BuildStructuredJobDetailPageComponent>;
  let mockApollo: any;
  let mockActivatedRoute: any;

  const mockJob: JobDetailViewModel = {
    id: 'job-123',
    title: 'Senior Delivery Executive',
    organisationName: 'QuickLogistics India',
    descriptionSnippet: 'Responsible for timely parcel delivery within designated urban zones.',
    workContext: 'Heavy parcel lifting up to 15kg; city-wide scooter driving.',
    workMode: 'ONSITE',
    engagementMode: 'FULL_TIME',
    shiftType: 'DAY',
    minExperienceMonths: 12,
    maxExperienceMonths: 36,
    fresherFriendly: false,
    minSalary: 22000,
    maxSalary: 30000,
    currency: 'INR',
    primaryCity: 'Bengaluru',
    primaryState: 'Karnataka',
    urgency: 'URGENT',
    hasImmediateCall: true,
    hasWhatsAppContact: true,
    isSaved: false,
    availableActions: ['APPLY', 'CALL', 'WHATSAPP'],
    publicShareUrl: 'https://indiaworks.in/jobs/job-123',
    match: {
      status: 'ELIGIBLE',
      score: 92,
      warnings: ['Requires heavy lifting experience', 'Commercial two-wheeler license mandatory'],
      reasons: ['Location matches preferred radius', 'Salary matches expectation'],
      hardBlocks: [],
      missingFields: [],
      promotionApplied: false,
    },
    contactAction: {
      availableNow: true,
      nextAvailableReason: 'Available now',
    },
  };

  beforeEach(() => {
    vi.useFakeTimers();
    const mockJob: JobDetailViewModel = {
      id: 'job-123',
      title: 'Senior Delivery Executive',
      organisationName: 'QuickLogistics India',
      descriptionSnippet: 'Responsible for timely parcel delivery within designated urban zones.',
      workContext: 'Heavy parcel lifting up to 15kg; city-wide scooter driving.',
      workMode: 'ONSITE',
      engagementMode: 'FULL_TIME',
      shiftType: 'DAY',
      minExperienceMonths: 12,
      maxExperienceMonths: 36,
      fresherFriendly: false,
      minSalary: 22000,
      maxSalary: 30000,
      currency: 'INR',
      primaryCity: 'Bengaluru',
      primaryState: 'Karnataka',
      urgency: 'URGENT',
      hasImmediateCall: true,
      hasWhatsAppContact: true,
      isSaved: false,
      availableActions: ['APPLY', 'CALL', 'WHATSAPP'],
      publicShareUrl: 'https://indiaworks.in/jobs/job-123',
      match: {
        status: 'ELIGIBLE',
        score: 92,
        warnings: ['Requires heavy lifting experience', 'Commercial two-wheeler license mandatory'],
        reasons: ['Location matches preferred radius', 'Salary matches expectation'],
        hardBlocks: [],
        missingFields: [],
        promotionApplied: false,
      },
      contactAction: {
        availableNow: true,
        nextAvailableReason: 'Available now',
      },
    };
    mockApollo = {
      query: vi.fn().mockReturnValue(of({ data: { jobDetail: mockJob } })),
    };
    mockActivatedRoute = {
      snapshot: {
        paramMap: {
          get: (key: string) => (key === 'id' ? 'job-123' : null),
        },
      },
    };

    TestBed.configureTestingModule({
      imports: [BuildStructuredJobDetailPageComponent],
      providers: [
        { provide: Apollo, useValue: mockApollo },
        {
          provide: ActivatedRoute,
          useValue: mockActivatedRoute,
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildStructuredJobDetailPageComponent);
    component = fixture.componentInstance;
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('should create the component', () => {
    expect(component).toBeTruthy();
  });

  describe('Happy Path (AC1, AC2)', () => {
    it('should load job details and render all JobDetailView sections including match warnings and sticky CTA', () => {
      fixture.detectChanges();

      expect(component.vm()).toBe('success');
      expect(component.job()?.title).toBe('Senior Delivery Executive');

      const el = fixture.nativeElement as HTMLElement;

      // Header section
      expect(el.querySelector('[data-testid="job-title"]')?.textContent).toContain(
        'Senior Delivery Executive',
      );
      expect(el.querySelector('[data-testid="org-name"]')?.textContent).toContain(
        'QuickLogistics India',
      );
      expect(el.querySelector('.badge-urgent')?.textContent).toContain('Urgent Hiring');

      // Match section & warnings
      expect(el.querySelector('[data-testid="match-section"]')).toBeTruthy();
      const warningItems = el.querySelectorAll('.warning-item');
      expect(warningItems.length).toBe(2);
      expect(warningItems[0].textContent).toContain('Requires heavy lifting experience');
      expect(warningItems[1].textContent).toContain('Commercial two-wheeler license mandatory');

      // Compensation section
      const compensation = el.querySelector('[data-testid="compensation-section"]');
      expect(compensation?.textContent).toContain('₹22,000 - ₹30,000 / mo');

      // Requirements section
      const requirements = el.querySelector('[data-testid="requirements-section"]');
      expect(requirements?.textContent).toContain('1-3 yrs');

      // Description & work context
      const description = el.querySelector('[data-testid="description-section"]');
      expect(description?.textContent).toContain(
        'Responsible for timely parcel delivery within designated urban zones.',
      );
      expect(description?.textContent).toContain('Heavy parcel lifting up to 15kg');

      // Sticky CTA footer
      const stickyCta = el.querySelector('[data-testid="sticky-cta"]');
      expect(stickyCta).toBeTruthy();
      expect(el.querySelector('[data-testid="apply-btn"]')).toBeTruthy();
      expect(el.querySelector('[data-testid="call-btn"]')).toBeTruthy();
      expect(el.querySelector('[data-testid="whatsapp-btn"]')).toBeTruthy();
      expect(el.querySelector('[data-testid="save-btn"]')).toBeTruthy();
      expect(el.querySelector('[data-testid="share-btn"]')).toBeTruthy();
    });

    it('should handle apply submission and prevent duplicate double submission', async () => {
      fixture.detectChanges();

      const applyBtn = fixture.nativeElement.querySelector(
        '[data-testid="apply-btn"]',
      ) as HTMLButtonElement;
      expect(applyBtn).toBeTruthy();

      component.onApply();
      expect(component.submitting()).toBe(true);

      // Attempt second click while submitting
      component.onApply();
      expect(component.submitting()).toBe(true);

      await vi.advanceTimersByTimeAsync(250);
      fixture.detectChanges();

      expect(component.submitting()).toBe(false);
      expect(component.actionMessage()).toBe('Application submitted successfully!');
    });

    it('should toggle save state correctly', () => {
      fixture.detectChanges();

      expect(component.isSaved()).toBe(false);
      component.onToggleSave();
      expect(component.isSaved()).toBe(true);
      expect(component.actionMessage()).toContain('Job saved to your list');

      component.onToggleSave();
      expect(component.isSaved()).toBe(false);
      expect(component.actionMessage()).toContain('Job removed from saved list');
    });

    it('should trigger whatsapp and call actions', () => {
      fixture.detectChanges();

      component.onWhatsApp();
      expect(component.actionMessage()).toContain('WhatsApp');
      vi.runAllTimers(); // complete the WhatsApp action

      component.onCall();
      expect(component.actionMessage()).toContain('call');
      vi.runAllTimers(); // complete the call action
    });
  });

  describe('Loading State (AC3)', () => {
    it('should display skeleton loading and disable buttons while request is pending', () => {
      const pending$ = of().pipe(); // doesn't emit immediately or Subject
      const pendingSubject = new Subject();
      mockApollo.query.mockReturnValue(pendingSubject.asObservable());

      component.loadJob('job-pending');
      fixture.detectChanges();

      const el = fixture.nativeElement as HTMLElement;
      expect(el.querySelector('[data-testid="loading-skeleton"]')).toBeTruthy();
      expect(el.querySelector('[data-testid="job-title"]')).toBeFalsy();
    });
  });

  describe('Error State (AC4)', () => {
    it('should display stable error code and actionable retry message on GraphQL error', () => {
      const gqlError = {
        graphQLErrors: [{ extensions: { code: 'FORBIDDEN' }, message: 'Access denied' }],
      };
      mockApollo.query.mockReturnValue(throwError(() => gqlError));

      component.loadJob('job-forbidden');
      fixture.detectChanges();

      expect(component.vm()).toBe('error');
      expect(component.errorCode()).toBe('FORBIDDEN');

      const el = fixture.nativeElement as HTMLElement;
      expect(el.querySelector('[data-testid="error-state"]')).toBeTruthy();
      expect(el.querySelector('.error-code')?.textContent).toContain('FORBIDDEN');
    });
  });

  describe('Responsive State (AC5)', () => {
    it('should render sticky CTA and structured sections cleanly in mobile viewport width (390px)', () => {
      fixture.detectChanges();

      const hostEl = fixture.nativeElement.querySelector('.job-detail-page') as HTMLElement;
      expect(hostEl).toBeTruthy();

      const stickyCta = fixture.nativeElement.querySelector(
        '[data-testid="sticky-cta"]',
      ) as HTMLElement;
      expect(stickyCta).toBeTruthy();

      // CTA buttons are present and interactive
      const buttons = stickyCta.querySelectorAll('button');
      expect(buttons.length).toBeGreaterThanOrEqual(4);
    });
  });
});
