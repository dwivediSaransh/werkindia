import { DOCUMENT } from '@angular/common';
import { Component, computed, inject } from '@angular/core';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { filter, map } from 'rxjs';
import { AuthSessionStore } from './core/auth/auth-session.store';
import { WorkspaceNavComponent } from './shared/components/workspace-nav/workspace-nav.component';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, WorkspaceNavComponent],
  template: `@if (showSkipLink()) {
      <a class="iw-skip-link" [attr.href]="skipLinkHref()" (click)="skipToMainContent($event)"
        >Skip to content</a
      >
    }
    @if (showWorkspaceNav()) {
      <iw-workspace-nav />
    }
    <div id="main-content" tabindex="-1"><router-outlet /></div>`,
})
export class App {
  private readonly document = inject(DOCUMENT);
  private readonly router = inject(Router);
  private readonly session = inject(AuthSessionStore);
  private readonly path = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map((event) => event.urlAfterRedirects),
    ),
    { initialValue: this.router.url },
  );
  readonly showSkipLink = computed(() => !this.path().includes('otp-login'));
  readonly skipLinkHref = computed(() => {
    const cleanPath = this.path().split('#')[0] || '/';
    return `${cleanPath}#main-content`;
  });
  readonly showWorkspaceNav = computed(
    () =>
      this.session.isAuthenticated() &&
      this.path().startsWith('/employer') &&
      !this.path().includes('otp-login'),
  );

  skipToMainContent(event: Event): void {
    event.preventDefault();
    const main = this.document.getElementById('main-content');
    if (!main) {
      return;
    }
    main.focus();
    main.scrollIntoView?.({ block: 'start' });
  }
}
