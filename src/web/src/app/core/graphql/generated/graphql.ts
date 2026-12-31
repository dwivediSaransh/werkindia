/* eslint-disable */
/** Internal type. DO NOT USE DIRECTLY. */
type Exact<T extends { [key: string]: unknown }> = { [K in keyof T]: T[K] };
/** Internal type. DO NOT USE DIRECTLY. */
export type Incremental<T> =
  T | { [P in keyof T]?: P extends ' $fragmentName' | '__typename' ? T[P] : never };
import { TypedDocumentNode as DocumentNode } from '@graphql-typed-document-node/core';
export type AcceptJobOfferInput = {
  notes?: string | null | undefined;
  offerId: string;
  organisationId: string;
};

export type ApplicationGate = 'BLOCK' | 'NONE' | 'WARN';

export type ChangePlanInputTypeInput = {
  newPlanId: string;
  organisationId: string;
};

export type CreateCheckoutSessionInputTypeInput = {
  cancelUrl?: string | null | undefined;
  organisationId: string;
  planCode: string;
  successUrl?: string | null | undefined;
};

export type CreateJobDraftInput = {
  callerUserAccountId: string;
  description: string;
  engagementMode: string;
  expiresAt?: string | null | undefined;
  locations?: Array<JobDraftLocationInput> | null | undefined;
  organisationId: string;
  requirements?: DraftJobRequirementsInput | null | undefined;
  roleId: number;
  specialisationId?: number | null | undefined;
  title: string;
  urgency?: string | null | undefined;
  vacancyCount?: number | null | undefined;
  workContextId?: number | null | undefined;
};

export type CreateJobOfferInput = {
  applicationId: string;
  expiresAt?: string | null | undefined;
  notes?: string | null | undefined;
  offeredCompensationJson?: string | null | undefined;
  organisationId: string;
  proposedStartDate?: string | null | undefined;
  status?: string;
};

export type CreateOrganisationInput = {
  creatorUserAccountId: string;
  employeeBand?: string | null | undefined;
  legalName: string;
  nic2025Code?: string | null | undefined;
  organisationType?: string | null | undefined;
  sector?: EmployerSectorInput | null | undefined;
  tradeName?: string | null | undefined;
};

export type DraftEducationRequirementInput = {
  courseCode?: string | null | undefined;
  educationLevelCode: string;
  gate?: ApplicationGate;
  level?: RequirementLevel;
};

export type DraftExperiencePolicy = 'ANY' | 'EXPERIENCED' | 'FRESHER';

export type DraftExperienceRequirementInput = {
  gate?: ApplicationGate;
  level?: RequirementLevel;
  maxMonths?: number | null | undefined;
  minMonths?: number | null | undefined;
  policy: DraftExperiencePolicy;
};

export type DraftJobRequirementsInput = {
  assets?: Array<DraftTaxonomyRequirementInput> | null | undefined;
  credentials?: Array<DraftTaxonomyRequirementInput> | null | undefined;
  education?: Array<DraftEducationRequirementInput> | null | undefined;
  experience?: DraftExperienceRequirementInput | null | undefined;
  languages?: Array<DraftLanguageRequirementInput> | null | undefined;
  skills?: Array<DraftSkillRequirementInput> | null | undefined;
};

export type DraftLanguageRequirementInput = {
  gate?: ApplicationGate;
  languageCode: string;
  level?: RequirementLevel;
  minProficiency?: string | null | undefined;
};

export type DraftSkillRequirementInput = {
  gate?: ApplicationGate;
  level?: RequirementLevel;
  minMonthsExperience?: number | null | undefined;
  minProficiency?: string | null | undefined;
  skillId: number;
};

export type DraftTaxonomyRequirementInput = {
  gate?: ApplicationGate;
  level?: RequirementLevel;
  taxonomyId: number;
};

export type EmployerSectorInput = 'Government' | 'Household' | 'Ngo' | 'Private' | 'Psu';

export type GeographyType = 'CITY' | 'COUNTRY' | 'DISTRICT' | 'LOCALITY' | 'PIN' | 'STATE';

export type InviteMemberInput = {
  expiresAt: string;
  invitedByUserAccountId: string;
  inviteeIdentifierHash: Array<unknown>;
  inviteeIdentifierType: string;
  organisationId: string;
  role: string;
  tokenHash: Array<unknown>;
};

export type JobDraftLocationInput = {
  candidateRadiusKm?: number | null | undefined;
  geographyId: string;
};

export type RequirementLevel = 'OPTIONAL' | 'PREFERRED' | 'REQUIRED';

export type RevokeInvitationInput = {
  invitationId: string;
  revokedByUserAccountId: string;
};

export type SendJobOfferInput = {
  expiresAt?: string | null | undefined;
  offerId: string;
  organisationId: string;
};

export type SubscriptionStatusType =
  | 'ACTIVE'
  | 'CANCELED'
  | 'INCOMPLETE'
  | 'INCOMPLETE_EXPIRED'
  | 'PAST_DUE'
  | 'SUSPENDED'
  | 'TRIALING';

export type UnlockCandidateProfileInput = {
  callerUserId: string;
  candidateProfileId: string;
  idempotencyKey?: string | null | undefined;
  organisationId: string;
};

export type UpdateJobDraftInput = {
  callerUserAccountId: string;
  description?: string | null | undefined;
  engagementMode?: string | null | undefined;
  expiresAt?: string | null | undefined;
  jobPostingId: string;
  locations?: Array<JobDraftLocationInput> | null | undefined;
  organisationId: string;
  requirements?: DraftJobRequirementsInput | null | undefined;
  roleId?: number | null | undefined;
  specialisationId?: number | null | undefined;
  title?: string | null | undefined;
  urgency?: string | null | undefined;
  vacancyCount?: number | null | undefined;
  workContextId?: number | null | undefined;
};

export type WithdrawJobOfferInput = {
  offerId: string;
  organisationId: string;
  reason?: string | null | undefined;
};

export type MyApplicationsQueryVariables = Exact<{
  skip: number;
  take: number;
}>;

export type MyApplicationsQuery = {
  myApplications: {
    totalCount: number;
    skip: number;
    items: Array<{
      id: string;
      jobPostingId: string;
      jobTitle: string;
      status: string;
      appliedAt: string;
      lastStatusAt: string;
    }>;
  };
};

export type ApplicationTimelineQueryVariables = Exact<{
  applicationId: string;
}>;

export type ApplicationTimelineQuery = {
  applicationTimeline: {
    found: boolean;
    applicationId: string | null;
    jobTitle: string | null;
    status: string | null;
    timeline: Array<{ id: string; eventType: string; occurredAt: string }>;
  };
};

export type GetVersionQueryVariables = Exact<{ [key: string]: never }>;

export type GetVersionQuery = { version: string };

export type JobFamiliesQueryVariables = Exact<{ [key: string]: never }>;

export type JobFamiliesQuery = {
  jobFamilies: Array<{
    id: number;
    code: string;
    name: string;
    parentCode: string | null;
    parentName: string | null;
    taxonomyVersionId: number;
    taxonomyVersion: string | null;
    isActive: boolean;
    createdAt: string | null;
  }>;
};

export type RolesQueryVariables = Exact<{
  jobFamilyId?: number | null | undefined;
}>;

export type RolesQuery = {
  roles: Array<{
    id: number;
    canonicalName: string;
    slug: string;
    jobFamilyId: number;
    jobFamilyCode: string | null;
    jobFamilyName: string | null;
    taxonomyVersionId: number;
    taxonomyVersion: string | null;
    isActive: boolean;
    validFrom: string | null;
    validTo: string | null;
    createdAt: string | null;
  }>;
};

export type SpecialisationsQueryVariables = Exact<{
  roleId?: number | null | undefined;
}>;

