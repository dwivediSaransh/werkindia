import {
  Component,
  OnInit,
  signal,
  computed,
  inject,
  ChangeDetectionStrategy,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Apollo } from 'apollo-angular';
import { of, firstValueFrom } from 'rxjs';
import { catchError } from 'rxjs/operators';
import {
  GET_IN_APP_NOTIFICATIONS_QUERY,
  MARK_NOTIFICATION_READ_MUTATION,
  InAppNotificationItem,
  ChannelPreferenceItem,
} from './notification-center.operations';

export type ActiveTab = 'notifications' | 'preferences';
export type FilterMode = 'all' | 'unread';

export interface NotificationCenterVm {
  state: 'loading' | 'loaded' | 'empty' | 'error';
  notifications: InAppNotificationItem[];
  preferences: ChannelPreferenceItem[];
  activeTab: ActiveTab;
  filterMode: FilterMode;
  isActionPending: boolean;
  selectedNotificationId: string | null;
  errorMessage: string | null;
  errorCode: string | null;
}

@Component({
  selector: 'app-build-notification-center-and-preference-ui',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './build-notification-center-and-preference-ui.component.html',
  styleUrls: ['./build-notification-center-and-preference-ui.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BuildNotificationCenterAndPreferenceUiComponent implements OnInit {
  private readonly apollo = inject(Apollo);

  readonly candidateProfileId = '11111111-2222-3333-4444-555555555555';

  readonly vm = signal<NotificationCenterVm>({
    state: 'loading',
    notifications: [],
    preferences: [
      { purpose: 'JobMatch', channel: 'in-app', isOptIn: true },
      {
        purpose: 'JobMatch',
        channel: 'sms',
        isOptIn: true,
        quietHoursStart: '22:00',
        quietHoursEnd: '08:00',
      },
      { purpose: 'ApplicationAlert', channel: 'in-app', isOptIn: true },
      { purpose: 'ApplicationAlert', channel: 'whatsapp', isOptIn: false },
      { purpose: 'InterviewReminder', channel: 'in-app', isOptIn: true },
      { purpose: 'InterviewReminder', channel: 'sms', isOptIn: true },
    ],
    activeTab: 'notifications',
    filterMode: 'all',
    isActionPending: false,
    selectedNotificationId: null,
    errorMessage: null,
    errorCode: null,
  });

  readonly unreadCount = computed(() => {
    return this.vm().notifications.filter((n) => !n.isRead).length;
  });

  readonly filteredNotifications = computed(() => {
    const list = this.vm().notifications;
    if (this.vm().filterMode === 'unread') {
      return list.filter((n) => !n.isRead);
    }
    return list;
  });

  ngOnInit(): void {
    this.loadNotifications();
  }

  async loadNotifications(): Promise<void> {
    this.vm.update((v) => ({ ...v, state: 'loading', errorMessage: null, errorCode: null }));

    try {
      const result = await firstValueFrom(
        this.apollo.query<{ inAppNotifications: InAppNotificationItem[] }>({
          query: GET_IN_APP_NOTIFICATIONS_QUERY,
          variables: {
            candidateProfileId: this.candidateProfileId,
            unreadOnly: false,
          },
          fetchPolicy: 'network-only',
        }),
      );

      const items = result.data?.inAppNotifications ?? [];
      this.vm.update((v) => ({
        ...v,
        state: items.length === 0 ? 'empty' : 'loaded',
        notifications: items,
        errorMessage: null,
        errorCode: null,
      }));
    } catch (err: any) {
      this.handleLoadError(err);
    }
  }

  private handleLoadError(rawError: any): void {
    const gqlError =
      rawError?.graphQLErrors?.[0] || rawError?.errors?.[0] || rawError?.networkError || rawError;

    const rawCode =
      gqlError?.extensions?.['code'] ||
      gqlError?.code ||
      rawError?.extensions?.['code'] ||
      rawError?.code ||
      '';

    const rawMessage = gqlError?.message || rawError?.message || '';

    let code = 'NOTIFICATION_LOAD_FAILED';
    if (
      rawCode === 'FORBIDDEN' ||
      rawMessage.includes('FORBIDDEN') ||
      rawMessage.includes('Forbidden')
    ) {
      code = 'FORBIDDEN';
    } else if (rawCode === 'VALIDATION_FAILED' || rawMessage.includes('VALIDATION_FAILED')) {
      code = 'VALIDATION_FAILED';
    } else if (rawCode) {
      code = rawCode;
    }

    this.vm.update((v) => ({
      ...v,
      state: 'error',
      errorCode: code,
      errorMessage: this.mapErrorCodeToMessage(code, rawMessage),
    }));
  }

  setTab(tab: ActiveTab): void {
    this.vm.update((v) => ({ ...v, activeTab: tab }));
  }

  setFilter(mode: FilterMode): void {
    this.vm.update((v) => ({ ...v, filterMode: mode }));
  }

  async markAsRead(notificationId: string): Promise<void> {
    if (this.vm().isActionPending) {
      return;
    }

    const currentNotification = this.vm().notifications.find((n) => n.id === notificationId);
    if (!currentNotification || currentNotification.isRead) {
      return;
    }

    this.vm.update((v) => ({ ...v, isActionPending: true, errorMessage: null, errorCode: null }));

    this.apollo
      .mutate<{
        markNotificationRead: {
          success: boolean;
          notificationId?: string;
          errorCode?: string;
          errorMessage?: string;
        };
      }>({
        mutation: MARK_NOTIFICATION_READ_MUTATION,
        variables: {
          input: {
            notificationId,
            candidateProfileId: this.candidateProfileId,
          },
        },
      })
      .pipe(
        catchError((err) => {
          return of({
            data: null,
            errors: [err],
          });
        }),
      )
      .subscribe((res) => {
        const payload = res.data?.markNotificationRead;
        if (payload?.success) {
          this.vm.update((v) => ({
            ...v,
            isActionPending: false,
            notifications: v.notifications.map((n) =>
              n.id === notificationId
                ? { ...n, isRead: true, status: 'OPENED', readAt: new Date().toISOString() }
                : n,
            ),
          }));
        } else {
          const code = payload?.errorCode || 'MARK_READ_FAILED';
          const msg = payload?.errorMessage || 'Could not mark notification as read.';
          this.vm.update((v) => ({
            ...v,
            isActionPending: false,
            errorCode: code,
            errorMessage: this.mapErrorCodeToMessage(code, msg),
          }));
        }
      });
  }

  async markAllAsRead(): Promise<void> {
    const unread = this.vm().notifications.filter((n) => !n.isRead);
    if (unread.length === 0 || this.vm().isActionPending) {
      return;
    }

    for (const item of unread) {
      await this.markAsRead(item.id);
    }
  }

  togglePreferenceOptIn(index: number): void {
    this.vm.update((v) => {
      const prefs = [...v.preferences];
      const target = prefs[index];
      if (target) {
        prefs[index] = { ...target, isOptIn: !target.isOptIn };
      }
      return { ...v, preferences: prefs };
    });
  }

  private mapErrorCodeToMessage(code: string, fallbackMessage: string): string {
    switch (code) {
      case 'FORBIDDEN':
        return 'Access denied. You do not have permission to view or manage these notifications.';
      case 'VALIDATION_FAILED':
        return 'Invalid request parameters. Please refresh and try again.';
      case 'CHANNEL_NOT_OPTED_IN':
        return 'You have not opted in to this channel. Update your channel preferences to receive notifications.';
      case 'NOT_FOUND':
        return 'Notification record not found.';
      case 'PROVIDER_FAILURE':
        return 'Temporary provider service failure. Please retry shortly.';
      default:
        return fallbackMessage;
    }
  }
}
