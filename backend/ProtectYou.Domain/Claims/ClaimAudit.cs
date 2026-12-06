namespace ProtectYou.Domain.Claims;

public sealed class ClaimAudit
{
    private ClaimAudit() { }

    public ClaimAudit(Guid claimId, string actor, string action, string details, DateTime occurredAtUtc)
    {
        Id = Guid.NewGuid();
        ClaimId = claimId;
        Actor = actor;
        Action = action;
        Details = details;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid ClaimId { get; private set; }
    public string Actor { get; private set; } = "";
    public string Action { get; private set; } = "";
    public string Details { get; private set; } = "";
    public DateTime OccurredAtUtc { get; private set; }
}
