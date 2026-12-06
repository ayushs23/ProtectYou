namespace ProtectYou.Application.Claims;

public interface IClaimMessagingService
{
    Task<IReadOnlyList<ClaimMessageDto>> GetMessagesAsync(
        Guid claimId, string sender, string role, CancellationToken cancellationToken);
    Task SendAsync(
        Guid claimId, SendMessageRequest request, string sender, string role, CancellationToken cancellationToken);
}
