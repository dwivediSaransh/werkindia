using System;

namespace IndiaWorks.Application.Features.E04.Implement;

/// <summary>
/// Response from purchasing an add-on credit bundle.
/// </summary>
public sealed class PurchaseAddOnResponse
{
    /// <summary>
    /// Whether the request was successful.
    /// </summary>
    public bool IsSuccessful { get; set; }

    /// <summary>
    /// The ID of the payment inbox record created for this request.
    /// </summary>
    public Guid? InboxId { get; set; }

    /// <summary>
    /// URL to redirect the user to complete the payment.
    /// </summary>
    public string? RedirectUrl { get; set; }

    /// <summary>
    /// Error code if the request failed.
    /// </summary>
    public string? ErrorCode { get; set; }

    /// <summary>
    /// Error message if the request failed.
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Creates a failure response.
    /// </summary>
    /// <param name="errorCode">The error code.</param>
    /// <param name="errorMessage">The error message.</param>
    /// <returns>A failure response.</returns>
    public static PurchaseAddOnResponse Failure(string errorCode, string errorMessage)
    {
        return new PurchaseAddOnResponse
        {
            IsSuccessful = false,
            ErrorCode = errorCode,
            ErrorMessage = errorMessage
        };
    }

    /// <summary>
    /// Creates a success response.
    /// </summary>
    /// <param name="inboxId">The ID of the payment inbox record.</param>
    /// <param name="redirectUrl">The URL to redirect the user to complete the payment.</param>
    /// <returns>A success response.</returns>
    public static PurchaseAddOnResponse Success(Guid? inboxId, string? redirectUrl)
    {
        return new PurchaseAddOnResponse
        {
            IsSuccessful = true,
            InboxId = inboxId,
            RedirectUrl = redirectUrl
        };
    }
}