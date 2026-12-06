using Microsoft.EntityFrameworkCore;
using ProtectYou.Application.Claims;
using ProtectYou.Domain.Claims;

namespace ProtectYou.Infrastructure.Persistence;

public sealed class ClaimRepository(ClaimsDbContext dbContext) : IClaimRepository
{
    public async Task<IReadOnlyList<Claim>> ListAsync(ClaimQuery query, CancellationToken cancellationToken)
    {
        var claims = Filter(dbContext.Claims.AsNoTracking(), query);
        claims = query.NewestFirst
            ? claims.OrderByDescending(item => item.OpenedAtUtc)
            : claims.OrderBy(item => item.OpenedAtUtc);
        return await claims
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Claim>> ListAllAsync(CancellationToken cancellationToken) =>
        await dbContext.Claims.AsNoTracking().Where(item => !item.IsDeleted).ToListAsync(cancellationToken);

    public Task<int> CountAsync(ClaimQuery query, CancellationToken cancellationToken) =>
        Filter(dbContext.Claims.AsNoTracking(), query).CountAsync(cancellationToken);

    public Task<Claim?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Claims
            .AsSplitQuery()
            .Include(item => item.Processes)
            .Include(item => item.Attachments)
            .Include(item => item.Messages)
            .Include(item => item.AuditEntries)
            .SingleOrDefaultAsync(item => item.Id == id && !item.IsDeleted, cancellationToken);

    public Task AddAsync(Claim claim, CancellationToken cancellationToken) =>
        dbContext.Claims.AddAsync(claim, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);

    private static IQueryable<Claim> Filter(IQueryable<Claim> claims, ClaimQuery query)
    {
        claims = claims.Where(item => !item.IsDeleted);
        if (query.Status.HasValue)
            claims = claims.Where(item => item.Status == query.Status.Value);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            claims = claims.Where(item =>
                item.ClaimNumber.Contains(search) ||
                item.ClaimantName.Contains(search) ||
                item.PolicyNumber.Contains(search) ||
                (item.AssignedRepairer != null && item.AssignedRepairer.Contains(search)));
        }
        return claims;
    }
}
