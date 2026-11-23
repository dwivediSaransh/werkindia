import { gql } from 'apollo-angular';

export interface EmployerCandidateNoteDto {
  id: string;
  relationshipId: string;
  note: string;
  authorUserAccountId: string;
  createdAt: string;
}

export interface EmployerCandidateTagDto {
  id: string;
  organisationId: string;
  name: string;
  createdAt: string;
}

export interface EmployerCandidateRelationshipDto {
  id: string;
  organisationId: string;
  candidateProfileId: string;
  stage: string;
  source: string | null;
  ownerUserAccountId: string | null;
  firstInteractionAt: string;
  lastInteractionAt: string;
  doNotContact: boolean;
  notes: EmployerCandidateNoteDto[];
  tags: EmployerCandidateTagDto[];
  linkedJobIds: string[];
}

export interface EmployerCandidateRelationshipResponse {
  employerCandidateRelationship: EmployerCandidateRelationshipDto | null;
}

export interface EmployerCandidateTagsResponse {
  employerCandidateTags: EmployerCandidateTagDto[];
}

export interface UpsertEmployerCandidateStageInput {
  organisationId: string;
  candidateProfileId: string;
  stage: string;
  source?: string | null;
  jobPostingId?: string | null;
  ownerUserAccountId?: string | null;
}

export interface UpsertEmployerCandidateStageResponse {
  upsertEmployerCandidateStage: EmployerCandidateRelationshipDto;
}

export interface AssignEmployerCandidateOwnerResponse {
  assignEmployerCandidateOwner: EmployerCandidateRelationshipDto;
}

export interface AddEmployerCandidateNoteResponse {
  addEmployerCandidateNote: EmployerCandidateNoteDto;
}

export interface AddEmployerCandidateTagResponse {
  addEmployerCandidateTag: EmployerCandidateTagDto;
}

export interface TagEmployerCandidateResponse {
  tagEmployerCandidate: EmployerCandidateRelationshipDto;
}

export interface UntagEmployerCandidateResponse {
  untagEmployerCandidate: EmployerCandidateRelationshipDto;
}

export const GET_RELATIONSHIP_QUERY = gql`
  query EmployerCandidateRelationship($organisationId: UUID!, $candidateProfileId: UUID!) {
    employerCandidateRelationship(
      organisationId: $organisationId
      candidateProfileId: $candidateProfileId
    ) {
      id
      organisationId
      candidateProfileId
      stage
      source
      ownerUserAccountId
      firstInteractionAt
      lastInteractionAt
      doNotContact
      notes {
        id
        relationshipId
        note
        authorUserAccountId
        createdAt
      }
      tags {
        id
        organisationId
        name
        createdAt
      }
      linkedJobIds
    }
  }
`;

export const GET_TAGS_QUERY = gql`
  query EmployerCandidateTags($organisationId: UUID!) {
    employerCandidateTags(organisationId: $organisationId) {
      id
      organisationId
      name
      createdAt
    }
  }
`;

export const UPSERT_STAGE_MUTATION = gql`
  mutation UpsertEmployerCandidateStage($input: EmployerCandidateStageInput!) {
    upsertEmployerCandidateStage(input: $input) {
      id
      organisationId
      candidateProfileId
      stage
      source
      ownerUserAccountId
      firstInteractionAt
      lastInteractionAt
      doNotContact
      notes {
        id
        relationshipId
        note
        authorUserAccountId
        createdAt
      }
      tags {
        id
        organisationId
        name
        createdAt
      }
      linkedJobIds
    }
  }
`;

export const ASSIGN_OWNER_MUTATION = gql`
  mutation AssignEmployerCandidateOwner(
    $organisationId: UUID!
    $candidateProfileId: UUID!
    $ownerUserAccountId: UUID
  ) {
    assignEmployerCandidateOwner(
      organisationId: $organisationId
      candidateProfileId: $candidateProfileId
      ownerUserAccountId: $ownerUserAccountId
    ) {
      id
      organisationId
      candidateProfileId
      stage
      source
      ownerUserAccountId
      firstInteractionAt
      lastInteractionAt
      doNotContact
      notes {
        id
        relationshipId
        note
        authorUserAccountId
        createdAt
      }
      tags {
        id
        organisationId
        name
        createdAt
      }
      linkedJobIds
    }
  }
`;

export const ADD_NOTE_MUTATION = gql`
  mutation AddEmployerCandidateNote($relationshipId: UUID!, $note: String!) {
    addEmployerCandidateNote(relationshipId: $relationshipId, note: $note) {
      id
      relationshipId
      note
      authorUserAccountId
      createdAt
    }
  }
`;

export const ADD_TAG_MUTATION = gql`
  mutation AddEmployerCandidateTag($organisationId: UUID!, $name: String!) {
    addEmployerCandidateTag(organisationId: $organisationId, name: $name) {
      id
      organisationId
      name
      createdAt
    }
  }
`;

export const TAG_CANDIDATE_MUTATION = gql`
  mutation TagEmployerCandidate($relationshipId: UUID!, $tagId: UUID!) {
    tagEmployerCandidate(relationshipId: $relationshipId, tagId: $tagId) {
      id
      organisationId
      candidateProfileId
      stage
      source
      ownerUserAccountId
      firstInteractionAt
      lastInteractionAt
      doNotContact
      notes {
        id
        relationshipId
        note
        authorUserAccountId
        createdAt
      }
      tags {
        id
        organisationId
        name
        createdAt
      }
      linkedJobIds
    }
  }
`;

export const UNTAG_CANDIDATE_MUTATION = gql`
  mutation UntagEmployerCandidate($relationshipId: UUID!, $tagId: UUID!) {
    untagEmployerCandidate(relationshipId: $relationshipId, tagId: $tagId) {
      id
      organisationId
      candidateProfileId
      stage
      source
      ownerUserAccountId
      firstInteractionAt
      lastInteractionAt
      doNotContact
      notes {
        id
        relationshipId
        note
        authorUserAccountId
        createdAt
      }
      tags {
        id
        organisationId
        name
        createdAt
      }
      linkedJobIds
    }
  }
`;
