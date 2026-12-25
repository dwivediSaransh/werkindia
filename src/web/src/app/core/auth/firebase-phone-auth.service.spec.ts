import { PLATFORM_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import { FirebasePhoneAuthService, PhoneSignInError } from './firebase-phone-auth.service';
const sdk = vi.hoisted(() => ({
  initialize: vi.fn(),
  send: vi.fn(),
  confirm: vi.fn(),
  token: vi.fn(),
  clear: vi.fn(),
  signOut: vi.fn(),
  persistence: {},
}));
vi.mock('firebase/app', () => ({
  getApps: () => [],
  initializeApp: () => ({ name: 'jobleu-phone' }),
}));
vi.mock('firebase/auth', () => ({
  initializeAuth: sdk.initialize,
  inMemoryPersistence: sdk.persistence,
  RecaptchaVerifier: class {
    clear = sdk.clear;
  },
  signInWithPhoneNumber: sdk.send,
  signOut: sdk.signOut,
}));
describe('Firebase SDK phone adapter', () => {
  let service: FirebasePhoneAuthService;
  let http: HttpTestingController;
  beforeEach(() => {
    vi.resetAllMocks();
    sdk.initialize.mockReturnValue({});
    sdk.send.mockResolvedValue({ confirm: sdk.confirm });
    sdk.confirm.mockResolvedValue({ user: { getIdToken: sdk.token } });
    sdk.token.mockResolvedValue('provider-id-token');
    sdk.signOut.mockResolvedValue(undefined);
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(FirebasePhoneAuthService);
    http = TestBed.inject(HttpTestingController);
  });
  async function begin() {
    const pending = service.begin(
      '+91' + '9'.repeat(10),
      document.createElement('div'),
      'Employer',
      true,
    );
    http.expectOne('/api/auth/otp/firebase/config').flush({
      enabled: true,
      projectId: 'synthetic-project',
      apiKey: 'public-web-identifier',
      authDomain: 'synthetic-project.firebaseapp.com',
      appId: 'public-app-identifier',
    });
    return pending;
  }
  it('uses memory-only persistence and exchanges the provider token for a Jobleu session', async () => {
    const challenge = await begin();
    expect(sdk.initialize).toHaveBeenCalledWith(expect.anything(), {
      persistence: sdk.persistence,
    });
    const pending = challenge.confirm('123456');
    await vi.waitFor(() => expect(sdk.token).toHaveBeenCalledWith(true));
    const request = http.expectOne('/api/auth/otp/firebase/exchange');
    expect(request.request.body).toEqual({ idToken: 'provider-id-token', persona: 'Employer' });
    request.flush({ accountId: 'server-owned-account', accessToken: 'jobleu-session' });
    expect((await pending).accessToken).toBe('jobleu-session');
    expect(sdk.signOut).toHaveBeenCalled();
    challenge.dispose();
    challenge.dispose();
    expect(sdk.clear).toHaveBeenCalledTimes(1);
    await expect(
      service.begin('+91' + '9'.repeat(10), document.createElement('div'), 'Employer', true),
    ).rejects.toMatchObject({ code: 'RATE_LIMITED' });
    expect(sdk.send).toHaveBeenCalledTimes(1);
    http.verify();
  });
  it('does not start the SDK without consent', async () => {
    await expect(
      service.begin('+91' + '9'.repeat(10), document.createElement('div'), 'Candidate', false),
    ).rejects.toMatchObject({ code: 'VALIDATION_FAILED' });
    expect(sdk.send).not.toHaveBeenCalled();
    http.expectNone('/api/auth/otp/firebase/config');
  });
  it('rejects disabled config without sending SMS', async () => {
    const pending = service.begin(
      '+91' + '9'.repeat(10),
      document.createElement('div'),
      'Candidate',
      true,
    );
    http.expectOne('/api/auth/otp/firebase/config').flush({ enabled: false });
    await expect(pending).rejects.toMatchObject({ code: 'PHONE_AUTH_UNAVAILABLE' });
    expect(sdk.send).not.toHaveBeenCalled();
  });
  it('clears captcha and redacts provider errors on SMS failure', async () => {
    sdk.send.mockRejectedValue({
      code: 'auth/quota-exceeded',
      message: 'private-provider-payload',
    });
    await expect(begin()).rejects.toEqual(new PhoneSignInError('RATE_LIMITED'));
    expect(sdk.clear).toHaveBeenCalled();
  });
  it('does not load Firebase or request public config during SSR', async () => {
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: PLATFORM_ID, useValue: 'server' },
      ],
    });
    const server = TestBed.inject(FirebasePhoneAuthService);
    expect(await server.configuration()).toEqual({ enabled: false });
    await expect(
      server.begin('+91' + '9'.repeat(10), document.createElement('div'), 'Candidate', true),
    ).rejects.toMatchObject({ code: 'PHONE_AUTH_UNAVAILABLE' });
    TestBed.inject(HttpTestingController).expectNone('/api/auth/otp/firebase/config');
    expect(sdk.initialize).not.toHaveBeenCalled();
  });
});