export type SpecialisationsQuery = {
  specialisations: Array<{
    id: number;
    roleId: number;
    roleCanonicalName: string | null;
    roleSlug: string | null;
    name: string;
    code: string;
    parentCode: string | null;
    parentName: string | null;
    isActive: boolean;
    createdAt: string | null;
  }>;
};

export type WorkContextsQueryVariables = Exact<{
  roleId?: number | null | undefined;
}>;

export type WorkContextsQuery = {
  workContexts: Array<{
    id: number;
    roleId: number;
    roleCanonicalName: string | null;
    roleSlug: string | null;
    code: string;
    name: string;
    isActive: boolean;
    createdAt: string | null;
  }>;
};

export type SkillsQueryVariables = Exact<{ [key: string]: never }>;

export type SkillsQuery = {
  skills: Array<{
    id: number;
    code: string;
    name: string;
    description: string | null;
    parentCode: string | null;
    parentName: string | null;
    taxonomyVersionId: number;
    taxonomyVersion: string | null;
    isActive: boolean;
    createdAt: string | null;
  }>;
};

export type TaxonomyVersionsQueryVariables = Exact<{ [key: string]: never }>;

export type TaxonomyVersionsQuery = {
  taxonomyVersions: Array<{
    id: number;
    semanticVersion: string;
    status: string;
    releaseNotes: string | null;
    effectiveFrom: string | null;
    createdAt: string | null;
  }>;
};

export type GeographiesQueryVariables = Exact<{
  type?: GeographyType | null | undefined;
  search?: string | null | undefined;
}>;

export type GeographiesQuery = {
  geographies: Array<{
    id: string;
    type: string;
    code: string | null;
    name: string;
    parentId: string | null;
    parentCode: string | null;
    parentName: string | null;
    latitude: number | null;
    longitude: number | null;
    createdAt: string | null;
  }>;
};

export type GeographyHierarchyQueryVariables = Exact<{
  type?: GeographyType | null | undefined;
  search?: string | null | undefined;
}>;

export type GeographyHierarchyQuery = {
  geographyHierarchy: Array<{
    id: string;
    type: string;
    code: string | null;
    name: string;
    parentId: string | null;
    parentCode: string | null;
    parentName: string | null;
    latitude: number | null;
    longitude: number | null;
    createdAt: string | null;
  }>;
};

export type JobSeekerJobDetailQueryVariables = Exact<{
  id: string;
}>;

export type JobSeekerJobDetailQuery = {
  jobDetail: {
    id: string;
    jobPostingId: string;
    title: string;
    organisationName: string;
    description: string;
    roleName: string | null;
    primaryCity: string | null;
    primaryState: string | null;
    minSalary: number | null;
    maxSalary: number | null;
    currency: string;
    payFrequency: string | null;
    workMode: string;
    engagementMode: string;
    shiftType: string | null;
    workContext: string | null;
    minExperienceMonths: number | null;
    maxExperienceMonths: number | null;
    fresherFriendly: boolean;
    minEducationLevelCode: string | null;
    courseCode: string | null;
    vacancyCount: number | null;
    postedAt: string | null;
    expiresAt: string | null;
    hasBonus: boolean;
    hasIncentive: boolean;
    urgency: string;
    availableActions: Array<string>;
    match: {
      status: string;
      hardBlocks: Array<string>;
      warnings: Array<string>;
      missingFields: Array<string>;
      reasons: Array<string>;
    } | null;
  } | null;
};

export type CandidateAccessStatusQueryVariables = Exact<{
  organisationId: string;
}>;

export type CandidateAccessStatusQuery = {
  candidateAccessStatus: { freeLimit: number; freeUsed: number; freeRemaining: number };
};

export type UnlockCandidateProfileMutationVariables = Exact<{
  input: UnlockCandidateProfileInput;
}>;

export type UnlockCandidateProfileMutation = {
  unlockCandidateProfile: {
    success: boolean;
    accessSource: string;
    freeLimit: number;
    freeUsed: number;
    freeRemaining: number;
    paywallRequired: boolean;
    errorCode: string | null;
    errorMessage: string | null;
  };
};

export type GetPlansQueryVariables = Exact<{ [key: string]: never }>;

export type GetPlansQuery = {
  getPlans: Array<{
    monthlyAmount: number | null;
    yearlyAmount: number | null;
    currency: string;
    freeTrialDays: number | null;
    id: string;
    code: string;
    name: string;
    description: string | null;
    isActive: boolean;
    createdAt: string;
  }>;
};

export type GetSubscriptionQueryVariables = Exact<{
  organisationId: string;
}>;

export type GetSubscriptionQuery = {
  getSubscription: {
    id: string;
    planId: string;
    planCode: string;
    planName: string;
    status: SubscriptionStatusType;
    currentPeriodStart: string;
    currentPeriodEnd: string;
    cancelAtPeriodEnd: boolean;
    createdAt: string;
  } | null;
};

export type GetUsageQueryVariables = Exact<{
  organisationId: string;
}>;

export type GetUsageQuery = {
  getUsage: {
    freeCandidateUnlockLimit: number;
    freeCandidateUnlockUsed: number;
    freeCandidateUnlockRemaining: number;
  };
};

export type CreateCheckoutSessionMutationVariables = Exact<{
  input: CreateCheckoutSessionInputTypeInput;
}>;

export type CreateCheckoutSessionMutation = {
  createCheckoutSession: {
    checkoutUrl: string;
    sessionId: string;
    providerSessionId: string;
    success: boolean;
    errorCode: string | null;
    errorMessage: string | null;
  };
};

export type ChangePlanMutationVariables = Exact<{
  input: ChangePlanInputTypeInput;
}>;

export type ChangePlanMutation = {
  changePlan: {
    id: string;
    planId: string;
    planCode: string;
    planName: string;
    status: SubscriptionStatusType;
    currentPeriodStart: string;
    currentPeriodEnd: string;
    cancelAtPeriodEnd: boolean;
    createdAt: string;
  };
};

export type CancelSubscriptionMutationVariables = Exact<{
  organisationId: string;
}>;

export type CancelSubscriptionMutation = { cancelSubscription: boolean };

export type MyOrganisationsQueryVariables = Exact<{ [key: string]: never }>;

export type MyOrganisationsQuery = {
  myOrganisations: Array<{
    id: string;
    legalName: string;
    tradeName: string | null;
    sector: string | null;
    employeeBand: string | null;
    organisationType: string | null;
    nic2025Code: string | null;
    verificationStatus: string | null;
    createdAt: string | null;
    role: string | null;
  }>;
};

export type CreateOrganisationMutationVariables = Exact<{
  input: CreateOrganisationInput;
}>;

export type CreateOrganisationMutation = {
  createOrganisation: {
    isActive: boolean;
    organisationId: string;
    legalName: string | null;
    tradeName: string | null;
    sector: string | null;
    employeeBand: string | null;
    role: string | null;
    createdAt: string | null;
    errorCode: string | null;
    errorMessage: string | null;
  };
};

export type InviteMemberMutationVariables = Exact<{
  input: InviteMemberInput;
}>;

export type InviteMemberMutation = {
  inviteMember: {
    isSuccess: boolean;
    invitationId: string | null;
    errorCode: string | null;
    errorMessage: string | null;
  };
};

export type PendingInvitationsQueryVariables = Exact<{
  organisationId: string;
  callerUserAccountId: string;
}>;

export type PendingInvitationsQuery = {
  pendingInvitations: Array<{
    id: string;
    organisationId: string;
    invitedByUserAccountId: string;
    inviteeIdentifierType: string;
    role: string;
    status: string;
    expiresAt: string;
    createdAt: string;
  }>;
};

export type RevokeInvitationMutationVariables = Exact<{
  input: RevokeInvitationInput;
}>;

export type RevokeInvitationMutation = {
  revokeInvitation: { isSuccess: boolean; errorCode: string | null; errorMessage: string | null };
};

