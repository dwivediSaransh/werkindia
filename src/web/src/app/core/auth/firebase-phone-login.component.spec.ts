import { TestBed, ComponentFixture } from '@angular/core/testing';
import { FirebasePhoneLoginComponent } from './firebase-phone-login.component';
import { FirebasePhoneAuthService, PhoneSignInError } from './firebase-phone-auth.service';
import { describe, it, expect, beforeEach, vi } from 'vitest';

describe('Firebase phone login', () => {
  let fixture: ComponentFixture<FirebasePhoneLoginComponent>;
  const challenge = { confirm: vi.fn(), dispose: vi.fn() };
  const service = { configuration: vi.fn(), begin: vi.fn() };
  beforeEach(() => {
    vi.resetAllMocks();
    service.configuration.mockResolvedValue({ enabled: true });
    service.begin.mockResolvedValue(challenge);
    TestBed.configureTestingModule({
      imports: [FirebasePhoneLoginComponent],
      providers: [{ provide: FirebasePhoneAuthService, useValue: service }],
    });
    fixture = TestBed.createComponent(FirebasePhoneLoginComponent);
    fixture.componentRef.setInput('persona', 'Candidate');
  });
  async function ready() {
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  }
  it('requires explicit consent and a valid phone before requesting SMS', async () => {
    await ready();
    const component = fixture.componentInstance;
    component.mobile = '9'.repeat(10);
    await component.send();
    expect(service.begin).not.toHaveBeenCalled();
    component.consent = true;
    await component.send();
    expect(service.begin).toHaveBeenCalledWith(
      '+91' + '9'.repeat(10),
      expect.any(HTMLElement),
      'Candidate',
      true,
    );
    expect(component.sent()).toBe(true);
  });
  it('shows unavailable configuration without falling back to the legacy SMS endpoint', async () => {
    service.configuration.mockResolvedValue({ enabled: false });
    await ready();
    expect(fixture.nativeElement.textContent).toContain('being configured');
    expect(service.begin).not.toHaveBeenCalled();
    expect(fixture.nativeElement.querySelector('input[type=tel]')).toBeNull();
  });
  it('handles config failures and permits retry', async () => {
    service.configuration.mockRejectedValueOnce(new Error('private provider details'));
    await ready();
    expect(fixture.nativeElement.textContent).not.toContain('private provider details');
    expect(fixture.componentInstance.unavailable()).toBe(true);
    await fixture.componentInstance.load();
    fixture.detectChanges();
    expect(fixture.componentInstance.available()).toBe(true);
  });
  it('emits only the server session after successful code confirmation', async () => {
    await ready();
    const component = fixture.componentInstance;
    component.mobile = '9'.repeat(10);
    component.consent = true;
    await component.send();
    const response = { accountId: 'server-owned-account', accessToken: 'server-session' };
    challenge.confirm.mockResolvedValue(response);
    const emitted = vi.spyOn(component.signedIn, 'emit');
    component.code = '123456';
    await component.verify();
    expect(emitted).toHaveBeenCalledWith(response);
  });
  it('shows safe retry text for a rejected code', async () => {
    await ready();
    const component = fixture.componentInstance;
    component.mobile = '9'.repeat(10);
    component.consent = true;
    await component.send();
    challenge.confirm.mockRejectedValue(new PhoneSignInError('OTP_INVALID'));
    component.code = '123456';
    await component.verify();
    expect(component.error()).toContain('invalid or expired');
    expect(component.busy()).toBe(false);
  });
  it('disposes the challenge and suppresses responses after navigation', async () => {
    await ready();
    const component = fixture.componentInstance;
    component.mobile = '9'.repeat(10);
    component.consent = true;
    await component.send();
    let resolve!: (value: unknown) => void;
    challenge.confirm.mockReturnValue(new Promise((r) => (resolve = r)));
    const emitted = vi.spyOn(component.signedIn, 'emit');
    component.code = '123456';
    const verification = component.verify();
    fixture.destroy();
    resolve({ accessToken: 'stale-session' });
    await verification;
    expect(challenge.dispose).toHaveBeenCalled();
    expect(emitted).not.toHaveBeenCalled();
  });
});
