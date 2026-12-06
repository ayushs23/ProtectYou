using ProtectYou.Domain.Claims;

namespace ProtectYou.Application.Claims;

public sealed record ClaimListItem(
    Guid Id,
    string ClaimNumber,
    string ClaimantName,
    string PolicyNumber,
    string ClaimType,
    string Market,
    string Description,
    decimal EstimatedLiability,
    ClaimStatus Status,
    string? AssignedRepairer,
    DateTime OpenedAtUtc,
    DateTime UpdatedAtUtc,
    DateTime? DueAtUtc,
    int AttachmentCount,
    int MessageCount);

public sealed record ClaimDetails(
    ClaimListItem Claim,
    IReadOnlyList<ClaimProcessDto> Processes,
    IReadOnlyList<ClaimAttachmentDto> Attachments,
    IReadOnlyList<ClaimMessageDto> Messages,
    IReadOnlyList<ClaimAuditDto> AuditEntries);

public sealed record ClaimProcessDto(string Name, string? Notes, DateTime OccurredAtUtc);
public sealed record ClaimAttachmentDto(
    Guid Id, string FileName, string ContentType, long SizeBytes, string UploadedBy, DateTime UploadedAtUtc);
public sealed record ClaimMessageDto(
    Guid Id, string SenderName, string SenderRole, string Body, DateTime SentAtUtc);
public sealed record ClaimAuditDto(string Actor, string Action, string Details, DateTime OccurredAtUtc);
public sealed record DashboardSummary(
    int TotalClaims,
    int OpenClaims,
    int InProgressClaims,
    int CompletedClaims,
    int AttentionRequired,
    decimal TotalLiability,
    IReadOnlyList<PartnerClaimCount> PartnerClaims);
public sealed record PartnerClaimCount(string PartnerName, int OpenClaims);
public sealed record CreateClaimRequest(
    string ClaimantName,
    string PolicyNumber,
    string ClaimType,
    string Market,
    string Description,
    decimal EstimatedLiability,
    DateTime? DueAtUtc);
public sealed record UpdateClaimRequest(
    string ClaimantName,
    string PolicyNumber,
    string ClaimType,
    string Market,
    string Description,
    decimal EstimatedLiability,
    DateTime? DueAtUtc);
public sealed record UpdateClaimStatusRequest(ClaimStatus Status);
public sealed record AssignRepairerRequest(string? RepairerName);
public sealed record AddProcessRequest(string Name, string? Notes);
public sealed record SendMessageRequest(string Body);
public sealed record ClaimQuery(
    string? Search,
    ClaimStatus? Status,
    bool NewestFirst,
    int Page,
    int PageSize);
public sealed record PagedClaims(IReadOnlyList<ClaimListItem> Items, int TotalCount, int Page, int PageSize);
