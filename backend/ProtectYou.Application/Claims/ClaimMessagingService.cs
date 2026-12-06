using ProtectYou.Domain.Claims;

namespace ProtectYou.Application.Claims;

public sealed class ClaimMessagingService(IClaimRepository repository) : IClaimMessagingService
{
    public async Task<IReadOnlyList<ClaimMessageDto>> GetMessagesAsync(
        Guid claimId, string sender, string role, CancellationToken cancellationToken)
    {
        var claim = await GetAssignedClaimAsync(claimId, sender, role, cancellationToken);
        return claim.Messages.OrderBy(item => item.SentAtUtc)
            .Select(item => new ClaimMessageDto(
                item.Id, item.SenderName, item.SenderRole, item.Body, item.SentAtUtc)).ToArray();
    }

    public async Task SendAsync(
        Guid claimId, SendMessageRequest request, string sender, string role, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Body) || request.Body.Length > 4000)
            throw new ArgumentException("Message must contain 1 to 4000 characters.");
        var claim = await GetAssignedClaimAsync(claimId, sender, role, cancellationToken);
        claim.AddMessage(new ClaimMessage(claimId, sender, role, request.Body.Trim(), DateTime.UtcNow));
        claim.AddAudit(sender, "Message sent", "A claim conversation message was added.");
        await repository.SaveChangesAsync(cancellationToken);
    }

    private async Task<Claim> GetAssignedClaimAsync(
        Guid claimId, string sender, string role, CancellationToken cancellationToken)
    {
        var claim = await repository.GetByIdAsync(claimId, cancellationToken)
            ?? throw new KeyNotFoundException($"Claim '{claimId}' was not found.");
        if (role == "Partner" &&
            !string.Equals(claim.AssignedRepairer, sender, StringComparison.OrdinalIgnoreCase))
            throw new KeyNotFoundException($"Claim '{claimId}' was not found.");
        return claim;
    }
}
