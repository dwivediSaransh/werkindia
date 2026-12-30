import { DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { Apollo } from 'apollo-angular';
import { Subscription } from 'rxjs';
import {
  ApplicationTimelineDocument,
  ApplicationTimelineQuery,
  MyApplicationsDocument,
  MyApplicationsQuery,
} from '../../../core/graphql/generated/graphql';

export type CandidateApplicationItem = MyApplicationsQuery['myApplications']['items'][number];
export type ApplicationDetail = ApplicationTimelineQuery['applicationTimeline'];

const PAGE_SIZE = 20;
const APPLICATION_STATUSES: Record<string, { label: string; chip: string }> = {
  APPLIED: { label: 'Applied', chip: 'chip-applied' },
  UNDERREVIEW: { label: 'Under review', chip: 'chip-interview' },
  SHORTLISTED: { label: 'Shortlisted', chip: 'chip-shortlisted' },
  HIRED: { label: 'Hired', chip: 'chip-offered' },
  REJECTED: { label: 'Rejected', chip: 'chip-rejected' },
  WITHDRAWN: { label: 'Withdrawn', chip: 'chip-withdrawn' },
};

const EVENT_LABELS: Record<string, string> = {
  APPLIED: 'Application submitted',
  SCREENINGSUBMITTED: 'Screening submitted',
  REVIEWED: 'Application reviewed',
  SHORTLISTED: 'Shortlisted',
  HIRED: 'Hired',
  REJECTED: 'Application declined',
  WITHDRAWN: 'Application withdrawn',
};

function statusKey(value: string | null): string {
  return value?.replace(/[\s_-]+/g, '').toUpperCase() ?? '';
}

@Component({
  selector: 'iw-build-candidate-applications-list-and-timeline-ui',
  standalone: true,
  imports: [RouterLink, DatePipe],
  templateUrl: './build-candidate-applications-list-and-timeline-ui.component.html',
  styleUrl: './build-candidate-applications-list-and-timeline-ui.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BuildCandidateApplicationsListAndTimelineUiComponent implements OnInit {
  private readonly apollo = inject(Apollo);
  private readonly destroyRef = inject(DestroyRef);
  private readonly nextOffset = signal(0);
  private readonly totalCount = signal(0);
  private timelineSubscription?: Subscription;
  private timelineTrigger?: HTMLButtonElement;

  readonly applications = signal<CandidateApplicationItem[]>([]);
  readonly timelineApplication = signal<CandidateApplicationItem | null>(null);
  readonly selectedApplication = signal<ApplicationDetail | null>(null);
  readonly selectedTab = signal('ALL');
  readonly loading = signal(false);
  readonly timelineLoading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly timelineError = signal<string | null>(null);
  readonly hasMore = computed(() => this.nextOffset() < this.totalCount());
  readonly statusTabs = [
    { key: 'ALL', label: 'All' },
    ...Object.entries(APPLICATION_STATUSES).map(([key, { label }]) => ({ key, label })),
  ];
  readonly filteredApplications = computed(() => {
    const tab = this.selectedTab();
    return tab === 'ALL'
      ? this.applications()
      : this.applications().filter((application) => statusKey(application.status) === tab);
  });

  ngOnInit(): void {
    this.loadApplications();
  }

  loadApplications(): void {
    if (this.loading() || (this.applications().length > 0 && !this.hasMore())) return;
    this.loading.set(true);
    this.errorMessage.set(null);

    const showError = () => {
      this.loading.set(false);
      this.errorMessage.set('We couldn’t load your applications. Please try again.');
    };

    this.apollo
      .query({
        query: MyApplicationsDocument,
        variables: { skip: this.nextOffset(), take: PAGE_SIZE },
        fetchPolicy: 'network-only',
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ data, error }) => {
          const page = data?.myApplications;
          if (error || !page) {
            showError();
            return;
          }

          const itemsById = new Map(this.applications().map((item) => [item.id, item]));
          for (const item of page.items) itemsById.set(item.id, item);
          this.applications.set([...itemsById.values()]);
          this.totalCount.set(page.totalCount);
          this.nextOffset.set(
            page.items.length > 0 ? page.skip + page.items.length : page.totalCount,
          );
          this.loading.set(false);
        },
        error: showError,
      });
  }

  selectTab(tab: string): void {
    this.selectedTab.set(tab);
  }

  viewTimeline(
    application: CandidateApplicationItem,
    dialog: HTMLDialogElement,
    trigger?: HTMLButtonElement,
  ): void {
    this.timelineTrigger = trigger;
    this.timelineApplication.set(application);
    if (!dialog.open) dialog.showModal();
    this.loadTimeline();
  }

  loadTimeline(): void {
    const application = this.timelineApplication();
    if (!application) return;
    this.timelineSubscription?.unsubscribe();
    this.timelineLoading.set(true);
    this.timelineError.set(null);
    this.selectedApplication.set(null);

    const showError = (message: string) => {
      this.timelineLoading.set(false);
      this.timelineError.set(message);
    };
    const fetchFailed = 'We couldn’t load this timeline. Please try again.';

    this.timelineSubscription = this.apollo
      .query({
        query: ApplicationTimelineDocument,
        variables: { applicationId: application.id },
        fetchPolicy: 'network-only',
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ data, error }) => {
          const timeline = data?.applicationTimeline;
          if (error || !timeline) showError(fetchFailed);
          else if (!timeline.found || timeline.applicationId !== application.id)
            showError('This application timeline is unavailable.');
          else {
            this.selectedApplication.set(timeline);
            this.timelineLoading.set(false);
          }
        },
        error: () => showError(fetchFailed),
      });
  }

  closeTimeline(): void {
    this.timelineSubscription?.unsubscribe();
    this.timelineApplication.set(null);
    this.selectedApplication.set(null);
    this.timelineLoading.set(false);
    this.timelineError.set(null);
    this.timelineTrigger?.focus();
    this.timelineTrigger = undefined;
  }

  statusLabel(status: string | null): string {
    return APPLICATION_STATUSES[statusKey(status)]?.label ?? 'Status unavailable';
  }

  getStatusClass(status: string | null): string {
    return APPLICATION_STATUSES[statusKey(status)]?.chip ?? 'chip-default';
  }

  eventLabel(eventType: string): string {
    return EVENT_LABELS[statusKey(eventType)] ?? 'Application updated';
  }
}
