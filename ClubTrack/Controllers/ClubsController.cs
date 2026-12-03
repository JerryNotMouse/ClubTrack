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
[Route("api/clubs")]
public sealed class ClubsController(ClubDatabase db) : ControllerBase
{
    [HttpGet("email-preview")]
    [Authorize(Roles = AdminRole)]
    public async Task<IActionResult> PreviewEmail(string? advisor, CancellationToken ct)
    {
        var name = Required(advisor, "Super advisor", 50);
        return Ok(new { email = await ClubEmail.SuggestAsync(db, name, ct) });
    }

    [HttpPost]
    [Authorize(Roles = AdminRole)]
    [ClubWrite]
    public Task<IActionResult> Create(ClubInput input, CancellationToken ct) => SaveClub(null, input, ct);

    [HttpPut("{id}")]
    [Authorize(Roles = AdminRole + "," + ClubAdministratorRole)]
    [ClubWrite]
    public Task<IActionResult> Update(string id, ClubInput input, CancellationToken ct)
    {
        if (User.IsInRole(ClubAdministratorRole))
        {
            if (id != UserId(HttpContext))
                throw new Rule("You can only edit your own club.", 403);
            if (!string.IsNullOrEmpty(input.Password))
                throw new Rule("Only an administrator can change the club password.", 403);
        }

        return SaveClub(id, input, ct);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = AdminRole)]
    [ClubWrite]
    public async Task<IActionResult> DeleteClub(string id, CancellationToken ct)
    {
        var club = await db.Clubs.FindAsync([id], ct) ?? throw Missing("Club");
        if (await db.Events.AnyAsync(x => x.ClubId == id, ct))
            throw new Rule("This club cannot be deleted because it still has events.", 409);
        db.Clubs.Remove(club);
        return NoContent();
    }

    private async Task<IActionResult> SaveClub(string? id, ClubInput input, CancellationToken ct)
    {
        var name = Required(input.ClubName, "Club name", 100, "clubName");
        var advisor = Required(input.SuperAdvisor, "Super advisor", 50, "superAdvisor");
        var normalized = name.ToUpperInvariant();
        var existingNames = await db.Clubs.Where(x => x.ClubId != id).Select(x => x.ClubName).ToListAsync(ct);
        if (existingNames.Any(x => x.Trim().ToUpperInvariant() == normalized))
            throw new Rule("That club name already exists.", 409, field: "clubName");

        Club club;
        if (id is null)
        {
            id = await GenerateId<Club>(db, "CLB", ct);
            club = new Club { ClubId = id, AdminId = UserId(HttpContext), Password = HashPassword(id, input.Password) };
            db.Clubs.Add(club);
        }
        else
        {
            club = await db.Clubs.FindAsync([id], ct) ?? throw Missing("Club");
            if (!string.IsNullOrEmpty(input.Password)) club.Password = HashPassword(id, input.Password);
        }
        club.ClubName = name;
        club.SuperAdvisor = advisor;
        club.Email ??= await ClubEmail.SuggestAsync(db, advisor, ct);
        club.Description = Required(input.Description, "Description", 300, "description");
        return NoContent();
    }
}
