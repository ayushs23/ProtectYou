using Microsoft.EntityFrameworkCore;
using ProtectYou.Domain.Claims;

namespace ProtectYou.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    public static async Task InitializeDevelopmentDatabaseAsync(
        ClaimsDbContext dbContext, CancellationToken cancellationToken = default)
    {
        if (dbContext.Database.IsSqlServer())
            await dbContext.Database.MigrateAsync(cancellationToken);
        else
            await dbContext.Database.EnsureCreatedAsync(cancellationToken);
        if (await dbContext.Claims.AnyAsync(cancellationToken))
            return;

        var claims = new[]
        {
            Seed("PY-26-100184", "Maya Chen", "PL-558219", "Motor", "Singapore", "Rear-end collision at a junction. Vehicle assessment is pending.", 8450m, ClaimStatus.InProgress, "RapidFix Auto", 2),
            Seed("PY-26-100183", "Oliver Grant", "PL-992104", "Property", "United Kingdom", "Storm damage to roof and attic following heavy winds.", 12700m, ClaimStatus.Open, "Northstar Repairs", 1),
            Seed("PY-26-100182", "Aisha Rahman", "PL-310845", "Motor", "Malaysia", "Side impact damage. Repair estimate received from partner.", 6200m, ClaimStatus.InProgress, "RapidFix Auto", 5),
            Seed("PY-26-100181", "Sofia Martin", "PL-642701", "Property", "Spain", "Water leak affected kitchen cabinetry and flooring.", 3900m, ClaimStatus.Open, null, 8),
            Seed("PY-26-100180", "Noah Williams", "PL-417506", "Motor", "Australia", "Windscreen replacement completed and settlement issued.", 1150m, ClaimStatus.Completed, "Coastline Glass", 12),
            Seed("PY-26-100179", "Lena Fischer", "PL-208633", "Property", "Germany", "Water ingress assessment with repair partner.", 9800m, ClaimStatus.InProgress, "Northstar Repairs", 1)
        };
        foreach (var claim in claims)
        {
            claim.AddProcess("Claim registered", "Claim details received and recorded.");
            claim.AddAudit("system", "Seeded", "Development sample claim.");
        }
        await dbContext.Claims.AddRangeAsync(claims, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static Claim Seed(
        string number, string claimant, string policy, string type, string market, string description,
        decimal liability, ClaimStatus status, string? repairer, int daysAgo)
    {
        var claim = Claim.Create(number, claimant, policy, type, market, description, liability,
            DateTime.UtcNow.AddDays(2), DateTime.UtcNow.AddDays(-daysAgo));
        claim.SetStatus(status);
        claim.AssignRepairer(repairer);
        return claim;
    }
}
