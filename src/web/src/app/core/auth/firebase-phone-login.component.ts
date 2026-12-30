import { isPlatformBrowser } from '@angular/common';
import { PLATFORM_ID } from '@angular/core';
import {
  Component,
  ElementRef,
  EventEmitter,
  Input,
  OnDestroy,
  OnInit,
  Output,
  ViewChild,
  inject,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  FirebasePhoneAuthService,
  PhoneChallenge,
  PhoneSignInError,
} from './firebase-phone-auth.service';
import { VerifyOtpResponse } from './auth.service';

@Component({
  selector: 'iw-firebase-phone-login',
  standalone: true,
  imports: [FormsModule],
  template: `
    @if (loadingConfig()) {
      <p role="status">Checking mobile sign-in availability…</p>
    }
    @if (unavailable()) {
      <p role="alert">Mobile sign-in is being configured. Please try again later.</p>
      <button type="button" (click)="load()">Check again</button>
    }
    @if (available()) {
      <form (ngSubmit)="sent() ? verify() : send()">
        <label for="firebase-mobile">Mobile number</label>
        <div class="phone">
          <span>+91</span
          ><input
            id="firebase-mobile"
            type="tel"
            name="mobile"
            autocomplete="tel-national"
            inputmode="numeric"
            maxlength="10"
            [(ngModel)]="mobile"
            [disabled]="busy() || sent()"
          />
        </div>
        @if (!sent()) {
          <label class="consent"
            ><input
              type="checkbox"
              name="phoneConsent"
              [(ngModel)]="consent"
              [disabled]="busy()"
            />I agree to receive a verification SMS and to Google processing my phone number for
            authentication and abuse prevention.</label
          >
          <button type="submit" [disabled]="busy() || !consent || !validPhone()">
            {{ busy() ? 'Sending…' : 'Send OTP' }}
          </button>
        } @else {
          <p role="status">
            A verification code was sent to your mobile ending {{ mobile.slice(-4) }}.
          </p>
          <label for="firebase-code">Enter OTP</label
          ><input
            id="firebase-code"
            type="text"
            name="code"
            autocomplete="one-time-code"
            inputmode="numeric"
            maxlength="6"
            [(ngModel)]="code"
            [disabled]="busy()"
          />
          <button type="submit" [disabled]="busy() || !validCode()">
            {{ busy() ? 'Verifying…' : 'Verify & Login' }}
          </button>
          <button type="button" (click)="changeNumber()" [disabled]="busy()">
            Change number or request a new code
          </button>
        }
      </form>
    }
    <div #recaptcha aria-label="Phone verification security check"></div>
    @if (error()) {
      <p role="alert">{{ error() }}</p>
    }
  `,
  styles: [
    `
      :host {
        display: block;
      }
      label {
        display: block;
        margin: 1rem 0 0.4rem;
        font-size: 0.875rem;
        font-weight: 600;
        color: var(--iw-ink, #15343b);
      }
      input[type='tel'],
      input[type='text'] {
        box-sizing: border-box;
        padding: 0.8rem 0.9rem;
        width: 100%;
        border: 2px solid var(--iw-border-soft, #dce5e7);
        border-radius: 10px;
        font: inherit;
        color: var(--iw-ink, #15343b);
        background: var(--iw-surface, #ffffff);
        transition: border-color 0.15s ease;
      }
      input[type='tel']:focus,
      input[type='text']:focus {
        border-color: var(--iw-brand, #0f766e);
      }
      .phone {
        display: flex;
        align-items: center;
        gap: 0.6rem;
      }
      .phone span {
        padding: 0.8rem 0.75rem;
        border-radius: 10px;
        background: var(--iw-brand-soft, #e9f5f2);
        color: var(--iw-brand-dark, #115e59);
        font-weight: 650;
        font-size: 0.875rem;
      }
      .consent {
        display: flex;
        align-items: flex-start;
        gap: 0.6rem;
        font-size: 0.85rem;
        font-weight: 450;
        color: var(--iw-muted, #526575);
        line-height: 1.5;
      }
      button {
        padding: 0.8rem 1.1rem;
        margin: 0.8rem 0.4rem 0.4rem 0;
        border-radius: 10px;
        border: 1px solid var(--iw-border, #cbd5df);
        background: var(--iw-surface, #ffffff);
        color: var(--iw-ink, #15343b);
        font: inherit;
        font-weight: 600;
        cursor: pointer;
        transition:
          background-color 0.15s ease,
          border-color 0.15s ease;
      }
      button[type='submit'] {
        width: 100%;
        background: var(--iw-brand, #0f766e);
        border-color: var(--iw-brand, #0f766e);
        color: #ffffff;
        box-shadow: 0 2px 10px rgba(15, 118, 110, 0.24);
      }
      button[type='submit']:hover:not(:disabled) {
        background: var(--iw-brand-hover, #0d665f);
        border-color: var(--iw-brand-hover, #0d665f);
      }
      button:disabled {
        opacity: 0.55;
        cursor: not-allowed;
      }
      input:focus-visible,
      button:focus-visible {
        outline: 3px solid var(--iw-brand, #0f766e);
        outline-offset: 2px;
      }
      [role='alert'] {
        color: var(--iw-danger, #b42318);
        font-size: 0.875rem;
      }
      input[type='checkbox'] {
        min-width: 1.2rem;
        min-height: 1.2rem;
        accent-color: var(--iw-brand, #0f766e);
      }
    `,
  ],
})
export class FirebasePhoneLoginComponent implements OnInit, OnDestroy {
  private readonly service = inject(FirebasePhoneAuthService);
  private readonly platform = inject(PLATFORM_ID);
  @Input({ required: true }) persona: 'Candidate' | 'Employer' = 'Candidate';
  @Output() signedIn = new EventEmitter<VerifyOtpResponse>();
  @ViewChild('recaptcha', { static: true }) recaptcha!: ElementRef<HTMLElement>;
  readonly loadingConfig = signal(true);
  readonly unavailable = signal(false);
  readonly available = signal(false);
  readonly busy = signal(false);
  readonly sent = signal(false);
  readonly error = signal('');
  mobile = '';
  code = '';
  consent = false;
  private challenge?: PhoneChallenge;
  private generation = 0;
  validPhone(): boolean {
    return /^[6-9]\d{9}$/.test(this.mobile);
  }
  validCode(): boolean {
    return /^\d{6}$/.test(this.code);
  }
  ngOnInit(): void {
    if (isPlatformBrowser(this.platform)) void this.load();
  }
  async load(): Promise<void> {
    const generation = ++this.generation;
    this.loadingConfig.set(true);
    this.unavailable.set(false);
    this.error.set('');
    try {
      const config = await this.service.configuration();
      if (generation === this.generation) {
        this.available.set(config.enabled);
        this.unavailable.set(!config.enabled);
      }
    } catch {
      if (generation === this.generation) {
        this.available.set(false);
        this.unavailable.set(true);
      }
    } finally {
      if (generation === this.generation) this.loadingConfig.set(false);
    }
  }
  async send(): Promise<void> {
    if (!this.available() || !this.consent || !this.validPhone() || this.busy()) return;
    const generation = ++this.generation;
    this.busy.set(true);
    this.error.set('');
    try {
      const challenge = await this.service.begin(
        '+91' + this.mobile,
        this.recaptcha.nativeElement,
        this.persona,
        this.consent,
      );
      if (generation !== this.generation) {
        challenge.dispose();
        return;
      }
      this.challenge = challenge;
      this.sent.set(true);
    } catch (error) {
      if (generation === this.generation) this.showError(error);
    } finally {
      if (generation === this.generation) this.busy.set(false);
    }
  }
  async verify(): Promise<void> {
    if (!this.challenge || !this.validCode() || this.busy()) return;
    const generation = ++this.generation;
    this.busy.set(true);
    this.error.set('');
    try {
      const session = await this.challenge.confirm(this.code);
      if (generation === this.generation) this.signedIn.emit(session);
    } catch (error) {
      if (generation === this.generation) this.showError(error);
    } finally {
      if (generation === this.generation) this.busy.set(false);
    }
  }
  changeNumber(): void {
    this.generation++;
    this.challenge?.dispose();
    this.challenge = undefined;
    this.code = '';
    this.sent.set(false);
    this.error.set('');
  }
  ngOnDestroy(): void {
    this.generation++;
    this.challenge?.dispose();
  }
  private showError(error: unknown): void {
    this.error.set(
      error instanceof PhoneSignInError && error.code === 'OTP_INVALID'
        ? 'That code is invalid or expired. Try again or request a new code.'
        : error instanceof PhoneSignInError && error.code === 'RATE_LIMITED'
          ? 'Too many attempts. Please wait before trying again.'
          : 'Mobile verification is unavailable. Please try again later.',
    );
  }
}