export type CreateJobDraftMutationVariables = Exact<{
  input: CreateJobDraftInput;
}>;

export type CreateJobDraftMutation = {
  createJobDraft: {
    isSuccess: boolean;
    jobPostingId: string | null;
    title: string | null;
    status: string | null;
    organisationId: string | null;
    errorCode: string | null;
    errorMessage: string | null;
    errorField: string | null;
  };
};

export type UpdateJobDraftMutationVariables = Exact<{
  input: UpdateJobDraftInput;
}>;

export type UpdateJobDraftMutation = {
  updateJobDraft: {
    isSuccess: boolean;
    jobPostingId: string | null;
    title: string | null;
    status: string | null;
    organisationId: string | null;
    errorCode: string | null;
    errorMessage: string | null;
    errorField: string | null;
  };
};

export type SearchJobDraftRolesQueryVariables = Exact<{
  search: string;
}>;

export type SearchJobDraftRolesQuery = { roles: Array<{ id: number; canonicalName: string }> };

export type JobDraftRoleOptionsQueryVariables = Exact<{
  roleId: number;
}>;

export type JobDraftRoleOptionsQuery = {
  specialisations: Array<{ id: number; name: string }>;
  workContexts: Array<{ id: number; name: string }>;
};

export type JobDraftRoleSuggestionsQueryVariables = Exact<{
  roleId: number;
  specialisationId?: number | null | undefined;
  workContextId?: number | null | undefined;
}>;

export type JobDraftRoleSuggestionsQuery = {
  roleTemplateDefaultRequirements: {
    isSuccess: boolean;
    errorCode: string | null;
    defaultRequirements: Array<{
      requirementType: string;
      value: string;
      level: string;
      gate: string;
    }>;
  };
};

export type GetInterviewsQueryVariables = Exact<{
  organisationId: string;
  applicationId: string;
}>;

export type GetInterviewsQuery = {
  interviews: Array<{
    id: string;
    applicationId: string;
    organisationId: string;
    interviewType: string;
    scheduledStartAt: string;
    scheduledEndAt: string | null;
    timezone: string | null;
    locationText: string | null;
    status: string;
    outcome: string | null;
    notes: string | null;
    createdAt: string;
    updatedAt: string | null;
  }>;
};

export type JobOfferWorkspaceFieldsFragment = {
  id: string;
  status: string;
  offeredCompensationJson: string | null;
  proposedStartDate: string | null;
  expiresAt: string | null;
  sentAt: string | null;
  respondedAt: string | null;
  notes: string | null;
  createdAt: string;
};

export type GetJobOffersQueryVariables = Exact<{
  organisationId: string;
  applicationId: string;
}>;

export type GetJobOffersQuery = {
  jobOffers: Array<{
    id: string;
    status: string;
    offeredCompensationJson: string | null;
    proposedStartDate: string | null;
    expiresAt: string | null;
    sentAt: string | null;
    respondedAt: string | null;
    notes: string | null;
    createdAt: string;
  }>;
};

export type CreateJobOfferMutationVariables = Exact<{
  input: CreateJobOfferInput;
}>;

export type CreateJobOfferMutation = {
  createJobOffer: {
    id: string;
    status: string;
    offeredCompensationJson: string | null;
    proposedStartDate: string | null;
    expiresAt: string | null;
    sentAt: string | null;
    respondedAt: string | null;
    notes: string | null;
    createdAt: string;
  };
};

export type SendJobOfferMutationVariables = Exact<{
  input: SendJobOfferInput;
}>;

export type SendJobOfferMutation = {
  sendJobOffer: {
    id: string;
    status: string;
    offeredCompensationJson: string | null;
    proposedStartDate: string | null;
    expiresAt: string | null;
    sentAt: string | null;
    respondedAt: string | null;
    notes: string | null;
    createdAt: string;
  };
};

export type WithdrawJobOfferMutationVariables = Exact<{
  input: WithdrawJobOfferInput;
}>;

export type WithdrawJobOfferMutation = {
  withdrawJobOffer: {
    id: string;
    status: string;
    offeredCompensationJson: string | null;
    proposedStartDate: string | null;
    expiresAt: string | null;
    sentAt: string | null;
    respondedAt: string | null;
    notes: string | null;
    createdAt: string;
  };
};

export type AcceptJobOfferMutationVariables = Exact<{
  input: AcceptJobOfferInput;
}>;

export type AcceptJobOfferMutation = {
  acceptJobOffer: {
    id: string;
    status: string;
    offeredCompensationJson: string | null;
    proposedStartDate: string | null;
    expiresAt: string | null;
    sentAt: string | null;
    respondedAt: string | null;
    notes: string | null;
    createdAt: string;
  };
};

export type ApplicantUnlockAccessQueryVariables = Exact<{
  jobPostingId: string;
  candidateProfileId: string;
}>;

export type ApplicantUnlockAccessQuery = {
  jobApplicantAccess: {
    displayName: string;
    alreadyUnlocked: boolean;
    freeLimit: number;
    freeUsed: number;
    freeRemaining: number;
  };
};

export type UnlockJobApplicantMutationVariables = Exact<{
  jobPostingId: string;
  candidateProfileId: string;
}>;

export type UnlockJobApplicantMutation = {
  unlockJobApplicant: {
    success: boolean;
    freeLimit: number;
    freeUsed: number;
    freeRemaining: number;
    paywallRequired: boolean;
    errorCode: string | null;
  };
};

export const JobOfferWorkspaceFieldsFragmentDoc = {
  kind: 'Document',
  definitions: [
    {
      kind: 'FragmentDefinition',
      name: { kind: 'Name', value: 'JobOfferWorkspaceFields' },
      typeCondition: { kind: 'NamedType', name: { kind: 'Name', value: 'JobOffer' } },
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          { kind: 'Field', name: { kind: 'Name', value: 'id' } },
          { kind: 'Field', name: { kind: 'Name', value: 'status' } },
          { kind: 'Field', name: { kind: 'Name', value: 'offeredCompensationJson' } },
          { kind: 'Field', name: { kind: 'Name', value: 'proposedStartDate' } },
          { kind: 'Field', name: { kind: 'Name', value: 'expiresAt' } },
          { kind: 'Field', name: { kind: 'Name', value: 'sentAt' } },
          { kind: 'Field', name: { kind: 'Name', value: 'respondedAt' } },
          { kind: 'Field', name: { kind: 'Name', value: 'notes' } },
          { kind: 'Field', name: { kind: 'Name', value: 'createdAt' } },
        ],
      },
    },
  ],
} as unknown as DocumentNode<JobOfferWorkspaceFieldsFragment, unknown>;
export const MyApplicationsDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'query',
      name: { kind: 'Name', value: 'MyApplications' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'skip' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'Int' } },
          },
        },
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'take' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'Int' } },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'myApplications' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'skip' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'skip' } },
              },
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'take' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'take' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                {
                  kind: 'Field',
                  name: { kind: 'Name', value: 'items' },
                  selectionSet: {
                    kind: 'SelectionSet',
                    selections: [
                      { kind: 'Field', name: { kind: 'Name', value: 'id' } },
                      { kind: 'Field', name: { kind: 'Name', value: 'jobPostingId' } },
                      { kind: 'Field', name: { kind: 'Name', value: 'jobTitle' } },
                      { kind: 'Field', name: { kind: 'Name', value: 'status' } },
                      { kind: 'Field', name: { kind: 'Name', value: 'appliedAt' } },
                      { kind: 'Field', name: { kind: 'Name', value: 'lastStatusAt' } },
                    ],
                  },
                },
                { kind: 'Field', name: { kind: 'Name', value: 'totalCount' } },
                { kind: 'Field', name: { kind: 'Name', value: 'skip' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<MyApplicationsQuery, MyApplicationsQueryVariables>;
export const ApplicationTimelineDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'query',
      name: { kind: 'Name', value: 'ApplicationTimeline' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'applicationId' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'UUID' } },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'applicationTimeline' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'applicationId' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'applicationId' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'found' } },
                { kind: 'Field', name: { kind: 'Name', value: 'applicationId' } },
                { kind: 'Field', name: { kind: 'Name', value: 'jobTitle' } },
                { kind: 'Field', name: { kind: 'Name', value: 'status' } },
                {
                  kind: 'Field',
                  name: { kind: 'Name', value: 'timeline' },
                  selectionSet: {
                    kind: 'SelectionSet',
                    selections: [
                      { kind: 'Field', name: { kind: 'Name', value: 'id' } },
                      { kind: 'Field', name: { kind: 'Name', value: 'eventType' } },
                      { kind: 'Field', name: { kind: 'Name', value: 'occurredAt' } },
                    ],
                  },
                },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<ApplicationTimelineQuery, ApplicationTimelineQueryVariables>;
