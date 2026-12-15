import { describe, it, expect, beforeEach, vi } from 'vitest';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  AddDirectCallMessageActionsToJobDetailComponent,
  ContactAvailability,
} from './add-direct-call-message-actions-to-job-detail.component';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { Apollo } from 'apollo-angular';
import { of, throwError } from 'rxjs';

describe('AddDirectCallMessageActionsToJobDetailComponent', () => {
  let component: AddDirectCallMessageActionsToJobDetailComponent;
  let fixture: ComponentFixture<AddDirectCallMessageActionsToJobDetailComponent>;
  let apolloMock: { query: any; mutate: any };

  const mockAvailablePolicy: ContactAvailability = {
    isAllowed: true,
    requestedChannel: 'CALL',
    allowedChannels: ['CALL', 'WHATSAPP'],
    requiresApplication: false,
    hasApplication: false,
    windowStartTime: '09:00',
    windowEndTime: '18:00',
    errorCode: null,
    errorMessage: null,
  };

  beforeEach(async () => {
    apolloMock = {
      query: vi
        .fn()
        .mockReturnValue(of({ data: { checkContactAvailability: mockAvailablePolicy } })),
      mutate: vi.fn().mockReturnValue(
        of({
          data: {
            recordCandidateContactEvent: {
              success: true,
              eventId: 'evt-101',
              errorCode: null,
              errorMessage: null,
            },
          },
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [AddDirectCallMessageActionsToJobDetailComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: Apollo,
          useValue: apolloMock,
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AddDirectCallMessageActionsToJobDetailComponent);
    component = fixture.componentInstance;
    component.jobId = 'job-123';
  });

  it('should create and check contact availability on init', () => {
    fixture.detectChanges();
    expect(component).toBeTruthy();
    expect(component.availability()).toEqual(mockAvailablePolicy);
    expect(component.isChannelAvailable('CALL')).toBe(true);
    expect(component.isChannelAvailable('WHATSAPP')).toBe(true);
    expect(component.isChannelAvailable('CHAT')).toBe(false);
  });

  it('should disable channel and display window reason when outside available hours', () => {
    apolloMock.query.mockReturnValue(
      of({
        data: {
          checkContactAvailability: {
            isAllowed: false,
            requestedChannel: 'CALL',
            allowedChannels: [],
            requiresApplication: false,
            hasApplication: false,
            windowStartTime: '09:00',
            windowEndTime: '18:00',
            errorCode: 'OUTSIDE_HOURS',
            errorMessage: 'Outside business contact hours',
          },
        },
      }),
    );

    fixture.detectChanges();
    expect(component.isChannelAvailable('CALL')).toBe(false);
    expect(component.getChannelUnavailableReason('CALL')).toContain('09:00 and 18:00');
  });

  it('should disable channel and show prerequisite reason when application is required', () => {
    apolloMock.query.mockReturnValue(
      of({
        data: {
          checkContactAvailability: {
            isAllowed: false,
            requestedChannel: 'CALL',
            allowedChannels: [],
            requiresApplication: true,
            hasApplication: false,
            windowStartTime: '09:00',
            windowEndTime: '18:00',
            errorCode: 'APPLICATION_REQUIRED',
            errorMessage: 'Application required',
          },
        },
      }),
    );

    fixture.detectChanges();
    expect(component.isChannelAvailable('CALL')).toBe(false);
    expect(component.getChannelUnavailableReason('CALL')).toContain('Submit application first');
  });

  it('should initiate contact and record candidate contact event on action click', () => {
    fixture.detectChanges();
    component.initiateContact('CALL');
    expect(apolloMock.mutate).toHaveBeenCalled();
    expect(component.actionFeedback()).toContain('CALL contact initiated successfully');
  });

  it('should prevent initiating contact when channel is not available', () => {
    fixture.detectChanges();
    component.initiateContact('CHAT');
    expect(apolloMock.mutate).not.toHaveBeenCalled();
  });

  it('should handle API query errors gracefully', () => {
    apolloMock.query.mockReturnValue(throwError(() => new Error('Contact service down')));
    fixture.detectChanges();
    expect(component.errorMessage()).toBe('Contact service down');
  });
});
