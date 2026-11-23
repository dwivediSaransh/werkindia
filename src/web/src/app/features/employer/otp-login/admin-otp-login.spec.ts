import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { EmployerOtpLoginComponent } from './employer-otp-login.component';
import { AuthSessionStore } from '../../../core/auth/auth-session.store';
import { describe, it, expect } from 'vitest';

describe('Restricted Admin sign-in', () => {
  it('uses email OTP and requests the Admin persona explicitly', () => {
    TestBed.configureTestingModule({
      imports: [EmployerOtpLoginComponent],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: ActivatedRoute, useValue: { snapshot: { data: { persona: 'Admin' } } } },
      ],
    });
    TestBed.inject(AuthSessionStore).clearSession();
    const fixture = TestBed.createComponent(EmployerOtpLoginComponent);
    const component = fixture.componentInstance;
    fixture.detectChanges();
    expect(component.persona).toBe('Admin');
    expect(component.vm().identifierType).toBe('email');
    component.onIdentifierTypeChange('mobile');
    expect(component.vm().identifierType).toBe('email');
    component.onIdentifierInput('operator@example.invalid');
    component.onIdentifierSubmit();
    const http = TestBed.inject(HttpTestingController);
    const request = http.expectOne('/api/auth/otp/request');
    expect(request.request.body.channel).toBe('Email');
    request.flush({
      challengeId: 'synthetic-challenge',
      purpose: 'Login',
      expiresOn: new Date(Date.now() + 300000).toISOString(),
      maxAttempts: 5,
      resendCooldownSeconds: 30,
      deliveryMode: 'provider',
    });
    component.onOtpInput('123456');
    component.onOtpSubmit();
    const verification = http.expectOne('/api/auth/otp/verify');
    expect(verification.request.body.persona).toBe('Admin');
    verification.flush(
      { errorCode: 'FORBIDDEN', errorMessage: 'Admin access is not enabled.' },
      { status: 401, statusText: 'Unauthorized' },
    );
    expect(TestBed.inject(AuthSessionStore).isAuthenticated()).toBe(false);
    http.verify();
    fixture.destroy();
  });
});