export const GetVersionDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'query',
      name: { kind: 'Name', value: 'GetVersion' },
      selectionSet: {
        kind: 'SelectionSet',
        selections: [{ kind: 'Field', name: { kind: 'Name', value: 'version' } }],
      },
    },
  ],
} as unknown as DocumentNode<GetVersionQuery, GetVersionQueryVariables>;
export const JobFamiliesDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'query',
      name: { kind: 'Name', value: 'JobFamilies' },
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'jobFamilies' },
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'id' } },
                { kind: 'Field', name: { kind: 'Name', value: 'code' } },
                { kind: 'Field', name: { kind: 'Name', value: 'name' } },
                { kind: 'Field', name: { kind: 'Name', value: 'parentCode' } },
                { kind: 'Field', name: { kind: 'Name', value: 'parentName' } },
                { kind: 'Field', name: { kind: 'Name', value: 'taxonomyVersionId' } },
                { kind: 'Field', name: { kind: 'Name', value: 'taxonomyVersion' } },
                { kind: 'Field', name: { kind: 'Name', value: 'isActive' } },
                { kind: 'Field', name: { kind: 'Name', value: 'createdAt' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<JobFamiliesQuery, JobFamiliesQueryVariables>;
export const RolesDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'query',
      name: { kind: 'Name', value: 'Roles' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'jobFamilyId' } },
          type: { kind: 'NamedType', name: { kind: 'Name', value: 'Long' } },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'roles' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'jobFamilyId' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'jobFamilyId' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'id' } },
                { kind: 'Field', name: { kind: 'Name', value: 'canonicalName' } },
                { kind: 'Field', name: { kind: 'Name', value: 'slug' } },
                { kind: 'Field', name: { kind: 'Name', value: 'jobFamilyId' } },
                { kind: 'Field', name: { kind: 'Name', value: 'jobFamilyCode' } },
                { kind: 'Field', name: { kind: 'Name', value: 'jobFamilyName' } },
                { kind: 'Field', name: { kind: 'Name', value: 'taxonomyVersionId' } },
                { kind: 'Field', name: { kind: 'Name', value: 'taxonomyVersion' } },
                { kind: 'Field', name: { kind: 'Name', value: 'isActive' } },
                { kind: 'Field', name: { kind: 'Name', value: 'validFrom' } },
                { kind: 'Field', name: { kind: 'Name', value: 'validTo' } },
                { kind: 'Field', name: { kind: 'Name', value: 'createdAt' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<RolesQuery, RolesQueryVariables>;
export const SpecialisationsDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'query',
      name: { kind: 'Name', value: 'Specialisations' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'roleId' } },
          type: { kind: 'NamedType', name: { kind: 'Name', value: 'Long' } },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'specialisations' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'roleId' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'roleId' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'id' } },
                { kind: 'Field', name: { kind: 'Name', value: 'roleId' } },
                { kind: 'Field', name: { kind: 'Name', value: 'roleCanonicalName' } },
                { kind: 'Field', name: { kind: 'Name', value: 'roleSlug' } },
                { kind: 'Field', name: { kind: 'Name', value: 'name' } },
                { kind: 'Field', name: { kind: 'Name', value: 'code' } },
                { kind: 'Field', name: { kind: 'Name', value: 'parentCode' } },
                { kind: 'Field', name: { kind: 'Name', value: 'parentName' } },
                { kind: 'Field', name: { kind: 'Name', value: 'isActive' } },
                { kind: 'Field', name: { kind: 'Name', value: 'createdAt' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<SpecialisationsQuery, SpecialisationsQueryVariables>;
export const WorkContextsDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'query',
      name: { kind: 'Name', value: 'WorkContexts' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'roleId' } },
          type: { kind: 'NamedType', name: { kind: 'Name', value: 'Long' } },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'workContexts' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'roleId' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'roleId' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'id' } },
                { kind: 'Field', name: { kind: 'Name', value: 'roleId' } },
                { kind: 'Field', name: { kind: 'Name', value: 'roleCanonicalName' } },
                { kind: 'Field', name: { kind: 'Name', value: 'roleSlug' } },
                { kind: 'Field', name: { kind: 'Name', value: 'code' } },
                { kind: 'Field', name: { kind: 'Name', value: 'name' } },
                { kind: 'Field', name: { kind: 'Name', value: 'isActive' } },
                { kind: 'Field', name: { kind: 'Name', value: 'createdAt' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<WorkContextsQuery, WorkContextsQueryVariables>;
export const SkillsDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'query',
      name: { kind: 'Name', value: 'Skills' },
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'skills' },
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'id' } },
                { kind: 'Field', name: { kind: 'Name', value: 'code' } },
                { kind: 'Field', name: { kind: 'Name', value: 'name' } },
                { kind: 'Field', name: { kind: 'Name', value: 'description' } },
                { kind: 'Field', name: { kind: 'Name', value: 'parentCode' } },
                { kind: 'Field', name: { kind: 'Name', value: 'parentName' } },
                { kind: 'Field', name: { kind: 'Name', value: 'taxonomyVersionId' } },
                { kind: 'Field', name: { kind: 'Name', value: 'taxonomyVersion' } },
                { kind: 'Field', name: { kind: 'Name', value: 'isActive' } },
                { kind: 'Field', name: { kind: 'Name', value: 'createdAt' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<SkillsQuery, SkillsQueryVariables>;
export const TaxonomyVersionsDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'query',
      name: { kind: 'Name', value: 'TaxonomyVersions' },
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'taxonomyVersions' },
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'id' } },
                { kind: 'Field', name: { kind: 'Name', value: 'semanticVersion' } },
                { kind: 'Field', name: { kind: 'Name', value: 'status' } },
                { kind: 'Field', name: { kind: 'Name', value: 'releaseNotes' } },
                { kind: 'Field', name: { kind: 'Name', value: 'effectiveFrom' } },
                { kind: 'Field', name: { kind: 'Name', value: 'createdAt' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<TaxonomyVersionsQuery, TaxonomyVersionsQueryVariables>;
export const GeographiesDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'query',
      name: { kind: 'Name', value: 'Geographies' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'type' } },
          type: { kind: 'NamedType', name: { kind: 'Name', value: 'GeographyType' } },
        },
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'search' } },
          type: { kind: 'NamedType', name: { kind: 'Name', value: 'String' } },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'geographies' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'type' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'type' } },
              },
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'search' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'search' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'id' } },
                { kind: 'Field', name: { kind: 'Name', value: 'type' } },
                { kind: 'Field', name: { kind: 'Name', value: 'code' } },
                { kind: 'Field', name: { kind: 'Name', value: 'name' } },
                { kind: 'Field', name: { kind: 'Name', value: 'parentId' } },
                { kind: 'Field', name: { kind: 'Name', value: 'parentCode' } },
                { kind: 'Field', name: { kind: 'Name', value: 'parentName' } },
                { kind: 'Field', name: { kind: 'Name', value: 'latitude' } },
                { kind: 'Field', name: { kind: 'Name', value: 'longitude' } },
                { kind: 'Field', name: { kind: 'Name', value: 'createdAt' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<GeographiesQuery, GeographiesQueryVariables>;
export const GeographyHierarchyDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'query',
      name: { kind: 'Name', value: 'GeographyHierarchy' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'type' } },
          type: { kind: 'NamedType', name: { kind: 'Name', value: 'GeographyType' } },
        },
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'search' } },
          type: { kind: 'NamedType', name: { kind: 'Name', value: 'String' } },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'geographyHierarchy' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'type' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'type' } },
              },
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'search' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'search' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'id' } },
                { kind: 'Field', name: { kind: 'Name', value: 'type' } },
                { kind: 'Field', name: { kind: 'Name', value: 'code' } },
                { kind: 'Field', name: { kind: 'Name', value: 'name' } },
                { kind: 'Field', name: { kind: 'Name', value: 'parentId' } },
                { kind: 'Field', name: { kind: 'Name', value: 'parentCode' } },
                { kind: 'Field', name: { kind: 'Name', value: 'parentName' } },
                { kind: 'Field', name: { kind: 'Name', value: 'latitude' } },
                { kind: 'Field', name: { kind: 'Name', value: 'longitude' } },
                { kind: 'Field', name: { kind: 'Name', value: 'createdAt' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<GeographyHierarchyQuery, GeographyHierarchyQueryVariables>;
export const JobSeekerJobDetailDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'query',
      name: { kind: 'Name', value: 'JobSeekerJobDetail' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'id' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'UUID' } },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'jobDetail' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'id' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'id' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'id' } },
                { kind: 'Field', name: { kind: 'Name', value: 'jobPostingId' } },
                { kind: 'Field', name: { kind: 'Name', value: 'title' } },
                { kind: 'Field', name: { kind: 'Name', value: 'organisationName' } },
                { kind: 'Field', name: { kind: 'Name', value: 'description' } },
                { kind: 'Field', name: { kind: 'Name', value: 'roleName' } },
                { kind: 'Field', name: { kind: 'Name', value: 'primaryCity' } },
                { kind: 'Field', name: { kind: 'Name', value: 'primaryState' } },
                { kind: 'Field', name: { kind: 'Name', value: 'minSalary' } },
                { kind: 'Field', name: { kind: 'Name', value: 'maxSalary' } },
                { kind: 'Field', name: { kind: 'Name', value: 'currency' } },
                { kind: 'Field', name: { kind: 'Name', value: 'payFrequency' } },
                { kind: 'Field', name: { kind: 'Name', value: 'workMode' } },
                { kind: 'Field', name: { kind: 'Name', value: 'engagementMode' } },
                { kind: 'Field', name: { kind: 'Name', value: 'shiftType' } },
                { kind: 'Field', name: { kind: 'Name', value: 'workContext' } },
                { kind: 'Field', name: { kind: 'Name', value: 'minExperienceMonths' } },
                { kind: 'Field', name: { kind: 'Name', value: 'maxExperienceMonths' } },
                { kind: 'Field', name: { kind: 'Name', value: 'fresherFriendly' } },
                { kind: 'Field', name: { kind: 'Name', value: 'minEducationLevelCode' } },
                { kind: 'Field', name: { kind: 'Name', value: 'courseCode' } },
                { kind: 'Field', name: { kind: 'Name', value: 'vacancyCount' } },
                { kind: 'Field', name: { kind: 'Name', value: 'postedAt' } },
                { kind: 'Field', name: { kind: 'Name', value: 'expiresAt' } },
                { kind: 'Field', name: { kind: 'Name', value: 'hasBonus' } },
                { kind: 'Field', name: { kind: 'Name', value: 'hasIncentive' } },
                { kind: 'Field', name: { kind: 'Name', value: 'urgency' } },
                { kind: 'Field', name: { kind: 'Name', value: 'availableActions' } },
                {
                  kind: 'Field',
                  name: { kind: 'Name', value: 'match' },
                  selectionSet: {
                    kind: 'SelectionSet',
                    selections: [
                      { kind: 'Field', name: { kind: 'Name', value: 'status' } },
                      { kind: 'Field', name: { kind: 'Name', value: 'hardBlocks' } },
                      { kind: 'Field', name: { kind: 'Name', value: 'warnings' } },
                      { kind: 'Field', name: { kind: 'Name', value: 'missingFields' } },
                      { kind: 'Field', name: { kind: 'Name', value: 'reasons' } },
                    ],
                  },
                },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<JobSeekerJobDetailQuery, JobSeekerJobDetailQueryVariables>;
