namespace ProtectYou.Application.Claims;

public sealed record StoredAttachment(string StorageKey);

public interface IAttachmentStorage
{
    Task<StoredAttachment> SaveAsync(Guid claimId, string originalFileName, Stream content, CancellationToken cancellationToken);
    Task<Stream> OpenReadAsync(string storageKey, CancellationToken cancellationToken);
}
