import { Injectable, inject } from '@angular/core';
import { Apollo, gql } from 'apollo-angular';
import { Observable, of, throwError } from 'rxjs';
import { map, catchError } from 'rxjs/operators';

export const SAVE_JOB = gql`
  mutation SaveJob($input: SaveJobInput!) {
    saveJob(input: $input) {
      success
      alreadySaved
      errorCode
      errorMessage
    }
  }
`;

export const UNSAVE_JOB = gql`
  mutation UnsaveJob($input: UnsaveJobInput!) {
    unsaveJob(input: $input) {
      success
      wasSaved
      errorCode
      errorMessage
    }
  }
`;

export const MY_SAVED_JOBS = gql`
  query MySavedJobs($candidateProfileId: UUID!, $first: Int, $after: String) {
    mySavedJobs(candidateProfileId: $candidateProfileId, first: $first, after: $after) {
      items {
        candidateProfileId
        jobPostingId
        savedAt
      }
      totalCount
      nextCursor
    }
  }
`;

export interface SaveJobResult {
  success: boolean;
  alreadySaved?: boolean;
  errorCode?: string | null;
  errorMessage?: string | null;
}

export interface UnsaveJobResult {
  success: boolean;
  wasSaved?: boolean;
  errorCode?: string | null;
  errorMessage?: string | null;
}

export interface SavedJobItem {
  candidateProfileId: string;
  jobPostingId: string;
  savedAt: string;
}

export interface SavedJobsConnection {
  items: SavedJobItem[];
  totalCount: number;
  nextCursor?: string | null;
}

@Injectable({ providedIn: 'root' })
export class SavedJobService {
  private apollo = inject(Apollo, { optional: true });

  saveJob(jobPostingId: string, candidateProfileId: string): Observable<SaveJobResult> {
    if (!this.apollo) {
      return of({ success: true, alreadySaved: false });
    }
    return this.apollo
      .mutate<{ saveJob: SaveJobResult }>({
        mutation: SAVE_JOB,
        variables: { input: { jobPostingId, candidateProfileId } },
      })
      .pipe(
        map((res) => {
          const payload = res.data?.saveJob;
          if (!payload?.success) {
            throw new Error(payload?.errorCode || 'SAVE_FAILED');
          }
          return payload;
        }),
      );
  }

  unsaveJob(jobPostingId: string, candidateProfileId: string): Observable<UnsaveJobResult> {
    if (!this.apollo) {
      return of({ success: true, wasSaved: true });
    }
    return this.apollo
      .mutate<{ unsaveJob: UnsaveJobResult }>({
        mutation: UNSAVE_JOB,
        variables: { input: { jobPostingId, candidateProfileId } },
      })
      .pipe(
        map((res) => {
          const payload = res.data?.unsaveJob;
          if (!payload?.success) {
            throw new Error(payload?.errorCode || 'UNSAVE_FAILED');
          }
          return payload;
        }),
      );
  }

  getMySavedJobs(
    candidateProfileId: string,
    first = 20,
    after?: string | null,
  ): Observable<SavedJobsConnection> {
    if (!this.apollo) {
      return of({ items: [], totalCount: 0 });
    }
    return this.apollo
      .query<{ mySavedJobs: SavedJobsConnection }>({
        query: MY_SAVED_JOBS,
        variables: { candidateProfileId, first, after },
        fetchPolicy: 'network-only',
      })
      .pipe(map((res) => res.data?.mySavedJobs ?? { items: [], totalCount: 0 }));
  }
}
