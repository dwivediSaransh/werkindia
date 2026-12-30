namespace IndiaWorks.Domain.E05;

internal static class JobRequirementProficiency
{
    internal static string? Normalise(string? value, int maximumLength, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var code = value.Trim().ToUpperInvariant();
        if (code.Length > maximumLength)
            throw new ArgumentOutOfRangeException(parameterName, $"Proficiency must be at most {maximumLength} characters.");

        return code;
    }
}
