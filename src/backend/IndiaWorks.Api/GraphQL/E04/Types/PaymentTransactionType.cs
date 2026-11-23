using System;
using IndiaWorks.Domain.E04;

namespace IndiaWorks.Api.GraphQL.E04.Types;

/// <summary>
/// Type representing a payment transaction (non-sensitive data).
/// </summary>
public sealed record PaymentTransactionType
{
    public long Id { get; init; }
    public Guid OrganisationId { get; init; }
    public long? BillingInvoiceId { get; init; }
    public string Currency { get; init; } = default!;
    public decimal Amount { get; init; }
    public string Status { get; init; } = default!;
    public string TransactionType { get; init; } = default!;
    public DateTime OccurredAt { get; init; }
}