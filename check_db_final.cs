
using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using IndiaWorks.Infrastructure.Persistence;

class Program
{
    static async Task Main(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseSqlServer("Server=localhost;Database=IndiaWorks_Test;Trusted_Connection=True;TrustServerCertificate=True;");
        
        await using var context = new AppDbContext(optionsBuilder.Options);
        
        try
        {
            var planCount = await context.SubscriptionPlans.CountAsync();
            Console.WriteLine($"Plan count: {planCount}");
            
            var versionCount = await context.SubscriptionPlanVersions.CountAsync();
            Console.WriteLine($"Version count: {versionCount}");
            
            var entitlementCount = await context.EntitlementDefinitions.CountAsync();
            Console.WriteLine($"Entitlement count: {entitlementCount}");
            
            var planEntitlementCount = await context.PlanEntitlements.CountAsync();
            Console.WriteLine($"Plan entitlement count: {planEntitlementCount}");
            
            // List the plans
            var plans = await context.SubscriptionPlans.ToListAsync();
            Console.WriteLine("\nPlans:");
            foreach (var p in plans)
            {
                Console.WriteLine($"  {p.Code}: {p.Name} (Active: {p.IsActive})");
            }
            
            // List versions for first plan
            if (plans.Any())
            {
                var firstPlan = plans.First();
                var versions = await context.SubscriptionPlanVersions
                    .Where(v => v.PlanId == firstPlan.Id)
                    .ToListAsync();
                Console.WriteLine($"\nVersions for {firstPlan.Code}:");
                foreach (var v in versions)
                {
                    Console.WriteLine($"  {v.Interval} {v.Currency} {v.Amount} (Trial: {v.TrialDays})");
                }
            }
            
            // Check organisation commercial access state (should exist for seeded org)
            var accessStateCount = await context.OrganisationCommercialAccessStates.CountAsync();
            Console.WriteLine($"\nAccess state count: {accessStateCount}");
            
            // Check organisation count
            var orgCount = await context.Organisations.CountAsync();
            Console.WriteLine($"Organisation count: {orgCount}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            // Don't print full stack trace to keep output clean
        }
    }
}