export const CandidateAccessStatusDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'query',
      name: { kind: 'Name', value: 'CandidateAccessStatus' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'organisationId' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'UUID' } },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            alias: { kind: 'Name', value: 'candidateAccessStatus' },
            name: { kind: 'Name', value: 'usage' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'organisationId' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'organisationId' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                {
                  kind: 'Field',
                  alias: { kind: 'Name', value: 'freeLimit' },
                  name: { kind: 'Name', value: 'freeCandidateUnlockLimit' },
                },
                {
                  kind: 'Field',
                  alias: { kind: 'Name', value: 'freeUsed' },
                  name: { kind: 'Name', value: 'freeCandidateUnlockUsed' },
                },
                {
                  kind: 'Field',
                  alias: { kind: 'Name', value: 'freeRemaining' },
                  name: { kind: 'Name', value: 'freeCandidateUnlockRemaining' },
                },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<CandidateAccessStatusQuery, CandidateAccessStatusQueryVariables>;
export const UnlockCandidateProfileDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'mutation',
      name: { kind: 'Name', value: 'UnlockCandidateProfile' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'input' } },
          type: {
            kind: 'NonNullType',
            type: {
              kind: 'NamedType',
              name: { kind: 'Name', value: 'UnlockCandidateProfileInput' },
            },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'unlockCandidateProfile' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'input' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'input' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'success' } },
                { kind: 'Field', name: { kind: 'Name', value: 'accessSource' } },
                { kind: 'Field', name: { kind: 'Name', value: 'freeLimit' } },
                { kind: 'Field', name: { kind: 'Name', value: 'freeUsed' } },
                { kind: 'Field', name: { kind: 'Name', value: 'freeRemaining' } },
                { kind: 'Field', name: { kind: 'Name', value: 'paywallRequired' } },
                { kind: 'Field', name: { kind: 'Name', value: 'errorCode' } },
                { kind: 'Field', name: { kind: 'Name', value: 'errorMessage' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<
  UnlockCandidateProfileMutation,
  UnlockCandidateProfileMutationVariables
>;
export const GetPlansDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'query',
      name: { kind: 'Name', value: 'GetPlans' },
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'getPlans' },
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'monthlyAmount' } },
                { kind: 'Field', name: { kind: 'Name', value: 'yearlyAmount' } },
                { kind: 'Field', name: { kind: 'Name', value: 'currency' } },
                { kind: 'Field', name: { kind: 'Name', value: 'freeTrialDays' } },
                { kind: 'Field', name: { kind: 'Name', value: 'id' } },
                { kind: 'Field', name: { kind: 'Name', value: 'code' } },
                { kind: 'Field', name: { kind: 'Name', value: 'name' } },
                { kind: 'Field', name: { kind: 'Name', value: 'description' } },
                { kind: 'Field', name: { kind: 'Name', value: 'isActive' } },
                { kind: 'Field', name: { kind: 'Name', value: 'createdAt' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<GetPlansQuery, GetPlansQueryVariables>;
export const GetSubscriptionDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'query',
      name: { kind: 'Name', value: 'GetSubscription' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'organisationId' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'UUID' } },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            alias: { kind: 'Name', value: 'getSubscription' },
            name: { kind: 'Name', value: 'subscription' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'organisationId' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'organisationId' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'id' } },
                { kind: 'Field', name: { kind: 'Name', value: 'planId' } },
                { kind: 'Field', name: { kind: 'Name', value: 'planCode' } },
                { kind: 'Field', name: { kind: 'Name', value: 'planName' } },
                { kind: 'Field', name: { kind: 'Name', value: 'status' } },
                { kind: 'Field', name: { kind: 'Name', value: 'currentPeriodStart' } },
                { kind: 'Field', name: { kind: 'Name', value: 'currentPeriodEnd' } },
                { kind: 'Field', name: { kind: 'Name', value: 'cancelAtPeriodEnd' } },
                { kind: 'Field', name: { kind: 'Name', value: 'createdAt' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<GetSubscriptionQuery, GetSubscriptionQueryVariables>;
export const GetUsageDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'query',
      name: { kind: 'Name', value: 'GetUsage' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'organisationId' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'UUID' } },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            alias: { kind: 'Name', value: 'getUsage' },
            name: { kind: 'Name', value: 'usage' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'organisationId' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'organisationId' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'freeCandidateUnlockLimit' } },
                { kind: 'Field', name: { kind: 'Name', value: 'freeCandidateUnlockUsed' } },
                { kind: 'Field', name: { kind: 'Name', value: 'freeCandidateUnlockRemaining' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<GetUsageQuery, GetUsageQueryVariables>;
export const CreateCheckoutSessionDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'mutation',
      name: { kind: 'Name', value: 'CreateCheckoutSession' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'input' } },
          type: {
            kind: 'NonNullType',
            type: {
              kind: 'NamedType',
              name: { kind: 'Name', value: 'CreateCheckoutSessionInputTypeInput' },
            },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'createCheckoutSession' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'input' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'input' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'checkoutUrl' } },
                { kind: 'Field', name: { kind: 'Name', value: 'sessionId' } },
                { kind: 'Field', name: { kind: 'Name', value: 'providerSessionId' } },
                { kind: 'Field', name: { kind: 'Name', value: 'success' } },
                { kind: 'Field', name: { kind: 'Name', value: 'errorCode' } },
                { kind: 'Field', name: { kind: 'Name', value: 'errorMessage' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<CreateCheckoutSessionMutation, CreateCheckoutSessionMutationVariables>;
export const ChangePlanDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'mutation',
      name: { kind: 'Name', value: 'ChangePlan' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'input' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'ChangePlanInputTypeInput' } },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'changePlan' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'input' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'input' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'id' } },
                { kind: 'Field', name: { kind: 'Name', value: 'planId' } },
                { kind: 'Field', name: { kind: 'Name', value: 'planCode' } },
                { kind: 'Field', name: { kind: 'Name', value: 'planName' } },
                { kind: 'Field', name: { kind: 'Name', value: 'status' } },
                { kind: 'Field', name: { kind: 'Name', value: 'currentPeriodStart' } },
                { kind: 'Field', name: { kind: 'Name', value: 'currentPeriodEnd' } },
                { kind: 'Field', name: { kind: 'Name', value: 'cancelAtPeriodEnd' } },
                { kind: 'Field', name: { kind: 'Name', value: 'createdAt' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<ChangePlanMutation, ChangePlanMutationVariables>;
export const CancelSubscriptionDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'mutation',
      name: { kind: 'Name', value: 'CancelSubscription' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'organisationId' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'UUID' } },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'cancelSubscription' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'organisationId' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'organisationId' } },
              },
            ],
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<CancelSubscriptionMutation, CancelSubscriptionMutationVariables>;
export const MyOrganisationsDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'query',
      name: { kind: 'Name', value: 'MyOrganisations' },
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'myOrganisations' },
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'id' } },
                { kind: 'Field', name: { kind: 'Name', value: 'legalName' } },
                { kind: 'Field', name: { kind: 'Name', value: 'tradeName' } },
                { kind: 'Field', name: { kind: 'Name', value: 'sector' } },
                { kind: 'Field', name: { kind: 'Name', value: 'employeeBand' } },
                { kind: 'Field', name: { kind: 'Name', value: 'organisationType' } },
                { kind: 'Field', name: { kind: 'Name', value: 'nic2025Code' } },
                { kind: 'Field', name: { kind: 'Name', value: 'verificationStatus' } },
                { kind: 'Field', name: { kind: 'Name', value: 'createdAt' } },
                { kind: 'Field', name: { kind: 'Name', value: 'role' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<MyOrganisationsQuery, MyOrganisationsQueryVariables>;
export const CreateOrganisationDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'mutation',
      name: { kind: 'Name', value: 'CreateOrganisation' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'input' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'CreateOrganisationInput' } },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'createOrganisation' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'input' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'input' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'isActive' } },
                { kind: 'Field', name: { kind: 'Name', value: 'organisationId' } },
                { kind: 'Field', name: { kind: 'Name', value: 'legalName' } },
                { kind: 'Field', name: { kind: 'Name', value: 'tradeName' } },
                { kind: 'Field', name: { kind: 'Name', value: 'sector' } },
                { kind: 'Field', name: { kind: 'Name', value: 'employeeBand' } },
                { kind: 'Field', name: { kind: 'Name', value: 'role' } },
                { kind: 'Field', name: { kind: 'Name', value: 'createdAt' } },
                { kind: 'Field', name: { kind: 'Name', value: 'errorCode' } },
                { kind: 'Field', name: { kind: 'Name', value: 'errorMessage' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<CreateOrganisationMutation, CreateOrganisationMutationVariables>;
export const InviteMemberDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'mutation',
      name: { kind: 'Name', value: 'InviteMember' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'input' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'InviteMemberInput' } },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'inviteMember' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'input' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'input' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'isSuccess' } },
                { kind: 'Field', name: { kind: 'Name', value: 'invitationId' } },
                { kind: 'Field', name: { kind: 'Name', value: 'errorCode' } },
                { kind: 'Field', name: { kind: 'Name', value: 'errorMessage' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<InviteMemberMutation, InviteMemberMutationVariables>;
export const PendingInvitationsDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'query',
      name: { kind: 'Name', value: 'PendingInvitations' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'organisationId' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'UUID' } },
          },
        },
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'callerUserAccountId' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'UUID' } },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'pendingInvitations' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'organisationId' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'organisationId' } },
              },
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'callerUserAccountId' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'callerUserAccountId' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'id' } },
                { kind: 'Field', name: { kind: 'Name', value: 'organisationId' } },
                { kind: 'Field', name: { kind: 'Name', value: 'invitedByUserAccountId' } },
                { kind: 'Field', name: { kind: 'Name', value: 'inviteeIdentifierType' } },
                { kind: 'Field', name: { kind: 'Name', value: 'role' } },
                { kind: 'Field', name: { kind: 'Name', value: 'status' } },
                { kind: 'Field', name: { kind: 'Name', value: 'expiresAt' } },
                { kind: 'Field', name: { kind: 'Name', value: 'createdAt' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<PendingInvitationsQuery, PendingInvitationsQueryVariables>;
export const RevokeInvitationDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'mutation',
      name: { kind: 'Name', value: 'RevokeInvitation' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'input' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'RevokeInvitationInput' } },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'revokeInvitation' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'input' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'input' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'isSuccess' } },
                { kind: 'Field', name: { kind: 'Name', value: 'errorCode' } },
                { kind: 'Field', name: { kind: 'Name', value: 'errorMessage' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<RevokeInvitationMutation, RevokeInvitationMutationVariables>;
export const CreateJobDraftDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'mutation',
      name: { kind: 'Name', value: 'CreateJobDraft' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'input' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'CreateJobDraftInput' } },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'createJobDraft' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'input' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'input' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'isSuccess' } },
                { kind: 'Field', name: { kind: 'Name', value: 'jobPostingId' } },
                { kind: 'Field', name: { kind: 'Name', value: 'title' } },
                { kind: 'Field', name: { kind: 'Name', value: 'status' } },
                { kind: 'Field', name: { kind: 'Name', value: 'organisationId' } },
                { kind: 'Field', name: { kind: 'Name', value: 'errorCode' } },
                { kind: 'Field', name: { kind: 'Name', value: 'errorMessage' } },
                { kind: 'Field', name: { kind: 'Name', value: 'errorField' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<CreateJobDraftMutation, CreateJobDraftMutationVariables>;
export const UpdateJobDraftDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'mutation',
      name: { kind: 'Name', value: 'UpdateJobDraft' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'input' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'UpdateJobDraftInput' } },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'updateJobDraft' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'input' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'input' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'isSuccess' } },
                { kind: 'Field', name: { kind: 'Name', value: 'jobPostingId' } },
                { kind: 'Field', name: { kind: 'Name', value: 'title' } },
                { kind: 'Field', name: { kind: 'Name', value: 'status' } },
                { kind: 'Field', name: { kind: 'Name', value: 'organisationId' } },
                { kind: 'Field', name: { kind: 'Name', value: 'errorCode' } },
                { kind: 'Field', name: { kind: 'Name', value: 'errorMessage' } },
                { kind: 'Field', name: { kind: 'Name', value: 'errorField' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<UpdateJobDraftMutation, UpdateJobDraftMutationVariables>;
export const SearchJobDraftRolesDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'query',
      name: { kind: 'Name', value: 'SearchJobDraftRoles' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'search' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'String' } },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'roles' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'search' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'search' } },
              },
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'isActive' },
                value: { kind: 'BooleanValue', value: true },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'id' } },
                { kind: 'Field', name: { kind: 'Name', value: 'canonicalName' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<SearchJobDraftRolesQuery, SearchJobDraftRolesQueryVariables>;
export const JobDraftRoleOptionsDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'query',
      name: { kind: 'Name', value: 'JobDraftRoleOptions' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'roleId' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'Long' } },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'specialisations' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'roleId' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'roleId' } },
              },
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'isActive' },
                value: { kind: 'BooleanValue', value: true },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'id' } },
                { kind: 'Field', name: { kind: 'Name', value: 'name' } },
              ],
            },
          },
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'workContexts' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'roleId' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'roleId' } },
              },
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'isActive' },
                value: { kind: 'BooleanValue', value: true },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'id' } },
                { kind: 'Field', name: { kind: 'Name', value: 'name' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<JobDraftRoleOptionsQuery, JobDraftRoleOptionsQueryVariables>;
export const JobDraftRoleSuggestionsDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'query',
      name: { kind: 'Name', value: 'JobDraftRoleSuggestions' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'roleId' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'Long' } },
          },
        },
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'specialisationId' } },
          type: { kind: 'NamedType', name: { kind: 'Name', value: 'Long' } },
        },
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'workContextId' } },
          type: { kind: 'NamedType', name: { kind: 'Name', value: 'Long' } },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'roleTemplateDefaultRequirements' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'roleId' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'roleId' } },
              },
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'specialisationId' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'specialisationId' } },
              },
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'workContextId' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'workContextId' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'isSuccess' } },
                { kind: 'Field', name: { kind: 'Name', value: 'errorCode' } },
                {
                  kind: 'Field',
                  name: { kind: 'Name', value: 'defaultRequirements' },
                  selectionSet: {
                    kind: 'SelectionSet',
                    selections: [
                      { kind: 'Field', name: { kind: 'Name', value: 'requirementType' } },
                      { kind: 'Field', name: { kind: 'Name', value: 'value' } },
                      { kind: 'Field', name: { kind: 'Name', value: 'level' } },
                      { kind: 'Field', name: { kind: 'Name', value: 'gate' } },
                    ],
                  },
                },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<JobDraftRoleSuggestionsQuery, JobDraftRoleSuggestionsQueryVariables>;
