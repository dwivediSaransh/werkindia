import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi, describe, it, expect, beforeEach } from 'vitest';
import { BuildInfiniteScrollJobListPageComponent } from './build-infinite-scroll-job-list-page.component';
import { CandidateJobsFeatureStoreService } from '../create-angular-candidate-jobs-feature-store/candidate-jobs-feature-store.service';
import { of } from 'rxjs';
import { JobFeedConnection } from '../models/job-feed-connection.model';
import { signal } from '@angular/core';

describe('BuildInfiniteScrollJobListPageComponent', () => {
  let component: BuildInfiniteScrollJobListPageComponent;
  let fixture: ComponentFixture<BuildInfiniteScrollJobListPageComponent>;
  let storeMock: any;

  // Mock state signal with proper typing
  const mockStateSignal = signal<{
    query: {};
    facets: null;
    feed: JobFeedConnection | null;
    loading: boolean;
    error: null;
    lastSearchState: null;
  }>({
    query: {},
    facets: null,
    feed: null,
    loading: false,
    error: null,
    lastSearchState: null,
  });

  beforeEach(async () => {
    storeMock = {
      getState: vi.fn().mockReturnValue(mockStateSignal),
      fetchJobs: vi.fn().mockReturnValue(of(null)),
      fetchFeedPage: vi.fn().mockReturnValue(
        of({
          edges: [],
          pageInfo: { hasNextPage: false, endCursor: null },
        } as JobFeedConnection),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [BuildInfiniteScrollJobListPageComponent],
      providers: [{ provide: CandidateJobsFeatureStoreService, useValue: storeMock }],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildInfiniteScrollJobListPageComponent);
    component = fixture.componentInstance;
    mockStateSignal.set({
      query: {},
      facets: null,
      feed: null,
      loading: false,
      error: null,
      lastSearchState: null,
    });
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should call fetchJobs on init', () => {
    expect(storeMock.fetchJobs).toHaveBeenCalledTimes(1);
  });

  it('should call loadMore when hasNextPage is true and not loading', () => {
    mockStateSignal.set({
      query: {},
      facets: null,
      feed: {
        edges: [
          { cursor: 'cursor1', node: { id: '1', title: 'Job 1', organisationName: 'Org 1' } },
        ],
        pageInfo: { hasNextPage: true, endCursor: 'cursor1' },
      } as JobFeedConnection,
      loading: false,
      error: null,
      lastSearchState: null,
    });
    fixture.detectChanges();

    const spy = vi.spyOn(component, 'loadMore');
    component.loadMore();
    expect(spy).toHaveBeenCalled();
    expect(storeMock.fetchFeedPage).toHaveBeenCalledWith('cursor1');
  });

  it('should not call loadMore when loading is true', () => {
    mockStateSignal.set({
      query: {},
      facets: null,
      feed: {
        edges: [
          { cursor: 'cursor1', node: { id: '1', title: 'Job 1', organisationName: 'Org 1' } },
        ],
        pageInfo: { hasNextPage: true, endCursor: 'cursor1' },
      } as JobFeedConnection,
      loading: true,
      error: null,
      lastSearchState: null,
    });
    fixture.detectChanges();

    const spy = vi.spyOn(component, 'loadMore');
    component.loadMore();
    expect(spy).toHaveBeenCalled();
    expect(storeMock.fetchFeedPage).not.toHaveBeenCalled();
  });

  it('should not call loadMore when hasNextPage is false', () => {
    mockStateSignal.set({
      query: {},
      facets: null,
      feed: {
        edges: [
          { cursor: 'cursor1', node: { id: '1', title: 'Job 1', organisationName: 'Org 1' } },
        ],
        pageInfo: { hasNextPage: false, endCursor: null },
      } as JobFeedConnection,
      loading: false,
      error: null,
      lastSearchState: null,
    });
    fixture.detectChanges();

    const spy = vi.spyOn(component, 'loadMore');
    component.loadMore();
    expect(spy).toHaveBeenCalled();
    expect(storeMock.fetchFeedPage).not.toHaveBeenCalled();
  });
});
