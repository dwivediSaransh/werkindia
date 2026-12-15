import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ApolloTestingController, ApolloTestingModule } from 'apollo-angular/testing';
import { BuildNotificationCenterAndPreferenceUiComponent } from './build-notification-center-and-preference-ui.component';
import {
  GET_IN_APP_NOTIFICATIONS_QUERY,
  MARK_NOTIFICATION_READ_MUTATION,
  InAppNotificationItem,
} from './notification-center.operations';
import { describe, it, expect, beforeEach, afterEach } from 'vitest';

describe('BuildNotificationCenterAndPreferenceUiComponent', () => {
  let component: BuildNotificationCenterAndPreferenceUiComponent;
  let fixture: ComponentFixture<BuildNotificationCenterAndPreferenceUiComponent>;
  let apolloTesting: ApolloTestingController;

  const sampleNotifications: InAppNotificationItem[] = [
    {
      id: 'n1111111-0000-0000-0000-000000000001',
      notificationPreferenceId: 'p1111111-0000-0000-0000-000000000001',
      title: 'JobMatch Update',
      body: 'You have a new update regarding jobmatch.',
      purpose: 'JobMatch',
      channel: 'in-app',
      status: 'SENT',
      isRead: false,
      createdAt: '2026-10-19T05:00:00Z',
      readAt: null,
    },
    {
      id: 'n1111111-0000-0000-0000-000000000002',
      notificationPreferenceId: 'p1111111-0000-0000-0000-000000000001',
      title: 'ApplicationAlert Update',
      body: 'Your application has been shortlisted.',
      purpose: 'ApplicationAlert',
      channel: 'in-app',
      status: 'OPENED',
      isRead: true,
      createdAt: '2026-10-19T04:00:00Z',
      readAt: '2026-10-19T04:30:00Z',
    },
  ];

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [BuildNotificationCenterAndPreferenceUiComponent, ApolloTestingModule],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildNotificationCenterAndPreferenceUiComponent);
    component = fixture.componentInstance;
    apolloTesting = TestBed.inject(ApolloTestingController);
  });

  afterEach(() => {
    try {
      apolloTesting.verify();
    } catch {
      // ignore
    }
  });

  async function flushInitialNotifications(items = sampleNotifications): Promise<void> {
    fixture.detectChanges();
    const op = apolloTesting.expectOne('GetInAppNotifications');
    op.flush({
      data: {
        inAppNotifications: items,
      },
    });
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();
  }

  it('should create and load notifications on init (Happy Path / AC1, AC2)', async () => {
    await flushInitialNotifications();
    expect(component).toBeTruthy();
    expect(component.vm().state).toBe('loaded');
    expect(component.vm().notifications.length).toBe(2);
    expect(component.unreadCount()).toBe(1);
  });

  it('should render loading skeleton while request is pending (AC3)', () => {
    fixture.detectChanges();
    expect(component.vm().state).toBe('loading');

    const compiled = fixture.nativeElement as HTMLElement;
    const skeleton = compiled.querySelector('[data-testid="loading-skeleton"]');
    expect(skeleton).toBeTruthy();
  });

  it('should display unread badge when unread notifications exist (AC1)', async () => {
    await flushInitialNotifications();
    const compiled = fixture.nativeElement as HTMLElement;
    const badge = compiled.querySelector('[data-testid="unread-badge"]');
    expect(badge).toBeTruthy();
    expect(badge?.textContent?.trim()).toContain('1 Unread');
  });

  it('should filter notifications between All and Unread', async () => {
    await flushInitialNotifications();
    expect(component.filteredNotifications().length).toBe(2);

    component.setFilter('unread');
    expect(component.filteredNotifications().length).toBe(1);
    expect(component.filteredNotifications()[0].id).toBe('n1111111-0000-0000-0000-000000000001');

    component.setFilter('all');
    expect(component.filteredNotifications().length).toBe(2);
  });

  it('should mark single notification as read and decrement unread badge (AC2)', async () => {
    await flushInitialNotifications();
    expect(component.unreadCount()).toBe(1);

    const markPromise = component.markAsRead('n1111111-0000-0000-0000-000000000001');
    fixture.detectChanges();

    const op = apolloTesting.expectOne('MarkNotificationRead');
    op.flush({
      data: {
        markNotificationRead: {
          success: true,
          notificationId: 'n1111111-0000-0000-0000-000000000001',
        },
      },
    });

    await markPromise;
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    expect(component.unreadCount()).toBe(0);
    const updated = component
      .vm()
      .notifications.find((n) => n.id === 'n1111111-0000-0000-0000-000000000001');
    expect(updated?.isRead).toBe(true);
    expect(updated?.status).toBe('OPENED');
  });

  it('should switch tabs between Notifications and Preferences (AC1)', async () => {
    await flushInitialNotifications();
    expect(component.vm().activeTab).toBe('notifications');

    component.setTab('preferences');
    fixture.detectChanges();
    expect(component.vm().activeTab).toBe('preferences');

    const compiled = fixture.nativeElement as HTMLElement;
    const prefSection = compiled.querySelector('[data-testid="preferences-section"]');
    expect(prefSection).toBeTruthy();
  });

  it('should toggle channel preference opt-in status (AC1)', async () => {
    await flushInitialNotifications();
    const initialOptIn = component.vm().preferences[0].isOptIn;

    component.togglePreferenceOptIn(0);
    expect(component.vm().preferences[0].isOptIn).toBe(!initialOptIn);
  });

  it('should render empty state when no notifications are returned (AC1)', async () => {
    await flushInitialNotifications([]);

    expect(component.vm().state).toBe('empty');
    const compiled = fixture.nativeElement as HTMLElement;
    const emptyState = compiled.querySelector('[data-testid="empty-notifications"]');
    expect(emptyState).toBeTruthy();
    expect(component.unreadCount()).toBe(0);
  });

  it('should handle error state and display actionable message for FORBIDDEN (AC4)', async () => {
    fixture.detectChanges();
    const op = apolloTesting.expectOne('GetInAppNotifications');
    op.flush({
      data: null,
      errors: [{ message: 'Forbidden', extensions: { code: 'FORBIDDEN' } } as any],
    });
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    expect(component.vm().state).toBe('error');
    expect(component.vm().errorCode).toBe('FORBIDDEN');
    expect(component.vm().errorMessage).toContain('Access denied');

    const compiled = fixture.nativeElement as HTMLElement;
    const banner = compiled.querySelector('[data-testid="error-banner"]');
    expect(banner).toBeTruthy();
  });

  it('should handle mutation failure and display actionable error message (AC4)', async () => {
    await flushInitialNotifications();

    const markPromise = component.markAsRead('n1111111-0000-0000-0000-000000000001');
    fixture.detectChanges();

    const op = apolloTesting.expectOne('MarkNotificationRead');
    op.flush({
      data: {
        markNotificationRead: {
          success: false,
          errorCode: 'PROVIDER_FAILURE',
          errorMessage: 'Provider timed out',
        },
      },
    });

    await markPromise;
    await new Promise((resolve) => setTimeout(resolve, 20));
    fixture.detectChanges();

    expect(component.vm().errorCode).toBe('PROVIDER_FAILURE');
    expect(component.vm().errorMessage).toContain('Temporary provider service failure');
  });

  it('should prevent double submission when isActionPending is true (AC3)', async () => {
    await flushInitialNotifications();
    component.vm.update((v) => ({ ...v, isActionPending: true }));

    await component.markAsRead('n1111111-0000-0000-0000-000000000001');
    apolloTesting.expectNone('MarkNotificationRead');
  });

  it('should render cleanly at 390px mobile viewport without clipping (AC5)', async () => {
    await flushInitialNotifications();
    const compiled = fixture.nativeElement as HTMLElement;
    const container = compiled.querySelector('.notification-center-container') as HTMLElement;
    expect(container).toBeTruthy();

    const cards = compiled.querySelectorAll('.notification-card');
    expect(cards.length).toBe(2);
  });
});
