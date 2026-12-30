import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Apollo } from 'apollo-angular';
import { print } from 'graphql';
import { of, Subject, throwError } from 'rxjs';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import {
  ApplicationDetail,
  BuildCandidateApplicationsListAndTimelineUiComponent,
  CandidateApplicationItem,
} from './build-candidate-applications-list-and-timeline-ui.component';

const timestamp = '2026-10-14T10:00:00Z';
const first: CandidateApplicationItem = {
  id: 'app-001',
  jobPostingId: 'job-101',
  jobTitle: 'Driver',
  status: 'UnderReview',
  appliedAt: timestamp,
  lastStatusAt: timestamp,
};
const second: CandidateApplicationItem = {
  ...first,
  id: 'app-002',
  jobPostingId: 'job-102',
  jobTitle: 'Domestic helper',
  status: 'Hired',
};
const timeline: ApplicationDetail = {
  found: true,
  applicationId: first.id,
  jobTitle: first.jobTitle,
  status: first.status,
  timeline: [{ id: 'evt-1', eventType: 'Reviewed', occurredAt: timestamp }],
};

function page(items: CandidateApplicationItem[], skip = 0, totalCount = items.length) {
  return of({ data: { myApplications: { items, skip, totalCount } } });
}

describe('Candidate application history', () => {
  let fixture: ComponentFixture<BuildCandidateApplicationsListAndTimelineUiComponent>;
  let component: BuildCandidateApplicationsListAndTimelineUiComponent;
  let query: ReturnType<typeof vi.fn>;

  beforeEach(() => {
    query = vi.fn().mockReturnValue(page([first, second]));
    TestBed.configureTestingModule({
      imports: [BuildCandidateApplicationsListAndTimelineUiComponent],
      providers: [provideRouter([]), { provide: Apollo, useValue: { query } }],
    });
    fixture = TestBed.createComponent(BuildCandidateApplicationsListAndTimelineUiComponent);
    component = fixture.componentInstance;
  });

  it('offers and applies the real API status filters', () => {
    fixture.detectChanges();
    const filters = fixture.nativeElement.querySelectorAll(
      '.status-tabs button',
    ) as NodeListOf<HTMLButtonElement>;
    const buttons = Array.from(filters);
    expect(buttons.map((button) => button.textContent.trim())).toEqual(
      expect.arrayContaining(['Under review', 'Hired', 'Withdrawn']),
    );
    buttons.find((button) => button.textContent.trim() === 'Under review')?.click();
    fixture.detectChanges();
    expect(component.filteredApplications()).toEqual([first]);
    expect(
      buttons
        .find((button) => button.textContent.trim() === 'Under review')
        ?.getAttribute('aria-pressed'),
    ).toBe('true');
    expect(fixture.nativeElement.querySelector('a[href="/candidate/job/job-101"]')).toBeTruthy();
  });

  it('loads another server page when no loaded results match the active filter', () => {
    query.mockReturnValueOnce(page([first], 0, 2)).mockReturnValueOnce(page([second], 1, 2));
    fixture.detectChanges();
    component.selectTab('HIRED');
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain(
      'No matches in the applications loaded so far.',
    );
    fixture.nativeElement.querySelector('.load-more').click();
    fixture.detectChanges();
    expect(query.mock.calls[1][0].variables).toEqual({ skip: 1, take: 20 });
    expect(component.filteredApplications()).toEqual([second]);
    expect(fixture.nativeElement.querySelector('.load-more')).toBeNull();
  });

  it('distinguishes loading, a failed list fetch and an actual empty list', () => {
    const response = new Subject();
    query.mockReturnValueOnce(response).mockReturnValueOnce(page([]));
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Loading your applications');
    component.loadApplications();
    expect(query).toHaveBeenCalledTimes(1);
    response.error(new Error('internal connection detail'));
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('[role="alert"]').textContent).toContain(
      'We couldn’t load',
    );
    expect(fixture.nativeElement.textContent).not.toContain('internal connection detail');
    expect(fixture.nativeElement.querySelector('.empty-state')).toBeNull();
    fixture.nativeElement.querySelector('.retry-btn').click();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.empty-state').textContent).toContain(
      'haven’t applied',
    );
  });

  it('shows readable timeline events and queries only fields needed by the candidate UI', () => {
    query
      .mockReturnValueOnce(page([first, second]))
      .mockReturnValueOnce(of({ data: { applicationTimeline: timeline } }));
    fixture.detectChanges();
    const dialog = fixture.nativeElement.querySelector('dialog') as HTMLDialogElement;
    dialog.showModal = vi.fn();
    fixture.nativeElement.querySelector('.timeline-btn').click();
    fixture.detectChanges();
    expect(dialog.showModal).toHaveBeenCalledOnce();
    expect(dialog.textContent).toContain('Application reviewed');
    expect(query.mock.calls[1][0].variables).toEqual({ applicationId: first.id });
    expect(print(query.mock.calls[1][0].query)).not.toMatch(
      /actorUserAccountId|detailsJson|requirementAnswers/,
    );
  });

  it('reports a timeline failure in the open dialog and can retry', () => {
    query
      .mockReturnValueOnce(page([first]))
      .mockReturnValueOnce(throwError(() => new Error('private provider response')))
      .mockReturnValueOnce(of({ data: { applicationTimeline: timeline } }));
    fixture.detectChanges();
    const dialog = fixture.nativeElement.querySelector('dialog') as HTMLDialogElement;
    dialog.showModal = vi.fn();
    component.viewTimeline(first, dialog);
    fixture.detectChanges();
    expect(dialog.querySelector('[role="alert"]')?.textContent).toContain(
      'We couldn’t load this timeline',
    );
    expect(dialog.textContent).not.toContain('private provider response');
    dialog.querySelector<HTMLButtonElement>('.retry-btn')?.click();
    fixture.detectChanges();
    expect(dialog.textContent).toContain('Application reviewed');
  });

  it('does not repopulate a closed timeline when a pending response arrives', () => {
    const response = new Subject();
    query.mockReturnValueOnce(page([first])).mockReturnValueOnce(response);
    fixture.detectChanges();
    const dialog = fixture.nativeElement.querySelector('dialog') as HTMLDialogElement;
    dialog.showModal = vi.fn();
    component.viewTimeline(first, dialog);
    expect(component.timelineLoading()).toBe(true);
    dialog.dispatchEvent(new Event('close'));
    response.next({ data: { applicationTimeline: timeline } });
    expect(component.timelineLoading()).toBe(false);
    expect(component.selectedApplication()).toBeNull();
  });
});
