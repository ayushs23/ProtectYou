using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProtectYou.Application.Claims;

namespace ProtectYou.Api.Controllers;

[ApiController]
[Authorize(Roles = "Adjuster")]
[Route("api/dashboard")]
public sealed class DashboardController(IClaimService claimService) : ControllerBase
{
    [HttpGet("summary")]
    public Task<DashboardSummary> Summary(CancellationToken cancellationToken) =>
        claimService.GetDashboardAsync(cancellationToken);
}
