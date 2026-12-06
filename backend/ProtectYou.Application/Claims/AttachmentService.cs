using ProtectYou.Domain.Claims;

namespace ProtectYou.Application.Claims;

public sealed class AttachmentService(IClaimRepository repository, IAttachmentStorage storage) : IAttachmentService
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".pdf",
        ".png", ".jpg", ".jpeg", ".gif", ".webp", ".mp4", ".mov", ".avi"
    };

    public async Task<ClaimAttachmentDto> AddAsync(
        Guid claimId, string fileName, string contentType, long sizeBytes, Stream content, string actor,
        CancellationToken cancellationToken)
    {
        if (!AllowedExtensions.Contains(Path.GetExtension(fileName)))
            throw new ArgumentException("This file type is not supported.");
        if (sizeBytes is <= 0 or > 25 * 1024 * 1024)
            throw new ArgumentException("Attachment must be between 1 byte and 25 MB.");

        var claim = await GetClaimAsync(claimId, cancellationToken);
        var safeFileName = Path.GetFileName(fileName);
        var stored = await storage.SaveAsync(claimId, safeFileName, content, cancellationToken);
        var attachment = new ClaimAttachment(
            claimId, safeFileName, stored.StorageKey,
            string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType,
            sizeBytes, actor, DateTime.UtcNow);
        claim.AddAttachment(attachment);
        claim.AddAudit(actor, "Attachment uploaded", safeFileName);
        await repository.SaveChangesAsync(cancellationToken);
        return ToDto(attachment);
    }

    public async Task<(Stream Content, string ContentType, string FileName)> OpenAsync(
        Guid claimId, Guid attachmentId, CancellationToken cancellationToken)
    {
        var claim = await GetClaimAsync(claimId, cancellationToken);
        var attachment = claim.Attachments.SingleOrDefault(item => item.Id == attachmentId)
            ?? throw new KeyNotFoundException("Attachment was not found.");
        return (await storage.OpenReadAsync(attachment.StorageKey, cancellationToken),
            attachment.ContentType, attachment.FileName);
    }

    private async Task<Claim> GetClaimAsync(Guid id, CancellationToken cancellationToken) =>
        await repository.GetByIdAsync(id, cancellationToken)
        ?? throw new KeyNotFoundException($"Claim '{id}' was not found.");

    private static ClaimAttachmentDto ToDto(ClaimAttachment attachment) => new(
        attachment.Id, attachment.FileName, attachment.ContentType, attachment.SizeBytes,
        attachment.UploadedBy, attachment.UploadedAtUtc);
}
