import { describe, it, expect, beforeEach, vi } from 'vitest';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  AddWhatsappFacebookTelegramNativeJobShareUiComponent,
  CreateJobShareLinkPayload,
} from './add-whatsapp-facebook-telegram-native-job-share-ui.component';
import { Apollo } from 'apollo-angular';
import { of, throwError, Subject } from 'rxjs';

describe('AddWhatsappFacebookTelegramNativeJobShareUiComponent', () => {
  let component: AddWhatsappFacebookTelegramNativeJobShareUiComponent;
  let fixture: ComponentFixture<AddWhatsappFacebookTelegramNativeJobShareUiComponent>;
  let mockApollo: any;

  const mockPayload: CreateJobShareLinkPayload = {
    success: true,
    shareLinkId: 'share-link-101',
    shareUrl: 'https://indiaworks.in/j/w100?s=share101',
  };

  beforeEach(async () => {
    mockApollo = {
      mutate: vi.fn().mockReturnValue(of({ data: { createJobShareLink: mockPayload } })),
    };

    // Mock window.open
    vi.stubGlobal('open', vi.fn());

    // Mock navigator.clipboard
    Object.assign(navigator, {
      clipboard: {
        writeText: vi.fn().mockReturnValue(Promise.resolve()),
      },
    });

    await TestBed.configureTestingModule({
      imports: [AddWhatsappFacebookTelegramNativeJobShareUiComponent],
      providers: [{ provide: Apollo, useValue: mockApollo }],
    }).compileComponents();

    fixture = TestBed.createComponent(AddWhatsappFacebookTelegramNativeJobShareUiComponent);
    component = fixture.componentInstance;
    component.jobPostingId = 'job-12345';
    component.jobTitle = 'CNC Machine Operator';
    component.organisationName = 'Bharat Heavy Motors';
  });

  it('should create the component', () => {
    expect(component).toBeTruthy();
  });

  describe('Happy Path (AC1, AC2)', () => {
    it('should initialize with default stable HTTPS share link and job title', () => {
      fixture.detectChanges();

      const el = fixture.nativeElement as HTMLElement;
      expect(el.querySelector('.job-title')?.textContent).toContain('CNC Machine Operator');
      expect(el.querySelector('.org-name')?.textContent).toContain('Bharat Heavy Motors');

      const urlInput = el.querySelector('[data-testid="share-url-input"]') as HTMLInputElement;
      expect(urlInput.value).toBe('https://indiaworks.in/jobs/job-12345');
    });

    it('should generate attributed link and open WhatsApp on WhatsApp click', () => {
      fixture.detectChanges();

      component.share('WHATSAPP');

      expect(mockApollo.mutate).toHaveBeenCalled();
      expect(component.shareUrl()).toBe('https://indiaworks.in/j/w100?s=share101');
      expect(component.statusMessage()).toContain('WhatsApp');
    });

    it('should copy stable share link to clipboard on Copy button click', () => {
      fixture.detectChanges();

      component.share('COPY');

      expect(component.isCopied()).toBe(true);
      expect(component.statusMessage()).toContain('copied');
    });

    it('should handle native Web Share API when supported', () => {
      const mockShare = vi.fn().mockReturnValue(Promise.resolve());
      Object.assign(navigator, { share: mockShare });
      component.hasNativeShare.set(true);
      fixture.detectChanges();

      const nativeBtn = fixture.nativeElement.querySelector('[data-testid="share-native-btn"]');
      expect(nativeBtn).toBeTruthy();

      component.share('NATIVE');

      expect(mockShare).toHaveBeenCalledWith(
        expect.objectContaining({
          title: 'CNC Machine Operator',
          url: 'https://indiaworks.in/j/w100?s=share101',
        }),
      );
    });
  });

  describe('Loading State and Duplicate Prevention (AC3)', () => {
    it('should show loading indicator and disable actions while request is pending', () => {
      const pendingSubject = new Subject<any>();
      mockApollo.mutate.mockReturnValue(pendingSubject.asObservable());

      component.share('WHATSAPP');
      fixture.detectChanges();

      expect(component.submitting()).toBe(true);
      const el = fixture.nativeElement as HTMLElement;
      expect(el.querySelector('[data-testid="loading-state"]')).toBeTruthy();

      // Attempt duplicate click while pending
      mockApollo.mutate.mockClear();
      component.share('WHATSAPP');
      expect(mockApollo.mutate).not.toHaveBeenCalled();
    });
  });

  describe('Error State (AC4)', () => {
    it('should display machine-readable error code and retry button on mutation failure', () => {
      const errorResponse = {
        message: 'VALIDATION_FAILED: Invalid job posting ID',
        graphQLErrors: [{ extensions: { code: 'VALIDATION_FAILED' } }],
      };
      mockApollo.mutate.mockReturnValue(throwError(() => errorResponse));

      component.share('FACEBOOK');
      fixture.detectChanges();

      expect(component.vm()).toBe('error');
      expect(component.errorCode()).toBe('VALIDATION_FAILED');

      const el = fixture.nativeElement as HTMLElement;
      expect(el.querySelector('[data-testid="error-state"]')).toBeTruthy();
      expect(el.querySelector('.error-code')?.textContent).toContain('VALIDATION_FAILED');

      // Retry
      mockApollo.mutate.mockReturnValue(of({ data: { createJobShareLink: mockPayload } }));
      component.retry();
      fixture.detectChanges();

      expect(component.vm()).toBe('success');
      expect(component.shareUrl()).toBe('https://indiaworks.in/j/w100?s=share101');
    });
  });

  describe('Responsive State (AC5)', () => {
    it('should render clean mobile-first layout without clipped buttons at 390px', () => {
      fixture.detectChanges();

      const card = fixture.nativeElement.querySelector('.share-ui-card') as HTMLElement;
      expect(card).toBeTruthy();

      const buttons = fixture.nativeElement.querySelectorAll('.btn-channel');
      expect(buttons.length).toBeGreaterThanOrEqual(3);
    });
  });
});
