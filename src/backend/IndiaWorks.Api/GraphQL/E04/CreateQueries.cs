using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Api.GraphQL.E04.Types;
using IndiaWorks.Domain.E04;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Api.GraphQL.E04;

/// <summary>
/// GraphQL queries for billing invoice and payment transaction data.
/// </summary>
[ExtendObjectType(OperationTypeNames.Query)]
public sealed class CreateQueries
{
    /// <summary>
    /// Gets payment transactions for the specified organisation.
    /// </summary>
    /// <param name="organisationId">The organisation identifier.</param>
    /// <param name="db">The database context.</param>
    /// <param name="httpContextAccessor">HTTP context accessor to resolve caller identity.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A list of payment transactions.</returns>
    [GraphQLName("getPaymentTransactions")]
    public async Task<IReadOnlyList<PaymentTransactionType>> GetPaymentTransactions(
        Guid organisationId,
        [Service] AppDbContext db,
        [Service] IHttpContextAccessor httpContextAccessor,
        CancellationToken cancellationToken)
    {
        await EnsureAuthorisedAsync(organisationId, db, httpContextAccessor, cancellationToken);

        // Query payment transactions for the organisation
        var transactions = await db.PaymentTransactions
            .AsNoTracking()
            .Where(t => t.OrganisationId == organisationId)
            .OrderByDescending(t => t.OccurredAt)
            .Select(t => new PaymentTransactionType
            {
                Id = t.Id,
                OrganisationId = t.OrganisationId,
                BillingInvoiceId = t.BillingInvoiceId,
                Currency = t.Currency,
                Amount = t.Amount,
                Status = t.Status,
                TransactionType = t.TransactionType,
                OccurredAt = t.OccurredAt
            })
            .ToListAsync(cancellationToken);

        return transactions;
    }

    /// <summary>
    /// Gets invoices for the specified organisation, aggregated from payment transactions.
    /// </summary>
    /// <param name="organisationId">The organisation identifier.</param>
    /// <param name="db">The database context.</param>
    /// <param name="httpContextAccessor">HTTP context accessor to resolve caller identity.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A list of invoices.</returns>
    [GraphQLName("getInvoices")]
    public async Task<IReadOnlyList<InvoiceType>> GetInvoices(
        Guid organisationId,
        [Service] AppDbContext db,
        [Service] IHttpContextAccessor httpContextAccessor,
        CancellationToken cancellationToken)
    {
        await EnsureAuthorisedAsync(organisationId, db, httpContextAccessor, cancellationToken);

        // Load a narrow, non-sensitive projection of invoice-linked transactions, then aggregate in memory
        // (status derivation and first-currency selection are not reliably translatable by EF Core).
        var rows = await db.PaymentTransactions
            .AsNoTracking()
            .Where(t => t.OrganisationId == organisationId && t.BillingInvoiceId.HasValue)
            .Select(t => new
            {
                InvoiceId = t.BillingInvoiceId!.Value,
                t.Amount,
                t.Currency,
                t.Status,
                t.OccurredAt
            })
            .ToListAsync(cancellationToken);

        var invoices = rows
            .GroupBy(r => r.InvoiceId)
            .Select(g => new InvoiceType
            {
                Id = g.Key,
                OrganisationId = organisationId,
                TotalAmount = g.Sum(r => r.Amount),
                Currency = g.OrderBy(r => r.OccurredAt).First().Currency,
                Status = DetermineInvoiceStatus(g.Select(r => r.Status).ToList()),
                TransactionCount = g.Count(),
                StartDate = g.Min(r => r.OccurredAt),
                EndDate = g.Max(r => r.OccurredAt)
            })
            .OrderByDescending(i => i.EndDate)
            .ThenBy(i => i.Id)
            .ToList();

        return invoices;
    }

    /// <summary>
    /// Validates the organisation identifier and ensures the caller is an authenticated member of the organisation.
    /// </summary>
    private async Task EnsureAuthorisedAsync(
        Guid organisationId,
        AppDbContext db,
        IHttpContextAccessor httpContextAccessor,
        CancellationToken cancellationToken)
    {
        if (organisationId == Guid.Empty)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("OrganisationId is required.")
                .SetCode("VALIDATION_FAILED")
                .Build());
        }

        var callerId = ResolveCallerUserId(httpContextAccessor);
        if (!callerId.HasValue || callerId.Value == Guid.Empty
            || !await IsUserOrganisationMemberAsync(organisationId, callerId.Value, db, cancellationToken))
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("Caller is not an authorized member of the organisation.")
                .SetCode("FORBIDDEN")
                .Build());
        }
    }

    /// <summary>
    /// Determines the invoice status based on the statuses of its transactions.
    /// </summary>
    /// <param name="transactionStatuses">List of transaction statuses.</param>
    /// <returns>Invoice status string.</returns>
    private static string DetermineInvoiceStatus(List<string> transactionStatuses)
    {
        if (transactionStatuses.All(s => s.Equals("Succeeded", StringComparison.OrdinalIgnoreCase)))
        {
            return "Paid";
        }
        else if (transactionStatuses.Any(s => s.Equals("Failed", StringComparison.OrdinalIgnoreCase)))
        {
            return "Failed";
        }
        else
        {
            return "Pending";
        }
    }

    /// <summary>
    /// Resolves the caller user ID from the HTTP context.
    /// </summary>
    /// <param name="httpContextAccessor">HTTP context accessor.</param>
    /// <returns>The caller user ID if available, otherwise null.</returns>
    private static Guid? ResolveCallerUserId(IHttpContextAccessor httpContextAccessor)
        => IndiaWorks.Api.Security.AuthenticatedCaller.Require(httpContextAccessor);


    /// <summary>
    /// Checks if a user is a member of the organisation.
    /// </summary>
    /// <param name="organisationId">The organisation identifier.</param>
    /// <param name="userId">The user identifier.</param>
    /// <param name="db">The database context.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>True if the user is a member, otherwise false.</returns>
    private async Task<bool> IsUserOrganisationMemberAsync(
        Guid organisationId,
        Guid userId,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        // We assume there is an OrganisationMembership table that links users to organisations.
        // We'll check if there is a membership record for the user and organisation.
        // Note: We need to import the OrganisationMembership entity.
        return await db.OrganisationMemberships
            .AnyAsync(m => m.OrganisationId == organisationId && m.UserAccountId == userId, cancellationToken);
    }
}
