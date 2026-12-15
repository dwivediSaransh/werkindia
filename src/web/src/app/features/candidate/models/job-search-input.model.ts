export interface JobSearchInput {
  text?: string;
  roleIds?: string[];
  specialisationIds?: string[];
  workModes?: string[];
  engagementModes?: string[];
  educationLevelIds?: string[];
  experienceBucketIds?: string[];
  courseCodeIds?: string[];
  location?: string;
  radius?: number;
  salaryMin?: number;
  salaryMax?: number;
  shift?: string[];
  postedWithin?: string;
  urgency?: string;
  verifiedEmployer?: boolean;
  directEmployer?: boolean;
  sortBy?: string;
  page?: number;
  pageSize?: number;
  skillIds?: string[];
  languageIds?: string[];
  credentialIds?: string[];
  assetIds?: string[];
  benefitIds?: string[];
}
