using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProtectYou.Application.Claims;
using ProtectYou.Domain.Claims;

namespace ProtectYou.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/claims")]
public sealed class ClaimsController(
    IClaimService claimService,
    IAttachmentService attachmentService,
    IClaimMessagingService messagingService) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = "Adjuster")]
    public Task<PagedClaims> List(
        [FromQuery] string? search,
        [FromQuery] ClaimStatus? status,
        [FromQuery] bool newestFirst = true,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default) =>
        claimService.ListAsync(new ClaimQuery(search, status, newestFirst, page, pageSize), cancellationToken);

    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Adjuster")]
    public Task<ClaimDetails> Get(Guid id, CancellationToken cancellationToken) =>
        claimService.GetAsync(id, cancellationToken);

    [HttpPost]
    [Authorize(Roles = "Adjuster")]
    public async Task<IActionResult> Create(CreateClaimRequest request, CancellationToken cancellationToken)
    {
        var claim = await claimService.CreateAsync(request, CurrentActor(), cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = claim.Claim.Id }, claim);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Adjuster")]
    public Task<ClaimDetails> Update(Guid id, UpdateClaimRequest request, CancellationToken cancellationToken) =>
        claimService.UpdateAsync(id, request, CurrentActor(), cancellationToken);

    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "Adjuster")]
    public async Task<IActionResult> UpdateStatus(
        Guid id, UpdateClaimStatusRequest request, CancellationToken cancellationToken)
    {
        await claimService.UpdateStatusAsync(id, request, CurrentActor(), cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:guid}/repairer")]
    [Authorize(Roles = "Adjuster")]
    public async Task<IActionResult> AssignRepairer(
        Guid id, AssignRepairerRequest request, CancellationToken cancellationToken)
    {
        await claimService.AssignRepairerAsync(id, request, CurrentActor(), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/processes")]
    [Authorize(Roles = "Adjuster")]
    public async Task<IActionResult> AddProcess(
        Guid id, AddProcessRequest request, CancellationToken cancellationToken)
    {
        await claimService.AddProcessAsync(id, request, CurrentActor(), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/messages")]
    [Authorize(Roles = "Adjuster,Partner")]
    public async Task<IActionResult> SendMessage(
        Guid id, SendMessageRequest request, CancellationToken cancellationToken)
    {
        await messagingService.SendAsync(
            id, request, CurrentActor(), User.FindFirstValue(ClaimTypes.Role) ?? "User", cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/messages")]
    [Authorize(Roles = "Adjuster,Partner")]
    public Task<IReadOnlyList<ClaimMessageDto>> GetMessages(Guid id, CancellationToken cancellationToken) =>
        messagingService.GetMessagesAsync(
            id, CurrentActor(), User.FindFirstValue(ClaimTypes.Role) ?? "User", cancellationToken);

    [HttpPost("{id:guid}/attachments")]
    [Authorize(Roles = "Adjuster")]
    [RequestSizeLimit(26 * 1024 * 1024)]
    public async Task<IActionResult> Upload(
        Guid id, IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Select a non-empty attachment." });
        await using var stream = file.OpenReadStream();
        var attachment = await attachmentService.AddAsync(
            id, file.FileName, file.ContentType, file.Length, stream, CurrentActor(), cancellationToken);
        return CreatedAtAction(nameof(Download), new { id, attachmentId = attachment.Id }, attachment);
    }

    [HttpGet("{id:guid}/attachments/{attachmentId:guid}")]
    [Authorize(Roles = "Adjuster")]
    public async Task<IActionResult> Download(Guid id, Guid attachmentId, CancellationToken cancellationToken)
    {
        var (content, contentType, fileName) =
            await attachmentService.OpenAsync(id, attachmentId, cancellationToken);
        return File(content, contentType, fileName);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Adjuster")]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await claimService.DeleteAsync(id, CurrentActor(), cancellationToken);
        return NoContent();
    }

    private string CurrentActor() => User.Identity?.Name ?? "authenticated-user";
}
