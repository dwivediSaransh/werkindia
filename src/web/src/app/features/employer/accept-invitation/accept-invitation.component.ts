import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Apollo, gql } from 'apollo-angular';
import { firstValueFrom } from 'rxjs';
import { AuthSessionStore } from '../../../core/auth/auth-session.store';

const ACCEPT_INVITATION = gql`
  mutation AcceptTeamInvitation($input: AcceptInvitationInput!) {
    acceptInvitation(input: $input) {
      isSuccess
      errorCode
    }
  }
`;

@Component({
  standalone: true,
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main class="invitation">
      <h1>Join organisation</h1>
      <p>Sign in with the verified email or phone number that received the invitation.</p>
      @if (error()) {
        <p role="alert">{{ error() }}</p>
      }
      <button type="button" [disabled]="busy()" (click)="accept()">
        {{ busy() ? 'Joining…' : 'Accept invitation' }}
      </button>
      <a routerLink="/employer">Back to employer workspace</a>
    </main>
  `,
  styles: [
    `
      .invitation {
        max-width: 36rem;
        margin: 2rem auto;
        padding: 1rem;
      }
      button {
        margin-right: 1rem;
      }
    `,
  ],
})
export class AcceptInvitationComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly apollo = inject(Apollo);
  private readonly session = inject(AuthSessionStore);
  readonly busy = signal(false);
  readonly error = signal('');

  async accept(): Promise<void> {
    if (this.busy()) return;
    const invitationId = this.route.snapshot.paramMap.get('invitationId');
    const acceptedByUserAccountId = this.session.userId();
    if (
      !invitationId ||
      !/^[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i.test(invitationId) ||
      !acceptedByUserAccountId
    ) {
      this.error.set('This invitation link is invalid or your session has expired.');
      return;
    }

    this.error.set('');
    this.busy.set(true);
    try {
      const { data } = await firstValueFrom(
        this.apollo.mutate<{ acceptInvitation: { isSuccess: boolean; errorCode: string | null } }>({
          mutation: ACCEPT_INVITATION,
          variables: { input: { invitationId, acceptedByUserAccountId } },
        }),
      );
      if (data?.acceptInvitation?.isSuccess) {
        await this.router.navigate(['/employer'], { queryParams: { invitation: 'accepted' } });
        return;
      }
      this.error.set('This invitation is unavailable for your verified account.');
    } catch {
      this.error.set('Could not accept the invitation. Please try again.');
    } finally {
      this.busy.set(false);
    }
  }
}
