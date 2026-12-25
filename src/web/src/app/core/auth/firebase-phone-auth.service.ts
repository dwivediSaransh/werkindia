import { Injectable, PLATFORM_ID, inject } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import type { Auth } from 'firebase/auth';
import type { VerifyOtpResponse } from './auth.service';

export interface FirebasePhoneConfig {
  enabled: boolean;
  projectId?: string;
  apiKey?: string;
  authDomain?: string;
  appId?: string;
}
export interface PhoneChallenge {
  confirm(code: string): Promise<VerifyOtpResponse>;
  dispose(): void;
}
export class PhoneSignInError extends Error {
  constructor(readonly code: string) {
    super(code);
  }
}
@Injectable({ providedIn: 'root' })
export class FirebasePhoneAuthService {
  private readonly http = inject(HttpClient);
  private readonly platform = inject(PLATFORM_ID);
  private auth?: Promise<Auth>;
  private nextSendAt = 0;
  configuration(): Promise<FirebasePhoneConfig> {
    if (!isPlatformBrowser(this.platform)) return Promise.resolve({ enabled: false });
    return firstValueFrom(this.http.get<FirebasePhoneConfig>('/api/auth/otp/firebase/config'));
  }
  private async client(config: FirebasePhoneConfig): Promise<Auth> {
    if (
      !isPlatformBrowser(this.platform) ||
      !config.enabled ||
      !config.projectId ||
      !config.apiKey ||
      !config.authDomain ||
      !config.appId
    )
      throw new PhoneSignInError('PHONE_AUTH_UNAVAILABLE');
    return (this.auth ??= (async () => {
      const [{ initializeApp, getApps }, { initializeAuth, inMemoryPersistence }] =
        await Promise.all([import('firebase/app'), import('firebase/auth')]);
      const app =
        getApps().find((app) => app.name === 'jobleu-phone') ??
        initializeApp(
          {
            projectId: config.projectId,
            apiKey: config.apiKey,
            authDomain: config.authDomain,
            appId: config.appId,
          },
          'jobleu-phone',
        );
      return initializeAuth(app, { persistence: inMemoryPersistence });
    })().catch(() => {
      this.auth = undefined;
      throw new PhoneSignInError('PHONE_AUTH_UNAVAILABLE');
    }));
  }
  async begin(
    phone: string,
    container: HTMLElement,
    persona: 'Candidate' | 'Employer',
    consent: boolean,
  ): Promise<PhoneChallenge> {
    if (!consent || !/^\+91[6-9]\d{9}$/.test(phone))
      throw new PhoneSignInError('VALIDATION_FAILED');
    if (Date.now() < this.nextSendAt) throw new PhoneSignInError('RATE_LIMITED');
    const config = await this.configuration();
    const auth = await this.client(config);
    const { RecaptchaVerifier, signInWithPhoneNumber, signOut } = await import('firebase/auth');
    const verifier = new RecaptchaVerifier(auth, container, { size: 'normal' });
    let disposed = false;
    let captchaCleared = false;
    const clearCaptcha = () => {
      if (!captchaCleared) {
        captchaCleared = true;
        verifier.clear();
      }
    };
    try {
      const confirmation = await signInWithPhoneNumber(auth, phone, verifier);
      this.nextSendAt = Date.now() + 30_000;
      clearCaptcha();
      return {
        dispose: () => {
          disposed = true;
          clearCaptcha();
        },
        confirm: async (code: string) => {
          if (disposed || !/^\d{6}$/.test(code)) throw new PhoneSignInError('OTP_INVALID');
          try {
            const result = await confirmation.confirm(code);
            const idToken = await result.user.getIdToken(true);
            if (disposed) throw new PhoneSignInError('OTP_INVALID');
            return await firstValueFrom(
              this.http.post<VerifyOtpResponse>('/api/auth/otp/firebase/exchange', {
                idToken,
                persona,
              }),
            );
          } catch (error) {
            throw this.safeError(error);
          } finally {
            await signOut(auth).catch(() => undefined);
          }
        },
      };
    } catch (error) {
      clearCaptcha();
      throw this.safeError(error);
    }
  }
  private safeError(error: unknown): PhoneSignInError {
    const e = error as { code?: string; error?: { code?: string } };
    const code = e?.error?.code ?? e?.code;
    if (
      code === 'auth/too-many-requests' ||
      code === 'auth/quota-exceeded' ||
      code === 'RATE_LIMITED'
    )
      return new PhoneSignInError('RATE_LIMITED');
    if (
      code === 'auth/invalid-verification-code' ||
      code === 'auth/code-expired' ||
      code === 'UNAUTHENTICATED'
    )
      return new PhoneSignInError('OTP_INVALID');
    return new PhoneSignInError('PHONE_AUTH_UNAVAILABLE');
  }
}
