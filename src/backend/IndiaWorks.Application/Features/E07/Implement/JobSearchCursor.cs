using System;
using System.Text;

namespace IndiaWorks.Application.Features.E07.Implement;

/// <summary>
/// Opaque cursor representation for deterministic keyset pagination.
/// Encodes the sort field value and primary key tie-breaker.
/// Supports both canonical 2-part (sortVal|id) and structured 4-part (v1|sort|sortVal|id) formats.
/// </summary>
public sealed record JobSearchCursor(
    JobSort Sort,
    string? PrimarySortValue,
    Guid Id
)
{
    public string Encode()
    {
        var raw = $"v1|{Sort}|{PrimarySortValue ?? string.Empty}|{Id:D}";
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(raw));
    }

    public static bool TryDecode(
        string? cursorString,
        JobSort? expectedSort,
        out JobSearchCursor? cursor,
        out string? error)
    {
        cursor = null;
        error = null;

        if (string.IsNullOrWhiteSpace(cursorString))
        {
            error = "Cursor cannot be empty.";
            return false;
        }

        try
        {
            var bytes = Convert.FromBase64String(cursorString);
            var decoded = Encoding.UTF8.GetString(bytes);
            var parts = decoded.Split('|');

            if (parts.Length == 2)
            {
                if (!Guid.TryParse(parts[1], out var id))
                {
                    error = "Cursor identifier is invalid.";
                    return false;
                }

                var primarySortValue = string.IsNullOrEmpty(parts[0]) ? null : parts[0];
                cursor = new JobSearchCursor(expectedSort ?? JobSort.Relevance, primarySortValue, id);
                return true;
            }

            if (parts.Length == 4 && parts[0] == "v1")
            {
                if (!Enum.TryParse<JobSort>(parts[1], true, out var sort))
                {
                    error = "Cursor sort mode is unrecognized.";
                    return false;
                }

                if (expectedSort.HasValue && sort != expectedSort.Value)
                {
                    error = $"Cursor sort mode '{sort}' does not match requested sort mode '{expectedSort.Value}'.";
                    return false;
                }

                var primarySortValue = string.IsNullOrEmpty(parts[2]) ? null : parts[2];

                if (!Guid.TryParse(parts[3], out var id))
                {
                    error = "Cursor identifier is invalid.";
                    return false;
                }

                cursor = new JobSearchCursor(sort, primarySortValue, id);
                return true;
            }

            error = "Cursor format or version is invalid.";
            return false;
        }
        catch (FormatException)
        {
            error = "Cursor base64 encoding is malformed.";
            return false;
        }
        catch (Exception ex)
        {
            error = $"Cursor decoding failed: {ex.Message}";
            return false;
        }
    }

    public static bool TryDecode(string? cursorString, out JobSearchCursor? cursor, out string? error)
        => TryDecode(cursorString, null, out cursor, out error);
}
