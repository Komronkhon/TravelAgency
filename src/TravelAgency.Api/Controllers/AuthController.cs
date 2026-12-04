using System.Security.Claims;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TravelAgency.Application.Auth;

namespace TravelAgency.Api.Controllers;

[ApiVersion(1.0)]
public sealed class AuthController(IAuthApplicationService authService) : ApiControllerBase
{
    [HttpPost("register"), AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct) =>
        FromResult(await authService.RegisterAsync(request, ct));

    [HttpPost("login"), AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct) =>
        FromResult(await authService.LoginAsync(request, ct));

    [HttpPost("refresh"), AllowAnonymous]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request, CancellationToken ct) =>
        FromResult(await authService.RefreshTokenAsync(request, ct));

    [HttpGet("me"), Authorize]
    public IActionResult GetCurrentUser() => Ok(new
    {
        UserId = User.FindFirstValue(ClaimTypes.NameIdentifier),
        Email = User.FindFirstValue(ClaimTypes.Email),
        Name = User.Identity?.Name,
        Role = User.FindFirstValue(ClaimTypes.Role)
    });
}
