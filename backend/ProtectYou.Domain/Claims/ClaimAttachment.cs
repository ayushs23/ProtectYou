namespace ProtectYou.Domain.Claims;

public sealed class ClaimAttachment
{
    private ClaimAttachment() { }

    public ClaimAttachment(
        Guid claimId,
        string fileName,
        string storageKey,
        string contentType,
        long sizeBytes,
        string uploadedBy,
        DateTime uploadedAtUtc)
    {
        Id = Guid.NewGuid();
        ClaimId = claimId;
        FileName = fileName;
        StorageKey = storageKey;
        ContentType = contentType;
        SizeBytes = sizeBytes;
        UploadedBy = uploadedBy;
        UploadedAtUtc = uploadedAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid ClaimId { get; private set; }
    public string FileName { get; private set; } = "";
    public string StorageKey { get; private set; } = "";
    public string ContentType { get; private set; } = "";
    public long SizeBytes { get; private set; }
    public string UploadedBy { get; private set; } = "";
    public DateTime UploadedAtUtc { get; private set; }
}
