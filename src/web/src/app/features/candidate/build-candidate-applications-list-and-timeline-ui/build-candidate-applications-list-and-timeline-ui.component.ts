import {
  Component,
  signal,
  inject,
  computed,
  OnInit,
  ChangeDetectionStrategy,
} from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { RouterModule } from '@angular/router';
import { Apollo, gql } from 'apollo-angular';
import { of } from 'rxjs';
import { catchError } from 'rxjs/operators';

export const MY_APPLICATIONS = gql`
  query MyApplications($skip: Int, $take: Int) {
    myApplications(skip: $skip, take: $take) {
      items {
        id
        jobPostingId
        jobTitle
        status
        appliedAt
        lastStatusAt
        source
      }
      totalCount
      skip
      take
    }
  }
`;

export const APPLICATION_TIMELINE = gql`
  query ApplicationTimeline($applicationId: UUID!) {
    applicationTimeline(applicationId: $applicationId) {
      found
      applicationId
      candidateProfileId
      jobPostingId
      jobTitle
      status
      appliedAt
      lastStatusAt
      timeline {
        id
        eventType
        actorType
        actorUserAccountId
        occurredAt
        detailsJson
      }
      requirementAnswers {
        id
        requirementType
        requirementKey
        answerJson
        evaluationStatus
      }
    }
  }
`;

export interface CandidateApplicationItem {
  id: string;
  jobPostingId: string;
  jobTitle: string;
  status: string;
  appliedAt: string;
  lastStatusAt: string;
  source: string;
}

export interface TimelineEvent {
  id: string;
  eventType: string;
  actorType: string;
  actorUserAccountId: string | null;
  occurredAt: string;
  detailsJson: string | null;
}

export interface RequirementAnswer {
  id: string;
  requirementType: string;
  requirementKey: string;
  answerJson: string;
  evaluationStatus: string;
}

export interface ApplicationDetail {
  found: boolean;
  applicationId: string;
  candidateProfileId: string;
  jobPostingId: string;
  jobTitle: string | null;
  status: string;
  appliedAt: string;
  lastStatusAt: string;
  timeline: TimelineEvent[];
  requirementAnswers: RequirementAnswer[];
}

@Component({
  selector: 'iw-build-candidate-applications-list-and-timeline-ui',
  standalone: true,
  imports: [CommonModule, RouterModule, DatePipe],
  templateUrl: './build-candidate-applications-list-and-timeline-ui.component.html',
  styleUrl: './build-candidate-applications-list-and-timeline-ui.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BuildCandidateApplicationsListAndTimelineUiComponent implements OnInit {
  private apollo = inject(Apollo);

  readonly applications = signal<CandidateApplicationItem[]>([]);
  readonly selectedApplication = signal<ApplicationDetail | null>(null);
  readonly selectedTab = signal<string>('ALL');
  readonly loading = signal<boolean>(false);
  readonly timelineLoading = signal<boolean>(false);
  readonly errorMessage = signal<string | null>(null);
  readonly errorCode = signal<string | null>(null);

  readonly statusTabs = ['ALL', 'APPLIED', 'SHORTLISTED', 'INTERVIEW', 'OFFERED', 'REJECTED'];

  readonly filteredApplications = computed(() => {
    const tab = this.selectedTab();
    const list = this.applications();
    if (tab === 'ALL') {
      return list;
    }
    return list.filter((app) => app.status.toUpperCase() === tab);
  });

  ngOnInit(): void {
    this.loadApplications();
  }

  loadApplications(): void {
    this.loading.set(true);
    this.errorMessage.set(null);
    this.errorCode.set(null);

    this.apollo
      .query<{ myApplications: { items: CandidateApplicationItem[]; totalCount: number } }>({
        query: MY_APPLICATIONS,
        variables: { skip: 0, take: 50 },
        fetchPolicy: 'network-only',
      })
      .pipe(
        catchError((err) => {
          this.errorCode.set('FETCH_FAILED');
          this.errorMessage.set(err.message || 'Unable to load applications');
          this.loading.set(false);
          return of(null);
        }),
      )
      .subscribe((result) => {
        this.loading.set(false);
        if (!result || !result.data) return;
        this.applications.set(result.data.myApplications.items || []);
      });
  }

  selectTab(tab: string): void {
    this.selectedTab.set(tab);
  }

  viewTimeline(applicationId: string): void {
    this.timelineLoading.set(true);
    this.apollo
      .query<{ applicationTimeline: ApplicationDetail }>({
        query: APPLICATION_TIMELINE,
        variables: { applicationId },
      })
      .pipe(
        catchError(() => {
          this.timelineLoading.set(false);
          return of(null);
        }),
      )
      .subscribe((result) => {
        this.timelineLoading.set(false);
        if (result?.data?.applicationTimeline?.found) {
          this.selectedApplication.set(result.data.applicationTimeline);
        }
      });
  }

  closeTimeline(): void {
    this.selectedApplication.set(null);
  }

  getStatusClass(status: string): string {
    switch (status.toUpperCase()) {
      case 'APPLIED':
        return 'chip-applied';
      case 'SHORTLISTED':
        return 'chip-shortlisted';
      case 'INTERVIEW':
        return 'chip-interview';
      case 'OFFERED':
        return 'chip-offered';
      case 'REJECTED':
        return 'chip-rejected';
      case 'WITHDRAWN':
        return 'chip-withdrawn';
      default:
        return 'chip-default';
    }
  }
}
