import { Injectable, signal } from '@angular/core';
import { Apollo, gql } from 'apollo-angular';
import { Observable, of, switchMap, tap, catchError, map } from 'rxjs';
import { JobSearchInput } from '../models/job-search-input.model';
import { JobSearchResultPage } from '../models/job-search-result-page.model';
import { JobSearchFacetsPayload } from '../models/job-search-facets-payload.model';
import { JobFeedConnection } from '../models/job-feed-connection.model';

interface CandidateJobsStoreState {
  query: JobSearchInput;
  facets: JobSearchFacetsPayload | null;
  feed: JobFeedConnection | null;
  loading: boolean;
  error: string | null;
  lastSearchState: JobSearchInput | null;
}

const initialState: CandidateJobsStoreState = {
  query: {},
  facets: null,
  feed: null,
  loading: false,
  error: null,
  lastSearchState: null,
};

@Injectable({ providedIn: 'root' })
export class CandidateJobsFeatureStoreService {
  private state = signal<CandidateJobsStoreState>(initialState);

  constructor(private apollo: Apollo) {
    const savedState = this.loadLastSearchState();
    if (savedState) {
      this.state.update((s) => ({ ...s, lastSearchState: savedState }));
    }
  }

  // Load last search state from storage (localStorage)
  private loadLastSearchState(): JobSearchInput | null {
    try {
      const item = localStorage.getItem('lastSearchState');
      return item ? JSON.parse(item) : null;
    } catch {
      return null;
    }
  }

  // Save search state to storage (localStorage)
  private saveSearchState(state: JobSearchInput) {
    try {
      localStorage.setItem('lastSearchState', JSON.stringify(state));
    } catch {
      // ignore
    }
  }

  // Get the state as a signal
  getState() {
    return this.state;
  }

  // Set query (search text, filters, etc.)
  setQuery(query: JobSearchInput) {
    this.state.update((s) => ({ ...s, query, loading: true, error: null }));
    // Optionally, we could auto-fetch here, but we'll leave it to the caller
  }

  // Fetch jobs based on current query
  fetchJobs() {
    const query = this.state().query;
    return this.fetchJobSearch(query).pipe(
      tap((result) => {
        this.state.update((s) => ({
          ...s,
          ...result,
          loading: false,
          error: null,
          lastSearchState: query,
        }));
        this.saveSearchState(query);
      }),
      catchError((error) => {
        this.state.update((s) => ({
          ...s,
          loading: false,
          error: error.message || 'Unknown error',
        }));
        return of(null);
      }),
    );
  }

  // Fetch facets based on current query
  fetchFacets() {
    const query = this.state().query;
    return this.fetchJobSearchFacets(query).pipe(
      tap((facets) => {
        this.state.update((s) => ({ ...s, facets, loading: false, error: null }));
      }),
      catchError((error) => {
        this.state.update((s) => ({
          ...s,
          loading: false,
          error: error.message || 'Unknown error',
        }));
        return of(null);
      }),
    );
  }

  // Fetch job feed (personalized)
  fetchFeed() {
    const query = this.state().query;
    return this.fetchJobFeed(query, 20, null).pipe(
      tap((feed) => {
        this.state.update((s) => ({ ...s, feed, loading: false, error: null }));
      }),
      catchError((error) => {
        this.state.update((s) => ({
          ...s,
          loading: false,
          error: error.message || 'Unknown error',
        }));
        return of(null);
      }),
    );
  }

  private fetchJobSearch(input: JobSearchInput): Observable<{ [key: string]: any }> {
    const query = gql`
      query JobSearch($input: JobSearchInput!) {
        jobSearch(input: $input) {
          items {
            id
            title
            organisationName
            // Add other fields as needed
          }
          pageInfo {
            hasNextPage
            endCursor
          }
        }
      }
    `;
    return this.apollo
      .query<{ jobSearch: any }>({
        query,
        variables: { input },
        fetchPolicy: 'network-only',
      })
      .pipe(map((result) => result.data!.jobSearch));
  }

  private fetchJobSearchFacets(input: JobSearchInput): Observable<JobSearchFacetsPayload> {
    const query = gql`
      query JobSearchFacets($input: JobSearchInput!) {
        jobSearchFacets(input: $input) {
          roleIds
          specialisationIds
          workModes
          engagementModes
          educationLevelCounts
          experienceBucketCounts
          courseCodeCounts
        }
      }
    `;
    return this.apollo
      .query<{ jobSearchFacets: JobSearchFacetsPayload }>({
        query,
        variables: { input },
        fetchPolicy: 'network-only',
      })
      .pipe(map((result) => result.data!.jobSearchFacets));
  }

  private fetchJobFeed(
    input: JobSearchInput,
    first: number,
    after: string | null,
  ): Observable<JobFeedConnection> {
    const query = gql`
      query JobFeed($input: JobSearchInput, $first: Int, $after: String) {
        jobFeed(input: $input, first: $first, after: $after) {
          edges {
            cursor
            node {
              id
              title
              organisationName
              // Add other fields as needed
            }
          }
          pageInfo {
            hasNextPage
            endCursor
          }
        }
      }
    `;
    return this.apollo
      .query<{ jobFeed: JobFeedConnection }>({
        query,
        variables: { input, first, after },
        fetchPolicy: 'network-only',
      })
      .pipe(map((result) => result.data!.jobFeed));
  }

  /**
   * Fetch a page of job feed for pagination.
   * @param after Cursor for pagination (null for first page)
   */
  public fetchFeedPage(after: string | null): Observable<JobFeedConnection> {
    return this.fetchJobFeed(this.state().query, 20, after);
  }
}
