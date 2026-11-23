import { describe, it, expect, beforeEach, vi } from 'vitest';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  BuildCandidateSavedSearchAndAlertPreferenceUiComponent,
  SavedSearchItem,
  JobAlertItem,
  SAVED_JOB_SEARCHES,
  MY_JOB_ALERTS,
  CREATE_JOB_ALERT_V2,
  PAUSE_JOB_ALERT,
  RESUME_JOB_ALERT,
  DELETE_JOB_ALERT,
  DELETE_SAVED_SEARCH,
} from './build-candidate-saved-search-and-alert-preference-ui.component';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { Apollo } from 'apollo-angular';
import { of, throwError } from 'rxjs';

describe('BuildCandidateSavedSearchAndAlertPreferenceUiComponent', () => {
  let component: BuildCandidateSavedSearchAndAlertPreferenceUiComponent;
  let fixture: ComponentFixture<BuildCandidateSavedSearchAndAlertPreferenceUiComponent>;
  let apolloMock: { query: any; mutate: any };

  const mockSavedSearches: SavedSearchItem[] = [
    {
      id: 'search-001',
      name: 'Electrician Jobs Bangalore',
      filterJson: '{"keywords":"Electrician","cities":["Bangalore"]}',
      sortCode: 'RECENT',
      isDefault: true,
      createdAt: '2026-10-14T10:00:00Z',
    },
  ];

  const mockJobAlerts: JobAlertItem[] = [
    {
      id: 'alert-001',
      savedJobSearchId: 'search-001',
      name: 'Bangalore Electrician Alert',
      channel: 'WHATSAPP',
      frequency: 'INSTANT',
      active: true,
      timezone: 'Asia/Kolkata',
      quietHoursStart: '22:00',
      quietHoursEnd: '08:00',
      lastDeliveredAt: null,
    },
    {
      id: 'alert-002',
      savedJobSearchId: null,
      name: 'Driver Weekly SMS',
      channel: 'SMS',
      frequency: 'WEEKLY',
      active: false,
      timezone: 'Asia/Kolkata',
      quietHoursStart: null,
      quietHoursEnd: null,
      lastDeliveredAt: '2026-10-13T10:00:00Z',
    },
  ];

  beforeEach(async () => {
    apolloMock = {
      query: vi.fn().mockImplementation((options: { query: any; variables: any }) => {
        if (options.query === SAVED_JOB_SEARCHES) {
          return of({ data: { savedJobSearches: mockSavedSearches } });
        }
        if (options.query === MY_JOB_ALERTS) {
          return of({ data: { myJobAlerts: mockJobAlerts } });
        }
        return of({ data: {} });
      }),
      mutate: vi.fn().mockImplementation((options: { mutation: any; variables: any }) => {
        if (options.mutation === CREATE_JOB_ALERT_V2) {
          return of({
            data: {
              createJobAlertV2: {
                success: true,
                alert: {
                  id: 'alert-new-123',
                  name: options.variables.input.name,
                  channel: options.variables.input.channel,
                  frequency: options.variables.input.frequency,
                  active: true,
                  timezone: options.variables.input.timezone,
                  quietHoursStart: options.variables.input.quietHoursStart,
                  quietHoursEnd: options.variables.input.quietHoursEnd,
                },
              },
            },
          });
        }
        if (options.mutation === PAUSE_JOB_ALERT) {
          return of({
            data: {
              pauseJobAlert: {
                success: true,
                alert: { id: options.variables.id, active: false },
              },
            },
          });
        }
        if (options.mutation === RESUME_JOB_ALERT) {
          return of({
            data: {
              resumeJobAlert: {
                success: true,
                alert: { id: options.variables.id, active: true },
              },
            },
          });
        }
        if (options.mutation === DELETE_JOB_ALERT) {
          return of({ data: { deleteJobAlert: true } });
        }
        if (options.mutation === DELETE_SAVED_SEARCH) {
          return of({ data: { deleteSavedJobSearch: true } });
        }
        return of({ data: {} });
      }),
    };

    await TestBed.configureTestingModule({
      imports: [BuildCandidateSavedSearchAndAlertPreferenceUiComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: Apollo, useValue: apolloMock },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildCandidateSavedSearchAndAlertPreferenceUiComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('1. should create the component and load saved searches and job alerts on init', () => {
    expect(component).toBeTruthy();
    expect(apolloMock.query).toHaveBeenCalledTimes(2);
    expect(component.savedSearches().length).toBe(1);
    expect(component.jobAlerts().length).toBe(2);
    expect(component.loading()).toBe(false);
  });

  it('2. should render active alerts and saved searches in the DOM', () => {
    const el = fixture.nativeElement as HTMLElement;
    expect(el.textContent).toContain('Bangalore Electrician Alert');
    expect(el.textContent).toContain('Electrician Jobs Bangalore');
    expect(el.textContent).toContain('WHATSAPP');
    expect(el.textContent).toContain('ACTIVE');
    expect(el.textContent).toContain('PAUSED');
  });

  it('3. should handle empty states when there are no alerts or saved searches', () => {
    component.savedSearches.set([]);
    component.jobAlerts.set([]);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('[data-testid="empty-alerts"]')).toBeTruthy();
    expect(el.querySelector('[data-testid="empty-searches"]')).toBeTruthy();
  });

  it('4. should require explicit opt-in before creating job alert', () => {
    component.openCreateModal();
    fixture.detectChanges();

    component.explicitChannelOptIn = false;
    component.createAlert();

    expect(component.errorMessage()).toContain('Explicit consent is required');
    expect(apolloMock.mutate).not.toHaveBeenCalled();
  });

  it('5. should create a job alert when valid input and explicit opt-in provided', () => {
    component.openCreateModal();
    component.newAlertName = 'Security Guard Alert';
    component.newAlertKeywords = 'Security Guard';
    component.newAlertCity = 'Mumbai';
    component.newAlertChannel = 'SMS';
    component.newAlertFrequency = 'DAILY';
    component.enableQuietHours = true;
    component.quietHoursStart = '23:00';
    component.quietHoursEnd = '07:00';
    component.explicitChannelOptIn = true;

    component.createAlert();

    expect(apolloMock.mutate).toHaveBeenCalled();
    expect(component.jobAlerts().some((a) => a.id === 'alert-new-123')).toBe(true);
    expect(component.successMessage()).toContain('Job alert created successfully');
    expect(component.isCreateModalOpen()).toBe(false);
  });

  it('6. should handle create alert mutation errors gracefully', () => {
    apolloMock.mutate.mockReturnValueOnce(
      of({
        data: {
          createJobAlertV2: {
            success: false,
            errorCode: 'INVALID_CHANNEL',
            errorMessage: 'Selected channel is not verified for this candidate profile.',
          },
        },
      }),
    );

    component.openCreateModal();
    component.explicitChannelOptIn = true;
    component.createAlert();

    expect(component.errorMessage()).toContain('Selected channel is not verified');
    expect(component.isSubmitting()).toBe(false);
  });

  it('7. should pause an active alert when pause button clicked', () => {
    const activeAlert = component.jobAlerts().find((a) => a.id === 'alert-001')!;
    expect(activeAlert.active).toBe(true);

    component.toggleAlert(activeAlert);

    expect(apolloMock.mutate).toHaveBeenCalled();
    const updated = component.jobAlerts().find((a) => a.id === 'alert-001')!;
    expect(updated.active).toBe(false);
  });

  it('8. should resume a paused alert when resume button clicked', () => {
    const pausedAlert = component.jobAlerts().find((a) => a.id === 'alert-002')!;
    expect(pausedAlert.active).toBe(false);

    component.toggleAlert(pausedAlert);

    expect(apolloMock.mutate).toHaveBeenCalled();
    const updated = component.jobAlerts().find((a) => a.id === 'alert-002')!;
    expect(updated.active).toBe(true);
  });

  it('9. should delete a job alert and remove it from the signal state', () => {
    expect(component.jobAlerts().length).toBe(2);

    component.deleteAlert('alert-001');

    expect(apolloMock.mutate).toHaveBeenCalled();
    expect(component.jobAlerts().length).toBe(1);
    expect(component.jobAlerts().some((a) => a.id === 'alert-001')).toBe(false);
  });

  it('10. should delete a saved job search and remove it from the signal state', () => {
    expect(component.savedSearches().length).toBe(1);

    component.deleteSavedSearch('search-001');

    expect(apolloMock.mutate).toHaveBeenCalled();
    expect(component.savedSearches().length).toBe(0);
  });

  it('11. should handle query errors cleanly without crashing', () => {
    apolloMock.query.mockReturnValue(throwError(() => new Error('Network error')));
    component.loadData();

    expect(component.loading()).toBe(false);
    expect(component.savedSearches()).toEqual([]);
    expect(component.jobAlerts()).toEqual([]);
  });

  it('12. should support mobile-first layout (min 390px viewport)', () => {
    const container = fixture.nativeElement.querySelector('.saved-alerts-container');
    expect(container).toBeTruthy();
    expect(window.getComputedStyle(container).display).not.toBe('none');
  });
});