export const GetInterviewsDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'query',
      name: { kind: 'Name', value: 'GetInterviews' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'organisationId' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'UUID' } },
          },
        },
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'applicationId' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'UUID' } },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'interviews' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'organisationId' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'organisationId' } },
              },
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'applicationId' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'applicationId' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'id' } },
                { kind: 'Field', name: { kind: 'Name', value: 'applicationId' } },
                { kind: 'Field', name: { kind: 'Name', value: 'organisationId' } },
                { kind: 'Field', name: { kind: 'Name', value: 'interviewType' } },
                { kind: 'Field', name: { kind: 'Name', value: 'scheduledStartAt' } },
                { kind: 'Field', name: { kind: 'Name', value: 'scheduledEndAt' } },
                { kind: 'Field', name: { kind: 'Name', value: 'timezone' } },
                { kind: 'Field', name: { kind: 'Name', value: 'locationText' } },
                { kind: 'Field', name: { kind: 'Name', value: 'status' } },
                { kind: 'Field', name: { kind: 'Name', value: 'outcome' } },
                { kind: 'Field', name: { kind: 'Name', value: 'notes' } },
                { kind: 'Field', name: { kind: 'Name', value: 'createdAt' } },
                { kind: 'Field', name: { kind: 'Name', value: 'updatedAt' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<GetInterviewsQuery, GetInterviewsQueryVariables>;
export const GetJobOffersDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'query',
      name: { kind: 'Name', value: 'GetJobOffers' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'organisationId' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'UUID' } },
          },
        },
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'applicationId' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'UUID' } },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'jobOffers' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'organisationId' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'organisationId' } },
              },
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'applicationId' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'applicationId' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                {
                  kind: 'FragmentSpread',
                  name: { kind: 'Name', value: 'JobOfferWorkspaceFields' },
                },
              ],
            },
          },
        ],
      },
    },
    {
      kind: 'FragmentDefinition',
      name: { kind: 'Name', value: 'JobOfferWorkspaceFields' },
      typeCondition: { kind: 'NamedType', name: { kind: 'Name', value: 'JobOffer' } },
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          { kind: 'Field', name: { kind: 'Name', value: 'id' } },
          { kind: 'Field', name: { kind: 'Name', value: 'status' } },
          { kind: 'Field', name: { kind: 'Name', value: 'offeredCompensationJson' } },
          { kind: 'Field', name: { kind: 'Name', value: 'proposedStartDate' } },
          { kind: 'Field', name: { kind: 'Name', value: 'expiresAt' } },
          { kind: 'Field', name: { kind: 'Name', value: 'sentAt' } },
          { kind: 'Field', name: { kind: 'Name', value: 'respondedAt' } },
          { kind: 'Field', name: { kind: 'Name', value: 'notes' } },
          { kind: 'Field', name: { kind: 'Name', value: 'createdAt' } },
        ],
      },
    },
  ],
} as unknown as DocumentNode<GetJobOffersQuery, GetJobOffersQueryVariables>;
export const CreateJobOfferDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'mutation',
      name: { kind: 'Name', value: 'CreateJobOffer' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'input' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'CreateJobOfferInput' } },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'createJobOffer' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'input' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'input' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                {
                  kind: 'FragmentSpread',
                  name: { kind: 'Name', value: 'JobOfferWorkspaceFields' },
                },
              ],
            },
          },
        ],
      },
    },
    {
      kind: 'FragmentDefinition',
      name: { kind: 'Name', value: 'JobOfferWorkspaceFields' },
      typeCondition: { kind: 'NamedType', name: { kind: 'Name', value: 'JobOffer' } },
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          { kind: 'Field', name: { kind: 'Name', value: 'id' } },
          { kind: 'Field', name: { kind: 'Name', value: 'status' } },
          { kind: 'Field', name: { kind: 'Name', value: 'offeredCompensationJson' } },
          { kind: 'Field', name: { kind: 'Name', value: 'proposedStartDate' } },
          { kind: 'Field', name: { kind: 'Name', value: 'expiresAt' } },
          { kind: 'Field', name: { kind: 'Name', value: 'sentAt' } },
          { kind: 'Field', name: { kind: 'Name', value: 'respondedAt' } },
          { kind: 'Field', name: { kind: 'Name', value: 'notes' } },
          { kind: 'Field', name: { kind: 'Name', value: 'createdAt' } },
        ],
      },
    },
  ],
} as unknown as DocumentNode<CreateJobOfferMutation, CreateJobOfferMutationVariables>;
export const SendJobOfferDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'mutation',
      name: { kind: 'Name', value: 'SendJobOffer' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'input' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'SendJobOfferInput' } },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'sendJobOffer' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'input' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'input' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                {
                  kind: 'FragmentSpread',
                  name: { kind: 'Name', value: 'JobOfferWorkspaceFields' },
                },
              ],
            },
          },
        ],
      },
    },
    {
      kind: 'FragmentDefinition',
      name: { kind: 'Name', value: 'JobOfferWorkspaceFields' },
      typeCondition: { kind: 'NamedType', name: { kind: 'Name', value: 'JobOffer' } },
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          { kind: 'Field', name: { kind: 'Name', value: 'id' } },
          { kind: 'Field', name: { kind: 'Name', value: 'status' } },
          { kind: 'Field', name: { kind: 'Name', value: 'offeredCompensationJson' } },
          { kind: 'Field', name: { kind: 'Name', value: 'proposedStartDate' } },
          { kind: 'Field', name: { kind: 'Name', value: 'expiresAt' } },
          { kind: 'Field', name: { kind: 'Name', value: 'sentAt' } },
          { kind: 'Field', name: { kind: 'Name', value: 'respondedAt' } },
          { kind: 'Field', name: { kind: 'Name', value: 'notes' } },
          { kind: 'Field', name: { kind: 'Name', value: 'createdAt' } },
        ],
      },
    },
  ],
} as unknown as DocumentNode<SendJobOfferMutation, SendJobOfferMutationVariables>;
export const WithdrawJobOfferDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'mutation',
      name: { kind: 'Name', value: 'WithdrawJobOffer' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'input' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'WithdrawJobOfferInput' } },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'withdrawJobOffer' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'input' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'input' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                {
                  kind: 'FragmentSpread',
                  name: { kind: 'Name', value: 'JobOfferWorkspaceFields' },
                },
              ],
            },
          },
        ],
      },
    },
    {
      kind: 'FragmentDefinition',
      name: { kind: 'Name', value: 'JobOfferWorkspaceFields' },
      typeCondition: { kind: 'NamedType', name: { kind: 'Name', value: 'JobOffer' } },
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          { kind: 'Field', name: { kind: 'Name', value: 'id' } },
          { kind: 'Field', name: { kind: 'Name', value: 'status' } },
          { kind: 'Field', name: { kind: 'Name', value: 'offeredCompensationJson' } },
          { kind: 'Field', name: { kind: 'Name', value: 'proposedStartDate' } },
          { kind: 'Field', name: { kind: 'Name', value: 'expiresAt' } },
          { kind: 'Field', name: { kind: 'Name', value: 'sentAt' } },
          { kind: 'Field', name: { kind: 'Name', value: 'respondedAt' } },
          { kind: 'Field', name: { kind: 'Name', value: 'notes' } },
          { kind: 'Field', name: { kind: 'Name', value: 'createdAt' } },
        ],
      },
    },
  ],
} as unknown as DocumentNode<WithdrawJobOfferMutation, WithdrawJobOfferMutationVariables>;
export const AcceptJobOfferDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'mutation',
      name: { kind: 'Name', value: 'AcceptJobOffer' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'input' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'AcceptJobOfferInput' } },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'acceptJobOffer' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'input' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'input' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                {
                  kind: 'FragmentSpread',
                  name: { kind: 'Name', value: 'JobOfferWorkspaceFields' },
                },
              ],
            },
          },
        ],
      },
    },
    {
      kind: 'FragmentDefinition',
      name: { kind: 'Name', value: 'JobOfferWorkspaceFields' },
      typeCondition: { kind: 'NamedType', name: { kind: 'Name', value: 'JobOffer' } },
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          { kind: 'Field', name: { kind: 'Name', value: 'id' } },
          { kind: 'Field', name: { kind: 'Name', value: 'status' } },
          { kind: 'Field', name: { kind: 'Name', value: 'offeredCompensationJson' } },
          { kind: 'Field', name: { kind: 'Name', value: 'proposedStartDate' } },
          { kind: 'Field', name: { kind: 'Name', value: 'expiresAt' } },
          { kind: 'Field', name: { kind: 'Name', value: 'sentAt' } },
          { kind: 'Field', name: { kind: 'Name', value: 'respondedAt' } },
          { kind: 'Field', name: { kind: 'Name', value: 'notes' } },
          { kind: 'Field', name: { kind: 'Name', value: 'createdAt' } },
        ],
      },
    },
  ],
} as unknown as DocumentNode<AcceptJobOfferMutation, AcceptJobOfferMutationVariables>;
export const ApplicantUnlockAccessDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'query',
      name: { kind: 'Name', value: 'ApplicantUnlockAccess' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'jobPostingId' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'UUID' } },
          },
        },
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'candidateProfileId' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'UUID' } },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'jobApplicantAccess' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'jobPostingId' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'jobPostingId' } },
              },
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'candidateProfileId' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'candidateProfileId' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'displayName' } },
                { kind: 'Field', name: { kind: 'Name', value: 'alreadyUnlocked' } },
                { kind: 'Field', name: { kind: 'Name', value: 'freeLimit' } },
                { kind: 'Field', name: { kind: 'Name', value: 'freeUsed' } },
                { kind: 'Field', name: { kind: 'Name', value: 'freeRemaining' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<ApplicantUnlockAccessQuery, ApplicantUnlockAccessQueryVariables>;
export const UnlockJobApplicantDocument = {
  kind: 'Document',
  definitions: [
    {
      kind: 'OperationDefinition',
      operation: 'mutation',
      name: { kind: 'Name', value: 'UnlockJobApplicant' },
      variableDefinitions: [
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'jobPostingId' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'UUID' } },
          },
        },
        {
          kind: 'VariableDefinition',
          variable: { kind: 'Variable', name: { kind: 'Name', value: 'candidateProfileId' } },
          type: {
            kind: 'NonNullType',
            type: { kind: 'NamedType', name: { kind: 'Name', value: 'UUID' } },
          },
        },
      ],
      selectionSet: {
        kind: 'SelectionSet',
        selections: [
          {
            kind: 'Field',
            name: { kind: 'Name', value: 'unlockJobApplicant' },
            arguments: [
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'jobPostingId' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'jobPostingId' } },
              },
              {
                kind: 'Argument',
                name: { kind: 'Name', value: 'candidateProfileId' },
                value: { kind: 'Variable', name: { kind: 'Name', value: 'candidateProfileId' } },
              },
            ],
            selectionSet: {
              kind: 'SelectionSet',
              selections: [
                { kind: 'Field', name: { kind: 'Name', value: 'success' } },
                { kind: 'Field', name: { kind: 'Name', value: 'freeLimit' } },
                { kind: 'Field', name: { kind: 'Name', value: 'freeUsed' } },
                { kind: 'Field', name: { kind: 'Name', value: 'freeRemaining' } },
                { kind: 'Field', name: { kind: 'Name', value: 'paywallRequired' } },
                { kind: 'Field', name: { kind: 'Name', value: 'errorCode' } },
              ],
            },
          },
        ],
      },
    },
  ],
} as unknown as DocumentNode<UnlockJobApplicantMutation, UnlockJobApplicantMutationVariables>;
