import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { AuthSessionStore } from '../../../core/auth/auth-session.store';
import { JobleuBrandComponent } from '../jobleu-brand/jobleu-brand.component';

@Component({
  selector: 'iw-workspace-nav',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, JobleuBrandComponent],
  templateUrl: './workspace-nav.component.html',
  styleUrl: './workspace-nav.component.scss',
})
export class WorkspaceNavComponent {
  private readonly session = inject(AuthSessionStore);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  readonly signingOut = signal(false);

  signOut(): void {
    if (this.signingOut()) return;
    this.signingOut.set(true);
    const userId = this.session.userId();
    const deviceId = this.session.deviceId();
    const refreshTokenHash = this.session.refreshTokenHash();
    const finish = () => {
      this.session.clearSession();
      for (const key of [
        'indiaworks_session',
        'indiaworks_job_draft_id',
        'indiaworks_job_drafts',
        'indiaworks_job_draft_dirty',
      ])
        localStorage.removeItem(key);
      void this.router.navigate(['/employer/otp-login']);
    };
    if (!userId || !deviceId || !refreshTokenHash) {
      finish();
      return;
    }
    this.auth
      .logout({ userId, deviceId, refreshTokenHash })
      .subscribe({ next: finish, error: finish });
  }
}
