using System;
using System.Collections.Generic;
using IndiaWorks.Domain.E04;

namespace IndiaWorks.Api.GraphQL.E04.Types;

/// <summary>
/// Type representing an invoice (aggregated from payment transactions).
/// </summary>
public sealed record InvoiceType
{
    public long Id { get; init; } // BillingInvoiceId
    public Guid OrganisationId { get; init; }
    public decimal TotalAmount { get; init; }
    public string Currency { get; init; } = default!;
    public string Status { get; init; } = default!; // e.g., Paid, Pending, Failed
    public int TransactionCount { get; init; }
    public DateTime? StartDate { get; init; } // Earliest transaction date
    public DateTime? EndDate { get; init; }   // Latest transaction date
}