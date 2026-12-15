using System.Text.RegularExpressions;
using IndiaWorks.Application.Features.E13.Create;
namespace IndiaWorks.Infrastructure.Persistence.Models;
/// <summary>Append-only operational evidence. Provider payloads and exception messages are excluded.</summary>
public sealed class AdminAuditEntry
{
    public Guid Id { get; private set; }
    public DateTime OccurredAt { get; private set; }
    public string Action { get; private set; } = "";
    public Guid ActorUserAccountId { get; private set; }
    public Guid? OrganisationId { get; private set; }
    public string Reason { get; private set; } = "";
    public string CorrelationId { get; private set; } = "";
    public string Outcome { get; private set; } = "";
    public string? ErrorCode { get; private set; }
    private AdminAuditEntry() { }
    public static AdminAuditEntry From(AdminAuditRecord record) => new()
    {
        Id = record.Id, OccurredAt = record.OccurredAt, Action = Clean(record.Action, 150),
        ActorUserAccountId = record.ActorUserAccountId, OrganisationId = record.OrganisationId,
        Reason = Clean(record.Reason ?? "UNSPECIFIED", 1000), CorrelationId = Clean(record.CorrelationId ?? record.Id.ToString("N"), 200),
        Outcome = Clean(record.Outcome, 30), ErrorCode = record.ErrorCode is null ? null : Clean(record.ErrorCode, 100)
    };
    private static string Clean(string value, int max)
    {
        var text = new string(value.Where(c => !char.IsControl(c)).Take(max).ToArray());
        text = Regex.Replace(text, @"[\w.+-]+@[\w.-]+\.[A-Za-z]{2,}", "[redacted-email]");
        text = Regex.Replace(text, @"(?<!\w)\+?\d[\d ()-]{8,}\d(?!\w)", "[redacted-number]");
        return Regex.Replace(text, @"\b[A-Za-z]{5}\d{4}[A-Za-z]\b", "[redacted-identifier]");
    }
}
