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
      }
      input[type='tel'],
      input[type='text'] {
        box-sizing: border-box;
        padding: 0.8rem;
        width: 100%;
        border: 1px solid #52637d;
        border-radius: 0.5rem;
        font: inherit;
      }
      .phone {
        display: flex;
        align-items: center;
        gap: 0.6rem;
      }
      .consent {
        display: flex;
        align-items: flex-start;
        gap: 0.6rem;
        font-size: 0.85rem;
        line-height: 1.5;
      }
      button {
        padding: 0.8rem 1rem;
        margin: 0.8rem 0.4rem 0.4rem 0;
        border-radius: 0.5rem;
        border: 1px solid #243b53;
        font: inherit;
      }
      button[type='submit'] {
        background: #174a64;
        color: white;
      }
      button:disabled {
        opacity: 0.55;
      }
      input:focus-visible,
      button:focus-visible {
        outline: 3px solid #1985a1;
        outline-offset: 2px;
      }
      [role='alert'] {
        color: #a12828;
      }
      input[type='checkbox'] {
        min-width: 1.2rem;
        min-height: 1.2rem;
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
