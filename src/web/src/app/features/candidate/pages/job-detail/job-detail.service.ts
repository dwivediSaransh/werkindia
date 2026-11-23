import { Injectable, inject } from '@angular/core';
import { Apollo } from 'apollo-angular';
import { map } from 'rxjs';
import {
  JobSeekerJobDetailDocument,
  JobSeekerJobDetailQuery,
} from '../../../../core/graphql/generated/graphql';

export type JobSeekerDetail = NonNullable<JobSeekerJobDetailQuery['jobDetail']>;
@Injectable({ providedIn: 'root' })
export class JobDetailService {
  private readonly apollo = inject(Apollo);
  load(id: string) {
    return this.apollo
      .query({ query: JobSeekerJobDetailDocument, variables: { id }, fetchPolicy: 'network-only' })
      .pipe(
        map((result) => {
          if (result.error) throw result.error;
          return result.data?.jobDetail ?? null;
        }),
      );
  }
}
