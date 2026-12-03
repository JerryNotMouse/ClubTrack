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
[Route("api/events")]
[Authorize(Roles = EventManagerRoles)]
[ClubWrite]
public sealed class EventsController(ClubDatabase db) : ControllerBase
{
    [HttpPost]
    public Task<IActionResult> Create(EventInput input, CancellationToken ct) => SaveEvent(null, input, ct);

    [HttpPut("{id}")]
    public Task<IActionResult> Update(string id, EventInput input, CancellationToken ct) => SaveEvent(id, input, ct);

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteEvent(string id, CancellationToken ct)
    {
        var entity = await db.Events.FindAsync([id], ct) ?? throw Missing("Event");
        RequireClubAccess(HttpContext, entity.ClubId);
        if (await db.Registrations.AnyAsync(x => x.ClubEventId == id, ct))
            throw new Rule("This event cannot be deleted because students are already registered.", 409);
        db.Events.Remove(entity);
        return NoContent();
    }

    private async Task<IActionResult> SaveEvent(string? id, EventInput input, CancellationToken ct)
    {
        var clubId = Required(input.ClubId, "Organising club", 10, "clubId");
        RequireClubAccess(HttpContext, clubId);
        var title = Required(input.Title, "Event title", 100, "title");
        var venue = Required(input.Venue, "Venue", 100, "venue");
        var description = Required(input.Description, "Description", 300, "description");
        var day = input.EventDate ?? throw new Rule("Start date is required.", field: "eventDate");
        var endDay = input.EndDate ?? throw new Rule("End date is required.", field: "endDate");
        var start = input.StartTime ?? throw new Rule("Start time is required.", field: "startTime");
        var end = input.EndTime ?? throw new Rule("End time is required.", field: "endTime");
        var deadline = input.RegistrationDeadline ?? throw new Rule("Registration deadline is required.", field: "registrationDeadline");
        var startsAt = day.ToDateTime(start);
        var endsAt = endDay.ToDateTime(end);
        if (startsAt >= endsAt)
            throw new Rule("End date and time must be after the start.", field: endDay < day ? "endDate" : "endTime");
        if (start.Ticks % TimeSpan.TicksPerMinute != 0)
            throw new Rule("Use hours and minutes for the start time.", field: "startTime");
        if (end.Ticks % TimeSpan.TicksPerMinute != 0)
            throw new Rule("Use hours and minutes for the end time.", field: "endTime");
        if (deadline > day) throw new Rule("Registration deadline cannot be after the start date.", field: "registrationDeadline");
        if (input.Capacity <= 0) throw new Rule("Capacity must be greater than zero.", field: "capacity");
        if (await db.Clubs.FindAsync([clubId], ct) is null) throw Missing("Club", "clubId");

        var entity = id is null
            ? new ClubEvent { ClubEventId = await GenerateId<ClubEvent>(db, "EVT", ct) }
            : await db.Events.FindAsync([id], ct) ?? throw Missing("Event");
        if (id is not null) RequireClubAccess(HttpContext, entity.ClubId);
        var today = DateOnly.FromDateTime(Now);
        if ((id is null || entity.EventDate != day) && day < today)
            throw new Rule("The event start date cannot be in the past.", field: "eventDate");
        if ((id is null || entity.RegistrationDeadline != deadline) && deadline < today)
            throw new Rule("The registration deadline cannot be in the past.", field: "registrationDeadline");

        var nearby = await db.Events.AsNoTracking()
            .Where(x => x.ClubEventId != id && x.EventDate <= endDay && (x.EndDate ?? x.EventDate) >= day)
            .ToListAsync(ct);
        var overlapping = nearby.Where(x => Overlaps(startsAt, endsAt, x)).ToArray();
        if (overlapping.Any(x => string.Equals(x.Venue.Trim(), venue, StringComparison.OrdinalIgnoreCase)))
            throw new Rule("Another event is already scheduled at this venue during that time.", 409, field: "venue");

        if (id is not null)
        {
            var roster = await db.Registrations.AsNoTracking().Where(x => x.ClubEventId == id)
                .Include(x => x.Attendance).Include(x => x.Feedback).ToListAsync(ct);
            if (roster.Count > input.Capacity) throw new Rule("Capacity cannot be lower than the current registration count.", 409, field: "capacity");
            if (roster.Any(x => DateOnly.FromDateTime(x.RegisteredAt) > deadline))
                throw new Rule("The deadline would exclude an existing registration.", 409, field: "registrationDeadline");
            if (roster.Any(x => x.Attendance?.RecordedAt < startsAt))
                throw new Rule("The new start conflicts with existing attendance.", 409, field: "startTime");
            if (roster.Any(x => x.Feedback?.SubmittedAt < endsAt))
                throw new Rule("The new end conflicts with existing feedback.", 409, field: "endTime");

            if (startsAt != entity.StartsAt || endsAt != entity.EndsAt)
            {
                var overlappingIds = overlapping.Select(x => x.ClubEventId).ToArray();
                var studentIds = roster.Select(x => x.StudentId).ToArray();
                if (overlappingIds.Length > 0 && studentIds.Length > 0 && await db.Registrations.AnyAsync(
                    x => overlappingIds.Contains(x.ClubEventId) && studentIds.Contains(x.StudentId), ct))
                    throw new Rule("The new schedule overlaps another event booked by one of the participants.", 409, field: "startTime");
            }
        }

        (entity.ClubId, entity.Title, entity.Venue, entity.Description) = (clubId, title, venue, description);
        (entity.EventDate, entity.EndDate, entity.StartTime, entity.EndTime) = (day, endDay, start, end);
        (entity.RegistrationDeadline, entity.Capacity) = (deadline, input.Capacity);
        if (id is null) db.Events.Add(entity);
        return NoContent();
    }
}
