using ClubTrack.Data;
using ClubTrack.Filters;
using ClubTrack.Models;
using ClubTrack.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static ClubTrack.Services.ClubRules;

namespace ClubTrack.Controllers;

[ApiController]
[Route("api/attendance")]
[Authorize(Roles = EventManagerRoles)]
[ClubWrite]
public sealed class AttendanceController(ClubDatabase db) : ControllerBase
{
    [HttpPost("{id}")]
    public Task<IActionResult> Create(string id, AttendanceInput input, CancellationToken ct) => SaveAttendance(id, input, true, ct);

    [HttpPut("{id}")]
    public Task<IActionResult> Update(string id, AttendanceInput input, CancellationToken ct) => SaveAttendance(id, input, false, ct);

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAttendance(string id, CancellationToken ct)
    {
        var registration = await GetRegistration(id, db, ct);
        RequireClubAccess(HttpContext, registration.Event.ClubId);
        if (registration.Feedback is not null) throw new Rule("This attendance record has linked feedback.", 409);
        db.Attendance.Remove(registration.Attendance ?? throw Missing("Attendance record"));
        return NoContent();
    }

    private async Task<IActionResult> SaveAttendance(string id, AttendanceInput input, bool creating, CancellationToken ct)
    {
        if (input.Status is not ("Present" or "Absent")) throw new Rule("Select Present or Absent.", field: "status");
        var registration = await GetRegistration(id, db, ct);
        RequireClubAccess(HttpContext, registration.Event.ClubId);
        var attendance = registration.Attendance;
        if (creating && attendance is not null) throw new Rule("An attendance record already exists.", 409);
        if (!creating && attendance is null) throw Missing("Attendance record");
        if (registration.Feedback is not null && input.Status == "Absent")
            throw new Rule("Attendance must stay Present while feedback exists.", 409, field: "status");
        if (attendance is null)
        {
            var now = Now;
            if (now < registration.Event.StartsAt) throw new Rule("Attendance opens when the event starts.", 409);
            attendance = new Attendance
            {
                AttendanceId = await GenerateId<Attendance>(db, "ATT", ct), RegistrationId = id, RecordedAt = now
            };
            db.Attendance.Add(attendance);
        }
        attendance.Status = input.Status;
        return NoContent();
    }
}
