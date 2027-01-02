import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, RouterOutlet } from '@angular/router';
import { Component } from '@angular/core';
import { vi } from 'vitest';
import { App } from './app';
import { routes } from './app.routes';
import { NotFoundComponent } from './shared/pages/not-found/not-found.component';

@Component({ standalone: true, template: '<p>Stub page</p>' })
class StubPageComponent {}

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App, RouterOutlet, NotFoundComponent],
      providers: [
        provideRouter([
          { path: 'candidate/jobs', component: StubPageComponent },
          { path: 'employer/otp-login', component: StubPageComponent },
          { path: 'candidate/otp-login', component: StubPageComponent },
          { path: 'admin/otp-login', component: StubPageComponent },
        ]),
      ],
    }).compileComponents();
  });

  it('should create the app', () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;
    expect(app).toBeTruthy();
  });

  it('should render the application outlet', async () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    await fixture.whenStable();
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('router-outlet')).toBeTruthy();
  });

  it('should hide skip link on otp-login pages', async () => {
    const router = TestBed.inject(Router);
    const fixture = TestBed.createComponent(App);
    await router.navigateByUrl('/employer/otp-login');
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('.iw-skip-link')).toBeNull();

    await router.navigateByUrl('/candidate/otp-login');
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('.iw-skip-link')).toBeNull();

    await router.navigateByUrl('/admin/otp-login');
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('.iw-skip-link')).toBeNull();
  });

  it('should target the current route and focus #main-content without navigating away', async () => {
    const router = TestBed.inject(Router);
    const fixture = TestBed.createComponent(App);
    await router.navigateByUrl('/candidate/jobs?q=driver');
    fixture.detectChanges();

    const skipLink = (fixture.nativeElement as HTMLElement).querySelector(
      '.iw-skip-link',
    ) as HTMLAnchorElement;
    const main = (fixture.nativeElement as HTMLElement).querySelector(
      '#main-content',
    ) as HTMLElement;
    expect(skipLink).toBeTruthy();
    expect(skipLink.getAttribute('href')).toBe('/candidate/jobs?q=driver#main-content');

    const focusSpy = vi.spyOn(main, 'focus');
    const event = new MouseEvent('click', { bubbles: true, cancelable: true });
    skipLink.dispatchEvent(event);

    expect(event.defaultPrevented).toBe(true);
    expect(focusSpy).toHaveBeenCalled();
    expect(router.url).toBe('/candidate/jobs?q=driver');
  });

  it('should define candidate, employer, admin and public lazy route groups', () => {
    const allPaths = routes.map((route) => route.path).filter((p) => p !== '**');
    expect(allPaths).toContain('candidate');
    expect(allPaths).toContain('employer');
    expect(allPaths).toContain('admin');
    expect(allPaths).toContain('share');
    expect(routes.find((route) => route.path === '**')?.component).toBe(NotFoundComponent);
  });
});
