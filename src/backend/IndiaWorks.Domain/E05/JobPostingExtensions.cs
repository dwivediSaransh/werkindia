using System;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Domain.E05;

public static class JobPostingExtensions
{
    public static void AddSkillRequirement(this JobPosting jobPosting, Guid skillId, string name, RequirementLevel level)
    {
        // Convert Guid to long by using first 8 bytes
        long skillIdAsLong = BitConverter.ToInt64(skillId.ToByteArray(), 0);
        var requirement = JobSkillRequirement.Create(
            jobPostingId: jobPosting.Id,
            skillId: skillIdAsLong,
            level: level,
            applicationGate: ApplicationGate.Warn); // Default to Warn as in tests
        
        jobPosting.JobSkillRequirements.Add(requirement);
    }

    public static void AddLanguageRequirement(this JobPosting jobPosting, string languageCode, string name, string fluency, RequirementLevel level)
    {
        var requirement = JobLanguageRequirement.Create(
            jobPostingId: jobPosting.Id,
            languageCode: languageCode,
            level: level,
            applicationGate: ApplicationGate.Warn); // Default to Warn as in tests
        
        jobPosting.JobLanguageRequirements.Add(requirement);
    }

    public static void AddCredentialRequirement(this JobPosting jobPosting, Guid credentialTypeId, string name, RequirementLevel level)
    {
        // Convert Guid to long by using first 8 bytes
        long credentialTypeIdAsLong = BitConverter.ToInt64(credentialTypeId.ToByteArray(), 0);
        var requirement = JobCredentialRequirement.Create(
            jobPostingId: jobPosting.Id,
            credentialTypeId: credentialTypeIdAsLong,
            level: level,
            applicationGate: ApplicationGate.Warn); // Default to Warn as in tests
        
        jobPosting.JobCredentialRequirements.Add(requirement);
    }

    public static void AddAssetRequirement(this JobPosting jobPosting, Guid assetTypeId, string name, RequirementLevel level)
    {
        // Convert Guid to long by using first 8 bytes
        long assetTypeIdAsLong = BitConverter.ToInt64(assetTypeId.ToByteArray(), 0);
        var requirement = JobAssetRequirement.Create(
            jobPostingId: jobPosting.Id,
            assetTypeId: assetTypeIdAsLong,
            level: level,
            applicationGate: ApplicationGate.Warn); // Default to Warn as in tests
        
        jobPosting.JobAssetRequirements.Add(requirement);
    }

    public static void AddBenefit(this JobPosting jobPosting, Guid benefitTypeId, string? details = null)
    {
        var benefit = JobBenefit.Create(
            jobPostingId: jobPosting.Id,
            benefitTypeId: benefitTypeId,
            details: details);
        
        jobPosting.JobBenefits.Add(benefit);
    }
}