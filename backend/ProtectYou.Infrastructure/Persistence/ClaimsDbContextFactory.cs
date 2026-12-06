using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ProtectYou.Infrastructure.Persistence;

public sealed class ClaimsDbContextFactory : IDesignTimeDbContextFactory<ClaimsDbContext>
{
    public ClaimsDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__ClaimsDb")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=ProtectYouClaims;Trusted_Connection=True;TrustServerCertificate=True";
        var options = new DbContextOptionsBuilder<ClaimsDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        return new ClaimsDbContext(options);
    }
}
