export interface JobSearchFacetsPayload {
  roleIds: Record<string, number>;
  specialisationIds: Record<string, number>;
  workModes: Record<string, number>;
  engagementModes: Record<string, number>;
  educationLevelCounts: Record<string, number>;
  experienceBucketCounts: Record<string, number>;
  courseCodeCounts: Record<string, number>;
}
