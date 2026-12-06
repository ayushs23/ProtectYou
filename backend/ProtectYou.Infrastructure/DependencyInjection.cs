using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProtectYou.Application.Claims;
using ProtectYou.Infrastructure.Persistence;
using ProtectYou.Infrastructure.Storage;

namespace ProtectYou.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration, bool isDevelopment)
    {
        var provider = configuration["Database:Provider"] ?? (isDevelopment ? "Sqlite" : "SqlServer");
        services.AddDbContext<ClaimsDbContext>(options =>
        {
            if (string.Equals(provider, "Sqlite", StringComparison.OrdinalIgnoreCase))
            {
                var connection = configuration.GetConnectionString("Sqlite")
                    ?? "Data Source=protectyou.db";
                options.UseSqlite(connection);
            }
            else if (string.Equals(provider, "SqlServer", StringComparison.OrdinalIgnoreCase))
            {
                var connection = configuration.GetConnectionString("ClaimsDb")
                    ?? throw new InvalidOperationException("ConnectionStrings:ClaimsDb must be configured for SQL Server.");
                options.UseSqlServer(connection);
            }
            else
            {
                throw new InvalidOperationException($"Unsupported database provider '{provider}'.");
            }
        });
        services.AddScoped<IClaimRepository, ClaimRepository>();
        services.AddSingleton<IAttachmentStorage, LocalAttachmentStorage>();
        return services;
    }
}
