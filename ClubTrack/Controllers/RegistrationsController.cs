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
[Route("api/registrations")]
[Authorize]
[ClubWrite]
public sealed class RegistrationsController(ClubDatabase db) : ControllerBase
{
    [HttpPost]
    public Task<IActionResult> Create(RegistrationInput input, CancellationToken ct) => SaveRegistration(null, input, ct);

    [HttpPut("{id}")]
    [Authorize(Roles = EventManagerRoles)]
    public Task<IActionResult> Update(string id, RegistrationInput input, CancellationToken ct) => SaveRegistration(id, input, ct);

    [HttpDelete("{id}")]
    [Authorize(Roles = EventManagerRoles)]
    public async Task<IActionResult> DeleteRegistration(string id, CancellationToken ct)
    {
        var registration = await GetRegistration(id, db, ct);
        RequireClubAccess(HttpContext, registration.Event.ClubId);
        if (registration.Attendance is not null || registration.Feedback is not null)
            throw new Rule("This registration still has attendance or feedback.", 409);
        db.Registrations.Remove(registration);
        return NoContent();
    }

    private async Task<IActionResult> SaveRegistration(string? id, RegistrationInput input, CancellationToken ct)
    {
        var isStudent = User.IsInRole(StudentRole);
        var studentId = isStudent ? UserId(HttpContext) : Required(input.StudentId, "Student", 10, "studentId").ToUpperInvariant();
        var eventId = Required(input.ClubEventId, "Event", 10, "clubEventId");
        var entity = await db.Events.FindAsync([eventId], ct) ?? throw Missing("Event", "clubEventId");
        RequireClubAccess(HttpContext, entity.ClubId);
        var registration = id is null ? null : await GetRegistration(id, db, ct);
        if (registration is not null)
        {
            RequireClubAccess(HttpContext, registration.Event.ClubId);
            if (registration.StudentId == studentId && registration.ClubEventId == eventId) return NoContent();
            if (registration.Attendance is not null || registration.Feedback is not null)
                throw new Rule("Remove linked attendance and feedback before changing this registration.", 409);
        }

        if (await db.Students.FindAsync([studentId], ct) is null) throw Missing("Student", "studentId");
        if (await db.Registrations.AnyAsync(x => x.RegistrationId != id && x.StudentId == studentId && x.ClubEventId == eventId, ct))
            throw new Rule(isStudent
                ? $"You have already registered for {entity.Title}."
                : "This student is already registered for the event.", 409, "already_registered", "clubEventId");
        var now = Now;
        if (DateOnly.FromDateTime(now) > entity.RegistrationDeadline || now >= entity.StartsAt)
            throw new Rule("Registration for this event has closed.", 409, field: "clubEventId");
        if (await db.Registrations.CountAsync(x => x.RegistrationId != id && x.ClubEventId == eventId, ct) >= entity.Capacity)
            throw new Rule("This event is full.", 409, field: "clubEventId");

        var bookings = await db.Registrations.AsNoTracking()
            .Where(x => x.RegistrationId != id && x.StudentId == studentId)
            .Select(x => x.Event)
            .Where(x => x.EventDate <= (entity.EndDate ?? entity.EventDate) && (x.EndDate ?? x.EventDate) >= entity.EventDate)
            .ToListAsync(ct);
        if (bookings.Any(x => Overlaps(entity.StartsAt, entity.EndsAt, x)))
            throw new Rule("This student already has an overlapping event booking.", 409, field: "clubEventId");

        if (registration is null)
        {
            registration = new Registration { RegistrationId = await GenerateId<Registration>(db, "REG", ct) };
            db.Registrations.Add(registration);
        }
        registration.StudentId = studentId;
        registration.ClubEventId = eventId;
        registration.RegisteredAt = now;
        return NoContent();
    }
}
