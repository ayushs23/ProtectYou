namespace ProtectYou.Domain.Claims;

public sealed class Claim
{
    private Claim() { }

    public Guid Id { get; private set; }
    public string ClaimNumber { get; private set; } = "";
    public string ClaimantName { get; private set; } = "";
    public string PolicyNumber { get; private set; } = "";
    public string ClaimType { get; private set; } = "";
    public string Market { get; private set; } = "";
    public string Description { get; private set; } = "";
    public decimal EstimatedLiability { get; private set; }
    public ClaimStatus Status { get; private set; }
    public string? AssignedRepairer { get; private set; }
    public DateTime OpenedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    public DateTime? DueAtUtc { get; private set; }
    public bool IsDeleted { get; private set; }
    public List<ClaimProcess> Processes { get; private set; } = [];
    public List<ClaimAttachment> Attachments { get; private set; } = [];
    public List<ClaimMessage> Messages { get; private set; } = [];
    public List<ClaimAudit> AuditEntries { get; private set; } = [];

    public static Claim Create(
        string claimNumber,
        string claimantName,
        string policyNumber,
        string claimType,
        string market,
        string description,
        decimal estimatedLiability,
        DateTime? dueAtUtc,
        DateTime? openedAtUtc = null)
    {
        var now = DateTime.UtcNow;
        return new Claim
        {
            Id = Guid.NewGuid(),
            ClaimNumber = claimNumber.Trim(),
            ClaimantName = claimantName.Trim(),
            PolicyNumber = policyNumber.Trim(),
            ClaimType = claimType.Trim(),
            Market = market.Trim(),
            Description = description.Trim(),
            EstimatedLiability = estimatedLiability,
            Status = ClaimStatus.Open,
            OpenedAtUtc = openedAtUtc ?? now,
            UpdatedAtUtc = now,
            DueAtUtc = dueAtUtc
        };
    }

    public void Update(
        string claimantName,
        string policyNumber,
        string claimType,
        string market,
        string description,
        decimal estimatedLiability,
        DateTime? dueAtUtc)
    {
        ClaimantName = claimantName.Trim();
        PolicyNumber = policyNumber.Trim();
        ClaimType = claimType.Trim();
        Market = market.Trim();
        Description = description.Trim();
        EstimatedLiability = estimatedLiability;
        DueAtUtc = dueAtUtc;
        Touch();
    }

    public void SetStatus(ClaimStatus status)
    {
        Status = status;
        Touch();
    }

    public void AssignRepairer(string? repairer)
    {
        AssignedRepairer = string.IsNullOrWhiteSpace(repairer) ? null : repairer.Trim();
        Touch();
    }

    public void AddProcess(string name, string? notes)
    {
        Processes.Add(new ClaimProcess(Id, name.Trim(), notes?.Trim(), DateTime.UtcNow));
        Touch();
    }

    public void AddAttachment(ClaimAttachment attachment)
    {
        Attachments.Add(attachment);
        Touch();
    }

    public void AddMessage(ClaimMessage message)
    {
        Messages.Add(message);
        Touch();
    }

    public void AddAudit(string actor, string action, string details)
    {
        AuditEntries.Add(new ClaimAudit(Id, actor, action, details, DateTime.UtcNow));
    }

    public void Archive(string actor)
    {
        IsDeleted = true;
        Touch();
        AddAudit(actor, "Claim archived", $"Claim {ClaimNumber} was archived; its history is retained.");
    }

    private void Touch() => UpdatedAtUtc = DateTime.UtcNow;
}
