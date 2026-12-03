using ClubTrack.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static ClubTrack.Services.ClubRules;

namespace ClubTrack.Controllers;

[ApiController]
[Route("api/workspace")]
[Authorize]
public sealed class WorkspaceController(ClubDatabase db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var admin = User.IsInRole(AdminRole);
        var clubAdmin = User.IsInRole(ClubAdministratorRole);
        var userId = UserId(HttpContext);
        var students = await db.Students.AsNoTracking()
            .Where(x => admin || x.StudentId == userId)
            .OrderBy(x => x.StudentName)
            .Select(x => new { x.StudentId, x.StudentName, x.Email, x.PhoneNum, x.Programme })
            .ToListAsync(ct);
        var clubs = await db.Clubs.AsNoTracking().Where(x => !clubAdmin || x.ClubId == userId)
            .OrderBy(x => x.ClubName)
            .Select(x => new { x.ClubId, x.ClubName, x.SuperAdvisor, x.Description, Email = admin || clubAdmin ? x.Email : null })
            .ToListAsync(ct);
        var events = await db.Events.AsNoTracking().Where(x => !clubAdmin || x.ClubId == userId)
            .OrderBy(x => x.EventDate).ThenBy(x => x.StartTime)
            .Select(x => new
            {
                x.ClubEventId, x.ClubId, x.Title, x.Venue, x.EventDate, EndDate = x.EndDate ?? x.EventDate,
                x.StartTime, x.EndTime, x.RegistrationDeadline, x.Capacity, x.Description,
                ClubName = x.Club.ClubName, Registered = x.Registrations.Count
            })
            .ToListAsync(ct);
        var registrations = await db.Registrations.AsNoTracking()
            .Where(x => admin || (clubAdmin ? x.Event.ClubId == userId : x.StudentId == userId))
            .OrderByDescending(x => x.RegisteredAt).ThenBy(x => x.RegistrationId)
            .Select(x => new
            {
                x.RegistrationId, x.StudentId, x.ClubEventId, x.RegisteredAt,
                StudentName = x.Student.StudentName,
                Attendance = x.Attendance == null ? null : new { x.Attendance.Status, x.Attendance.RecordedAt },
                Feedback = x.Feedback == null ? null : new { x.Feedback.Rating, x.Feedback.Comment, x.Feedback.SubmittedAt }
            })
            .ToListAsync(ct);
        return Ok(new { students, clubs, events, registrations, now = Now });
    }
}
