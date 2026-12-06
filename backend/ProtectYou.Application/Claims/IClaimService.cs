namespace ProtectYou.Application.Claims;

public interface IClaimService
{
    Task<PagedClaims> ListAsync(ClaimQuery query, CancellationToken cancellationToken);
    Task<ClaimDetails> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<ClaimDetails> CreateAsync(CreateClaimRequest request, string actor, CancellationToken cancellationToken);
    Task<ClaimDetails> UpdateAsync(Guid id, UpdateClaimRequest request, string actor, CancellationToken cancellationToken);
    Task UpdateStatusAsync(Guid id, UpdateClaimStatusRequest request, string actor, CancellationToken cancellationToken);
    Task AssignRepairerAsync(Guid id, AssignRepairerRequest request, string actor, CancellationToken cancellationToken);
    Task AddProcessAsync(Guid id, AddProcessRequest request, string actor, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, string actor, CancellationToken cancellationToken);
    Task<DashboardSummary> GetDashboardAsync(CancellationToken cancellationToken);
}
