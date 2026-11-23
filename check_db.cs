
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
        
        // Check if we can get plans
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
                Console.WriteLine($"  {p.Code}: {p.Name}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
        }
    }
}
