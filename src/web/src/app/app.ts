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
  template: `<a class="iw-skip-link" href="#main-content">Skip to content</a>
    @if (showWorkspaceNav()) {
      <iw-workspace-nav />
    }
    <div id="main-content" tabindex="-1"><router-outlet /></div>`,
})
export class App {
  private readonly router = inject(Router);
  private readonly session = inject(AuthSessionStore);
  private readonly path = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map((event) => event.urlAfterRedirects),
    ),
    { initialValue: this.router.url },
  );
  readonly showWorkspaceNav = computed(
    () =>
      this.session.isAuthenticated() &&
      this.path().startsWith('/employer') &&
      !this.path().includes('otp-login'),
  );
}
