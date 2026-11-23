import { Injectable, inject } from '@angular/core';
import { Apollo, gql } from 'apollo-angular';

export interface CandidateProfileView {
  profileId: string;
  displayName: string | null;
  profileStatus: string;
  discoverabilityStatus: string;
  occupations: {
    roleId: number;
    specialisationId: number | null;
    isPrimary: boolean;
    isCurrent: boolean;
    experienceMonths: number;
  }[];
  educations: {
    educationLevelCode: string;
    institution: string | null;
    completionYear: number | null;
  }[];
  skills: { skillId: number; proficiency: string | null; experienceMonths: number }[];
  languages: { languageCode: string; speakingLevel: string | null }[];
  credentials: {
    id: string;
    credentialTypeId: number;
    issuer: string | null;
    expiryDate: string | null;
  }[];
  assets: { assetTypeId: number; ownershipStatus: string }[];
  consents: { purpose: string; status: string; noticeVersion: string }[];
}
export interface MeCandidateProfileQuery {
  meCandidateProfile: {
    isSuccess: boolean;
    errorCode: string | null;
    errorMessage: string | null;
    completionScore: number;
    missingRecommendedFields: { fieldCode: string; label: string }[];
    profile: CandidateProfileView | null;
  };
}
export const ME_CANDIDATE_PROFILE = gql`
  query MeCandidateProfile {
    meCandidateProfile {
      isSuccess
      errorCode
      errorMessage
      completionScore
      missingRecommendedFields {
        fieldCode
        label
      }
      profile {
        profileId
        displayName
        profileStatus
        discoverabilityStatus
        occupations {
          roleId
          specialisationId
          isPrimary
          isCurrent
          experienceMonths
        }
        educations {
          educationLevelCode
          institution
          completionYear
        }
        skills {
          skillId
          proficiency
          experienceMonths
        }
        languages {
          languageCode
          speakingLevel
        }
        credentials {
          id
          credentialTypeId
          issuer
          expiryDate
        }
        assets {
          assetTypeId
          ownershipStatus
        }
        consents {
          purpose
          status
          noticeVersion
        }
      }
    }
  }
`;
@Injectable({ providedIn: 'root' })
export class CandidateProfileGqlService {
  private readonly apollo = inject(Apollo);
  watchMeCandidateProfile() {
    return this.apollo.watchQuery<MeCandidateProfileQuery>({
      query: ME_CANDIDATE_PROFILE,
      fetchPolicy: 'cache-and-network',
    }).valueChanges;
  }
  load() {
    return this.apollo.query<MeCandidateProfileQuery>({
      query: ME_CANDIDATE_PROFILE,
      fetchPolicy: 'network-only',
    });
  }
}
