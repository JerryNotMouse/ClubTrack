using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using ClubTrack.Data;
using ClubTrack.Filters;
using ClubTrack.Models;
using ClubTrack.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static ClubTrack.Services.ClubRules;

namespace ClubTrack.Controllers;

[ApiController]
[Route("api")]
public sealed class SessionController(ClubDatabase db, IAntiforgery antiforgery, IWebHostEnvironment environment,
    IConfiguration configuration) : ControllerBase
{
    [HttpGet("session")]
    public async Task<IActionResult> GetSession(CancellationToken ct)
    {
        var role = User.FindFirstValue(ClaimTypes.Role);
        return Ok(new
        {
            csrf = antiforgery.GetAndStoreTokens(HttpContext).RequestToken,
            user = role is null ? null : new { id = UserId(HttpContext), name = User.Identity?.Name, role },
            needsSetup = role is null && IsLocal(HttpContext) && !await db.Admins.AnyAsync(ct),
            demo = environment.IsDevelopment() && configuration.GetValue<bool>("Demo")
        });
    }

    [HttpPost("login")]
    public async Task<IActionResult> SignIn(LoginInput input, CancellationToken ct)
    {
        var email = input.Email?.Trim().ToLowerInvariant();
        var password = input.Password;
        if (string.IsNullOrEmpty(email) || email.Length > 50 || string.IsNullOrEmpty(password) || password.Length > 300)
            return ApiError(400, "Enter your email and password.");

        string id, name, hash, role;
        if (input.Role == AdminRole)
        {
            var admin = await db.Admins.AsNoTracking().SingleOrDefaultAsync(x => x.Email.ToLower() == email, ct);
            (id, name, hash, role) = (admin?.AdminId ?? "", "Administrator", admin?.Password ?? "", AdminRole);
        }
        else if (input.Role == ClubAdministratorRole)
        {
            var club = await db.Clubs.AsNoTracking().SingleOrDefaultAsync(x => x.Email == email, ct);
            (id, name, hash, role) = (club?.ClubId ?? "", club?.ClubName ?? "", club?.Password ?? "", ClubAdministratorRole);
        }
        else if (input.Role == StudentRole)
        {
            var student = await db.Students.AsNoTracking().SingleOrDefaultAsync(x => x.Email.ToLower() == email, ct);
            (id, name, hash, role) = (student?.StudentId ?? "", student?.StudentName ?? "", student?.Password ?? "", StudentRole);
        }
        else
        {
            return ApiError(400, "Select an account type.");
        }

        if (id.Length == 0 || !VerifyPassword(id, hash, password))
            return ApiError(401, "The email or password is incorrect for this account type.");

        var identity = new ClaimsIdentity(
            [new(ClaimTypes.NameIdentifier, id), new(ClaimTypes.Name, name), new(ClaimTypes.Role, role)],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identity));
        return NoContent();
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> SignOutUser()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }

    [HttpPost("setup")]
    [ClubWrite]
    public async Task<IActionResult> Setup(SetupInput input, CancellationToken ct)
    {
        if (!IsLocal(HttpContext)) throw new Rule("Initial setup is available from the local machine.", 403);
        if (await db.Admins.AnyAsync(ct)) throw new Rule("An administrator account already exists.", 409);
        const string id = "ADM001";
        db.Admins.Add(new Admin
        {
            AdminId = id, Email = Email(input.Email), PhoneNum = Phone(input.PhoneNum),
            Password = HashPassword(id, input.Password)
        });
        return NoContent();
    }

    private static ObjectResult ApiError(int status, string message) => new(new { error = message }) { StatusCode = status };

    private static bool IsLocal(HttpContext context) =>
        context.Connection.RemoteIpAddress is { } address && IPAddress.IsLoopback(address);
}
