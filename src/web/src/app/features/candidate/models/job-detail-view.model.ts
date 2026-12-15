export interface CandidateJobMatchModel {
  status: string;
  score?: number | null;
  hardBlocks?: string[];
  warnings?: string[];
  missingFields?: string[];
  reasons?: string[];
  promotionApplied?: boolean;
}

export interface JobDetailViewModel {
  id: string;
  title: string;
  organisationName: string;
  descriptionSnippet?: string | null;
  workContext?: string | null;
  workMode: string;
  engagementMode: string;
  shiftType?: string | null;
  minExperienceMonths?: number | null;
  maxExperienceMonths?: number | null;
  fresherFriendly: boolean;
  minSalary?: number | null;
  maxSalary?: number | null;
  currency: string;
  primaryCity?: string | null;
  primaryState?: string | null;
  urgency: string;
  hasImmediateCall: boolean;
  hasWhatsAppContact: boolean;
  match?: CandidateJobMatchModel | null;
  isSaved: boolean;
  availableActions: string[];
  publicShareUrl: string;
  contactAction: {
    availableNow: boolean;
    nextAvailableReason: string;
  } | null;
}
