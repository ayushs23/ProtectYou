using ProtectYou.Domain.Claims;

namespace ProtectYou.Application.Claims;

public interface IClaimRepository
{
    Task<IReadOnlyList<Claim>> ListAsync(ClaimQuery query, CancellationToken cancellationToken);
    Task<IReadOnlyList<Claim>> ListAllAsync(CancellationToken cancellationToken);
    Task<int> CountAsync(ClaimQuery query, CancellationToken cancellationToken);
    Task<Claim?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task AddAsync(Claim claim, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
