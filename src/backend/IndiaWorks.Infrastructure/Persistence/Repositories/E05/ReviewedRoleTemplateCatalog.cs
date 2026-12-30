using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E08;
using Microsoft.Extensions.Configuration;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E05;

/// <summary>Reads optional role suggestions from the operator-reviewed taxonomy catalogue.</summary>
public sealed class ReviewedRoleTemplateCatalog(IConfiguration configuration)
{
    private readonly IReadOnlyDictionary<TemplateKey, IReadOnlyList<RoleTemplateDefaultRequirementItem>> templates =
        configuration.GetSection("IndiaWorks:RoleTemplates").GetChildren()
            .Select(ReadTemplate)
            .OfType<Template>()
            .GroupBy(template => template.Key)
            .Where(group => group.Count() == 1)
            .ToDictionary(group => group.Key, group => group.Single().Requirements);

    public IReadOnlyList<RoleTemplateDefaultRequirementItem>? Find(
        string taxonomyVersion, string roleSlug, string? specialisationCode, string? workContextCode) =>
        templates.GetValueOrDefault(Key(taxonomyVersion, roleSlug, specialisationCode, workContextCode));

    private static Template? ReadTemplate(IConfigurationSection section)
    {
        var version = section["TaxonomyVersion"];
        var role = section["RoleSlug"];
        if (string.IsNullOrWhiteSpace(version) || string.IsNullOrWhiteSpace(role) ||
            string.IsNullOrWhiteSpace(section["ReviewReference"]))
            return null;

        var key = Key(version, role, section["SpecialisationCode"], section["WorkContextCode"]);
        var requirements = section.GetSection("Requirements").GetChildren().Select(ReadRequirement).ToArray();
        return new Template(key,
            requirements.Length > 0 && requirements.All(item => item is not null)
                ? requirements.OfType<RoleTemplateDefaultRequirementItem>().ToArray()
                : Array.Empty<RoleTemplateDefaultRequirementItem>());
    }

    private static RoleTemplateDefaultRequirementItem? ReadRequirement(IConfigurationSection item)
    {
        var type = item["Type"];
        var value = item["Value"];
        if (!Enum.TryParse<ApplicationRequirementType>(type, ignoreCase: true, out var requirementType) ||
            !Enum.IsDefined(requirementType) || string.IsNullOrWhiteSpace(value))
            return null;

        var question = item["Question"];
        return new RoleTemplateDefaultRequirementItem(
            requirementType.ToString(), value.Trim(), RequirementLevel.Optional, ApplicationGate.None,
            string.IsNullOrWhiteSpace(question) ? null : question.Trim());
    }

    private static TemplateKey Key(string version, string role, string? specialisation, string? context) =>
        new(version.Trim(), role.Trim().ToLowerInvariant(), NormaliseCode(specialisation), NormaliseCode(context));

    private static string? NormaliseCode(string? code) =>
        string.IsNullOrWhiteSpace(code) ? null : code.Trim().ToUpperInvariant();

    private sealed record TemplateKey(string Version, string Role, string? Specialisation, string? Context);
    private sealed record Template(TemplateKey Key, IReadOnlyList<RoleTemplateDefaultRequirementItem> Requirements);
}
