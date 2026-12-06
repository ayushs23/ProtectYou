namespace ProtectYou.Domain.Claims;

public sealed class ClaimProcess
{
    private ClaimProcess() { }

    public ClaimProcess(Guid claimId, string name, string? notes, DateTime occurredAtUtc)
    {
        Id = Guid.NewGuid();
        ClaimId = claimId;
        Name = name;
        Notes = notes;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid ClaimId { get; private set; }
    public string Name { get; private set; } = "";
    public string? Notes { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }
}
