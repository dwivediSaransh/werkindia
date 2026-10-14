import {
  Component,
  AfterViewInit,
  DestroyRef,
  effect,
  inject,
  OnDestroy,
  OnInit,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { CandidateJobsFeatureStoreService } from '../create-angular-candidate-jobs-feature-store/candidate-jobs-feature-store.service';
import { JobFeedConnection } from '../models/job-feed-connection.model';
import { takeUntil } from 'rxjs';
import { BuildMobileJobCardComponent } from '../build-mobile-job-card-component/build-mobile-job-card-component.component';
import { Subject } from 'rxjs';

@Component({
  selector: 'iw-build-infinite-scroll-job-list-page',
  standalone: true,
  imports: [CommonModule, BuildMobileJobCardComponent],
  templateUrl: './build-infinite-scroll-job-list-page.component.html',
})
export class BuildInfiniteScrollJobListPageComponent implements OnInit, OnDestroy {
  private readonly destroy$ = new Subject<void>();
  store = inject(CandidateJobsFeatureStoreService);
  private destroyRef = inject(DestroyRef);
  readonly vm = this.store.getState();
  pageLoaded = 0;
  isLoadingMore = false;
  hasNextPage = false;

  constructor() {
    effect(() => {
      const state = this.vm();
      if (state.feed) {
        this.hasNextPage = state.feed.pageInfo.hasNextPage;
        this.pageLoaded++;
      }
    });
  }

  ngOnInit(): void {
    this.store.fetchJobs();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  fetchJobs(): void {
    this.store.fetchJobs();
  }

  loadMore(): void {
    if (this.isLoadingMore || !this.hasNextPage || this.vm().loading) {
      return;
    }
    this.isLoadingMore = true;
    const after = this.vm().feed?.pageInfo.endCursor ?? null;
    this.store
      .fetchFeedPage(after)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (feed) => {
          this.store.getState().update((s) => ({
            ...s,
            feed: {
              ...feed,
              edges: [...(s.feed?.edges ?? []), ...feed.edges],
            },
          }));
          this.isLoadingMore = false;
          this.hasNextPage = feed.pageInfo.hasNextPage;
        },
        error: () => {
          this.isLoadingMore = false;
          // Error is already handled by the store (sets error state)
        },
      });
  }

  trackByJobId(index: number, edge: { cursor: string; node: { id: string } }): string {
    return edge.node.id;
  }

  // Impression callback: log when a job card is rendered (for simplicity, we log when the component renders a batch)
  // In a real app, you might use IntersectionObserver to track visibility.
  logImpression(): void {
    console.log('Job list impression logged');
  }
}
