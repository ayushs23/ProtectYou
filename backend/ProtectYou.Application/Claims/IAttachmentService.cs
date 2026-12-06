namespace ProtectYou.Application.Claims;

public interface IAttachmentService
{
    Task<ClaimAttachmentDto> AddAsync(
        Guid claimId, string fileName, string contentType, long sizeBytes, Stream content, string actor,
        CancellationToken cancellationToken);
    Task<(Stream Content, string ContentType, string FileName)> OpenAsync(
        Guid claimId, Guid attachmentId, CancellationToken cancellationToken);
}
