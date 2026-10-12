import { Injectable } from '@angular/core';
import { Apollo, gql } from 'apollo-angular';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';

export interface MeCandidateProfileQuery {
  meCandidateProfile: {
    id: string;
    basics: any;
    occupations: any[];
    education: any[];
    skills: any[];
    credentials: any[];
    assets: any[];
    discoverability: any;
  };
}

@Injectable({
  providedIn: 'root',
})
export class CandidateProfileGqlService {
  private readonly ME_CANDIDATE_PROFILE = gql`
    query MeCandidateProfile {
      meCandidateProfile {
        id
        basics
        occupations
        education
        skills
        credentials
        assets
        discoverability
      }
    }
  `;

  constructor(private apollo: Apollo) {}

  watchMeCandidateProfile() {
    return this.apollo.watchQuery<MeCandidateProfileQuery>({
      query: this.ME_CANDIDATE_PROFILE,
      fetchPolicy: 'cache-and-network',
    }).valueChanges;
  }
}
