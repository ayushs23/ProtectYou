using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProtectYou.Api.Authentication;

namespace ProtectYou.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    TokenIssuer tokenIssuer,
    IConfiguration configuration,
    IHostEnvironment environment) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    public IActionResult Login([FromBody] LoginRequest request)
    {
        if (!environment.IsDevelopment())
            return NotFound();

        var expectedUser = configuration["DemoUser:Email"] ?? "";
        var expectedPassword = configuration["DemoUser:Password"] ?? "";
        if (!string.Equals(request.Email, expectedUser, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(request.Password, expectedPassword, StringComparison.Ordinal))
            return Unauthorized(new ProblemDetails { Status = 401, Title = "Invalid email or password." });

        var (token, expiresAtUtc) = tokenIssuer.Create(expectedUser);
        return Ok(new LoginResponse(token, expiresAtUtc, expectedUser, "Adjuster"));
    }

    public sealed record LoginRequest(
        [Required, EmailAddress] string Email,
        [Required, MinLength(1)] string Password);
    public sealed record LoginResponse(string AccessToken, DateTime ExpiresAtUtc, string Name, string Role);
}
