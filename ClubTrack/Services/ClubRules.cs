using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using ClubTrack.Data;
using ClubTrack.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClubTrack.Services;

internal static class ClubRules
{
    internal const string AdminRole = "Admin";
    internal const string ClubAdministratorRole = "ClubAdministrator";
    internal const string EventManagerRoles = AdminRole + "," + ClubAdministratorRole;
    internal const string StudentRole = "Student";
    private static readonly PasswordHasher<string> Hasher = new();
    private static readonly TimeZoneInfo Malaysia = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kuala_Lumpur");

    internal static DateTime Now
    {
        get
        {
            var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Malaysia);
            return new DateTime(local.Ticks - local.Ticks % TimeSpan.TicksPerSecond);
        }
    }
    internal static string UserId(HttpContext context) =>
        context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    internal static void RequireClubAccess(HttpContext context, string clubId)
    {
        if (context.User.IsInRole(ClubAdministratorRole) && UserId(context) != clubId)
            throw new Rule("Club administrators can only manage their own club's events.", 403);
    }

    internal static bool VerifyPassword(string id, string hash, string password) =>
        Hasher.VerifyHashedPassword(id, hash, password) != PasswordVerificationResult.Failed;

    internal static string Required(string? value, string label, int max, string? field = null)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed)) throw new Rule($"{label} is required.", field: field);
        if (trimmed.Length > max) throw new Rule($"{label} must be at most {max} characters.", field: field);
        return trimmed;
    }

    internal static string Email(string? value)
    {
        var email = Required(value, "Email", 50, "email").ToLowerInvariant();
        if (!Regex.IsMatch(email, @"\A[^\s@]+@[^\s@.]+(?:\.[^\s@.]+)+\z"))
            throw new Rule("Enter a valid email address.", field: "email");
        return email;
    }

    internal static string Phone(string? value)
    {
        var phone = Required(value, "Phone number", 11, "phoneNum");
        if (!Regex.IsMatch(phone, @"\A[0-9]{10,11}\z")) throw new Rule("Phone number must contain 10 or 11 digits.", field: "phoneNum");
        return phone;
    }

    internal static string HashPassword(string id, string? password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length is < 6 or > 300)
            throw new Rule("Password must be between 6 and 300 characters.", field: "password");
        return Hasher.HashPassword(id, password);
    }

    internal static async Task<string> GenerateId<T>(ClubDatabase db, string prefix, CancellationToken ct) where T : class
    {
        string id;
        do
        {
            id = $"{prefix}{RandomNumberGenerator.GetInt32(1000, 10_000_000):000}";
        }
        while (await db.Set<T>().FindAsync([id], ct) is not null);
        return id;
    }

    internal static bool Overlaps(DateTime startsAt, DateTime endsAt, ClubEvent other) =>
        startsAt < other.EndsAt && other.StartsAt < endsAt;

    internal static async Task<Registration> GetRegistration(string id, ClubDatabase db, CancellationToken ct) =>
        await db.Registrations.Include(x => x.Event).Include(x => x.Attendance).Include(x => x.Feedback)
            .SingleOrDefaultAsync(x => x.RegistrationId == id, ct) ?? throw Missing("Registration");

    internal static async Task<Registration> GetOwnRegistration(string id, HttpContext context, ClubDatabase db, CancellationToken ct)
    {
        var registration = await GetRegistration(id, db, ct);
        if (registration.StudentId != UserId(context)) throw Missing("Registration");
        return registration;
    }

    internal static Rule Missing(string entity, string? field = null) => new($"{entity} was not found.", 404, field: field);
}

internal sealed class Rule(string message, int status = 400, string? code = null, string? field = null) : Exception(message)
{
    internal int Status { get; } = status;
    internal string? Code { get; } = code;
    internal string? Field { get; } = field;
}
