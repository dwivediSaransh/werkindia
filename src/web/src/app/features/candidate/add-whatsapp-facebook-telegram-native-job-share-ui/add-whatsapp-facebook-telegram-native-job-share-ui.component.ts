import {
  Component,
  Input,
  OnInit,
  signal,
  inject,
  ChangeDetectionStrategy,
  CUSTOM_ELEMENTS_SCHEMA,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { Apollo, gql } from 'apollo-angular';
import { of } from 'rxjs';
import { catchError } from 'rxjs/operators';

export const CREATE_JOB_SHARE_LINK = gql`
  mutation CreateJobShareLink($input: CreateJobShareLinkInput!) {
    createJobShareLink(input: $input) {
      success
      shareLinkId
      shareUrl
      errorCode
      errorMessage
    }
  }
`;

export interface CreateJobShareLinkPayload {
  success: boolean;
  shareLinkId?: string;
  shareUrl?: string;
  errorCode?: string | null;
  errorMessage?: string | null;
}

export type ShareChannel = 'WHATSAPP' | 'FACEBOOK' | 'TELEGRAM' | 'NATIVE' | 'COPY';

@Component({
  selector: 'iw-add-whatsapp-facebook-telegram-native-job-share-ui',
  standalone: true,
  imports: [CommonModule],
  schemas: [CUSTOM_ELEMENTS_SCHEMA],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './add-whatsapp-facebook-telegram-native-job-share-ui.component.html',
  styleUrl: './add-whatsapp-facebook-telegram-native-job-share-ui.component.scss',
})
export class AddWhatsappFacebookTelegramNativeJobShareUiComponent implements OnInit {
  private apollo = inject(Apollo, { optional: true });

  @Input() jobPostingId!: string;
  @Input() jobTitle = 'Job Opening';
  @Input() organisationName = 'IndiaWorks Partner';
  @Input() defaultShareUrl?: string;
  @Input() candidateProfileId?: string;

  readonly vm = signal<'idle' | 'loading' | 'success' | 'error'>('idle');
  readonly submitting = signal<boolean>(false);
  readonly activeChannel = signal<ShareChannel | null>(null);
  readonly shareUrl = signal<string>('');
  readonly isCopied = signal<boolean>(false);
  readonly statusMessage = signal<string | null>(null);
  readonly errorMessage = signal<string | null>(null);
  readonly errorCode = signal<string | null>(null);
  readonly hasNativeShare = signal<boolean>(false);

  ngOnInit(): void {
    if (typeof navigator !== 'undefined' && typeof navigator.share === 'function') {
      this.hasNativeShare.set(true);
    }
    const initialUrl = this.defaultShareUrl || `https://indiaworks.in/jobs/${this.jobPostingId}`;
    this.shareUrl.set(initialUrl);
  }

  share(channel: ShareChannel): void {
    if (this.submitting()) {
      return; // prevent duplicate clicks / double submission
    }

    this.submitting.set(true);
    this.activeChannel.set(channel);
    this.vm.set('loading');
    this.statusMessage.set(null);
    this.errorMessage.set(null);
    this.errorCode.set(null);
    this.isCopied.set(false);

    if (!this.apollo) {
      // Fallback if Apollo is not present
      this.executeChannelShare(channel, this.shareUrl());
      this.submitting.set(false);
      this.vm.set('success');
      return;
    }

    this.apollo
      .mutate<{ createJobShareLink: CreateJobShareLinkPayload }>({
        mutation: CREATE_JOB_SHARE_LINK,
        variables: {
          input: {
            jobPostingId: this.jobPostingId,
            channel,
            candidateProfileId: this.candidateProfileId || null,
          },
        },
      })
      .pipe(
        catchError((err) => {
          const code =
            err.graphQLErrors?.[0]?.extensions?.code ||
            (err.message?.includes('VALIDATION_FAILED')
              ? 'VALIDATION_FAILED'
              : err.message?.includes('FORBIDDEN')
                ? 'FORBIDDEN'
                : 'SHARE_LINK_ERROR');
          this.errorCode.set(code);
          this.errorMessage.set(err.message || 'Failed to create share link');
          this.vm.set('error');
          this.submitting.set(false);
          return of(null);
        }),
      )
      .subscribe((result) => {
        if (!result) return;
        const payload = result.data?.createJobShareLink;
        if (!payload || !payload.success || !payload.shareUrl) {
          const code = payload?.errorCode || 'SHARE_FAILED';
          this.errorCode.set(code);
          this.errorMessage.set(payload?.errorMessage || 'Unable to generate share link');
          this.vm.set('error');
          this.submitting.set(false);
          return;
        }

        const stableHttpsUrl = payload.shareUrl;
        this.shareUrl.set(stableHttpsUrl);
        this.executeChannelShare(channel, stableHttpsUrl);
        this.submitting.set(false);
        this.vm.set('success');
      });
  }

  private executeChannelShare(channel: ShareChannel, url: string): void {
    const shareText = `Check out this job on IndiaWorks: ${this.jobTitle} at ${this.organisationName}`;

    switch (channel) {
      case 'NATIVE':
        if (typeof navigator !== 'undefined' && navigator.share) {
          navigator
            .share({
              title: this.jobTitle,
              text: shareText,
              url,
            })
            .then(() => {
              this.statusMessage.set('Shared successfully via native share');
            })
            .catch(() => {
              // User dismissed or share canceled
              this.statusMessage.set('Native share closed');
            });
        } else {
          this.copyToClipboard(url);
        }
        break;

      case 'WHATSAPP': {
        const waUrl = `https://api.whatsapp.com/send?text=${encodeURIComponent(shareText + ' ' + url)}`;
        if (typeof window !== 'undefined') {
          window.open(waUrl, '_blank');
        }
        this.statusMessage.set('Opening WhatsApp...');
        break;
      }

      case 'TELEGRAM': {
        const tgUrl = `https://t.me/share/url?url=${encodeURIComponent(url)}&text=${encodeURIComponent(shareText)}`;
        if (typeof window !== 'undefined') {
          window.open(tgUrl, '_blank');
        }
        this.statusMessage.set('Opening Telegram...');
        break;
      }

      case 'FACEBOOK': {
        const fbUrl = `https://www.facebook.com/sharer/sharer.php?u=${encodeURIComponent(url)}`;
        if (typeof window !== 'undefined') {
          window.open(fbUrl, '_blank');
        }
        this.statusMessage.set('Opening Facebook...');
        break;
      }

      case 'COPY':
        this.copyToClipboard(url);
        break;
    }
  }

  copyToClipboard(url: string): void {
    if (typeof navigator !== 'undefined' && navigator.clipboard?.writeText) {
      navigator.clipboard.writeText(url).catch(() => {});
    }
    this.isCopied.set(true);
    this.statusMessage.set('Share link copied to clipboard!');
  }

  retry(): void {
    if (this.activeChannel()) {
      this.share(this.activeChannel()!);
    } else {
      this.share('COPY');
    }
  }
}
