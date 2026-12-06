using ProtectYou.Domain.Claims;

namespace ProtectYou.Application.Claims;

public sealed class ClaimService(IClaimRepository repository) : IClaimService
{
    public async Task<PagedClaims> ListAsync(ClaimQuery query, CancellationToken cancellationToken)
    {
        var normalized = query with { Page = Math.Max(1, query.Page), PageSize = Math.Clamp(query.PageSize, 1, 100) };
        var items = await repository.ListAsync(normalized, cancellationToken);
        var total = await repository.CountAsync(normalized, cancellationToken);
        return new PagedClaims(items.Select(ToListItem).ToArray(), total, normalized.Page, normalized.PageSize);
    }

    public async Task<ClaimDetails> GetAsync(Guid id, CancellationToken cancellationToken) =>
        ToDetails(await GetRequiredAsync(id, cancellationToken));

    public async Task<ClaimDetails> CreateAsync(
        CreateClaimRequest request, string actor, CancellationToken cancellationToken)
    {
        ValidateRequest(request.ClaimantName, request.PolicyNumber, request.ClaimType, request.Market,
            request.Description, request.EstimatedLiability);
        var claim = Claim.Create(
            $"PY-{DateTime.UtcNow:yy}-{Guid.NewGuid():N}"[..14],
            request.ClaimantName, request.PolicyNumber, request.ClaimType, request.Market,
            request.Description, request.EstimatedLiability, request.DueAtUtc);
        claim.AddProcess("Claim registered", "Initial claim intake completed.");
        claim.AddAudit(actor, "Claim created", $"Claim {claim.ClaimNumber} was created.");
        await repository.AddAsync(claim, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return ToDetails(claim);
    }

    public async Task<ClaimDetails> UpdateAsync(
        Guid id, UpdateClaimRequest request, string actor, CancellationToken cancellationToken)
    {
        ValidateRequest(request.ClaimantName, request.PolicyNumber, request.ClaimType, request.Market,
            request.Description, request.EstimatedLiability);
        var claim = await GetRequiredAsync(id, cancellationToken);
        claim.Update(request.ClaimantName, request.PolicyNumber, request.ClaimType, request.Market,
            request.Description, request.EstimatedLiability, request.DueAtUtc);
        claim.AddAudit(actor, "Claim updated", "Claim details were updated.");
        await repository.SaveChangesAsync(cancellationToken);
        return ToDetails(claim);
    }

    public async Task UpdateStatusAsync(
        Guid id, UpdateClaimStatusRequest request, string actor, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(request.Status))
            throw new ArgumentException("The selected claim status is invalid.");
        var claim = await GetRequiredAsync(id, cancellationToken);
        var previousStatus = claim.Status;
        claim.SetStatus(request.Status);
        claim.AddProcess($"Status changed to {request.Status}", null);
        claim.AddAudit(actor, "Status changed", $"{previousStatus} -> {request.Status}");
        await repository.SaveChangesAsync(cancellationToken);
    }

    public async Task AssignRepairerAsync(
        Guid id, AssignRepairerRequest request, string actor, CancellationToken cancellationToken)
    {
        if (request.RepairerName?.Length > 160)
            throw new ArgumentException("Repairer name cannot exceed 160 characters.");
        var claim = await GetRequiredAsync(id, cancellationToken);
        claim.AssignRepairer(request.RepairerName);
        claim.AddAudit(actor, "Repairer assigned", request.RepairerName ?? "Repairer assignment cleared.");
        await repository.SaveChangesAsync(cancellationToken);
    }

