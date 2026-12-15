namespace IndiaWorks.Application.Features.E06.Implement;

/// <summary>
/// A single field of a patch request.
///
/// A progressive profile is edited field by field, so the application boundary must be able to
/// tell three different things apart: the caller did not mention the field, the caller supplied
/// a value, or the caller explicitly cleared the field. A plain <c>null</c> cannot express that,
/// and transport-specific optional wrappers (for example a GraphQL <c>Optional&lt;T&gt;</c>)
/// must not leak into the application layer. This type carries exactly that distinction and
/// nothing else.
/// </summary>
/// <typeparam name="T">The patched value type; <c>null</c> means "clear the field".</typeparam>
public readonly record struct PatchValue<T>
{
    private PatchValue(bool isSpecified, T? value)
    {
        IsSpecified = isSpecified;
        Value = value;
    }

    /// <summary>
    /// True when the caller explicitly supplied the field. False (the <c>default</c> of this
    /// type) means the field was omitted and must not be changed.
    /// </summary>
    public bool IsSpecified { get; }

    /// <summary>The supplied value. Only meaningful when <see cref="IsSpecified"/> is true.</summary>
    public T? Value { get; }

    /// <summary>The field was omitted from the patch and must be left unchanged.</summary>
    public static PatchValue<T> Unspecified => default;

    /// <summary>
    /// The field is part of the patch with the supplied value. Passing <c>null</c> is a
    /// deliberate clear, not an omission.
    /// </summary>
    public static PatchValue<T> Set(T? value) => new(true, value);
}
