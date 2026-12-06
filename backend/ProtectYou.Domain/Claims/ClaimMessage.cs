namespace ProtectYou.Domain.Claims;

public sealed class ClaimMessage
{
    private ClaimMessage() { }

    public ClaimMessage(Guid claimId, string senderName, string senderRole, string body, DateTime sentAtUtc)
    {
        Id = Guid.NewGuid();
        ClaimId = claimId;
        SenderName = senderName;
        SenderRole = senderRole;
        Body = body;
        SentAtUtc = sentAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid ClaimId { get; private set; }
    public string SenderName { get; private set; } = "";
    public string SenderRole { get; private set; } = "";
    public string Body { get; private set; } = "";
    public DateTime SentAtUtc { get; private set; }
}