    public async Task AddProcessAsync(
        Guid id, AddProcessRequest request, string actor, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > 160 ||
            request.Notes?.Length > 2000)
            throw new ArgumentException("A process name is required (maximum 160 characters) and notes are limited to 2000 characters.");
        var claim = await GetRequiredAsync(id, cancellationToken);
        claim.AddProcess(request.Name, request.Notes);
        claim.AddAudit(actor, "Process added", request.Name.Trim());
        await repository.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, string actor, CancellationToken cancellationToken)
    {
        var claim = await GetRequiredAsync(id, cancellationToken);
        claim.Archive(actor);
        await repository.SaveChangesAsync(cancellationToken);
    }

    public async Task<DashboardSummary> GetDashboardAsync(CancellationToken cancellationToken)
    {
        var claims = await repository.ListAllAsync(cancellationToken);
        var active = claims.Where(claim => !claim.IsDeleted).ToArray();
        var now = DateTime.UtcNow;
        var partners = active
            .Where(claim => claim.Status != ClaimStatus.Completed && !string.IsNullOrWhiteSpace(claim.AssignedRepairer))
            .GroupBy(claim => claim.AssignedRepairer!)
            .Select(group => new PartnerClaimCount(group.Key, group.Count()))
            .OrderByDescending(item => item.OpenClaims)
            .ToArray();
        return new DashboardSummary(
            active.Length,
            active.Count(claim => claim.Status == ClaimStatus.Open),
            active.Count(claim => claim.Status == ClaimStatus.InProgress),
            active.Count(claim => claim.Status == ClaimStatus.Completed),
            active.Count(claim => claim.Status != ClaimStatus.Completed && claim.DueAtUtc <= now),
            active.Where(claim => claim.Status != ClaimStatus.Completed).Sum(claim => claim.EstimatedLiability),
            partners);
    }

    private async Task<Claim> GetRequiredAsync(Guid id, CancellationToken cancellationToken) =>
        await repository.GetByIdAsync(id, cancellationToken)
        ?? throw new KeyNotFoundException($"Claim '{id}' was not found.");

    private static void ValidateRequest(
        string claimantName, string policyNumber, string claimType, string market, string description, decimal liability)
    {
        if (string.IsNullOrWhiteSpace(claimantName) || claimantName.Length > 160 ||
            string.IsNullOrWhiteSpace(policyNumber) || policyNumber.Length > 80 ||
            string.IsNullOrWhiteSpace(claimType) || claimType.Length > 80 ||
            string.IsNullOrWhiteSpace(market) || market.Length > 80 ||
            string.IsNullOrWhiteSpace(description) || description.Length > 4000)
            throw new ArgumentException("Claimant, policy, claim type, and market are required and must fit their field limits; description is required and limited to 4000 characters.");
        if (liability is < 0 or > 9999999999999999.99m)
            throw new ArgumentException("Estimated liability must be between zero and 9999999999999999.99.");
    }

    private static ClaimListItem ToListItem(Claim claim) => new(
        claim.Id, claim.ClaimNumber, claim.ClaimantName, claim.PolicyNumber, claim.ClaimType,
        claim.Market, claim.Description, claim.EstimatedLiability, claim.Status, claim.AssignedRepairer,
        claim.OpenedAtUtc, claim.UpdatedAtUtc, claim.DueAtUtc,
        claim.Attachments.Count, claim.Messages.Count);

    private static ClaimDetails ToDetails(Claim claim) => new(
        ToListItem(claim),
        claim.Processes.OrderByDescending(item => item.OccurredAtUtc)
            .Select(item => new ClaimProcessDto(item.Name, item.Notes, item.OccurredAtUtc)).ToArray(),
        claim.Attachments.OrderByDescending(item => item.UploadedAtUtc).Select(ToAttachmentDto).ToArray(),
        claim.Messages.OrderBy(item => item.SentAtUtc)
            .Select(item => new ClaimMessageDto(item.Id, item.SenderName, item.SenderRole, item.Body, item.SentAtUtc)).ToArray(),
        claim.AuditEntries.OrderByDescending(item => item.OccurredAtUtc)
            .Select(item => new ClaimAuditDto(item.Actor, item.Action, item.Details, item.OccurredAtUtc)).ToArray());

    private static ClaimAttachmentDto ToAttachmentDto(ClaimAttachment attachment) => new(
        attachment.Id, attachment.FileName, attachment.ContentType, attachment.SizeBytes,
        attachment.UploadedBy, attachment.UploadedAtUtc);
}
