using ClubTrack.Data;
using ClubTrack.Filters;
using ClubTrack.Models;
using ClubTrack.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static ClubTrack.Services.ClubRules;

namespace ClubTrack.Controllers;

[ApiController]
[Route("api/feedback")]
[Authorize(Roles = StudentRole)]
[ClubWrite]
public sealed class FeedbackController(ClubDatabase db) : ControllerBase
{
    [HttpPost("{id}")]
    public Task<IActionResult> Create(string id, FeedbackInput input, CancellationToken ct) => SaveFeedback(id, input, true, ct);

    [HttpPut("{id}")]
    public Task<IActionResult> Update(string id, FeedbackInput input, CancellationToken ct) => SaveFeedback(id, input, false, ct);

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteFeedback(string id, CancellationToken ct)
    {
        var registration = await GetOwnRegistration(id, HttpContext, db, ct);
        db.Feedback.Remove(registration.Feedback ?? throw Missing("Feedback"));
        return NoContent();
    }

    private async Task<IActionResult> SaveFeedback(string id, FeedbackInput input, bool creating, CancellationToken ct)
    {
        if (input.Rating is < 1 or > 5) throw new Rule("Rating must be from 1 to 5 stars.", field: "rating");
        var comment = input.Comment?.Trim();
        if (comment?.Length > 300) throw new Rule("Comment must be at most 300 characters.", field: "comment");
        var registration = await GetOwnRegistration(id, HttpContext, db, ct);
        if (registration.Attendance?.Status != "Present") throw new Rule("Feedback is available to participants marked Present.", 409);
        var now = Now;
        if (now < registration.Event.EndsAt) throw new Rule("Feedback opens after the event ends.", 409);
        var feedback = registration.Feedback;
        if (creating && feedback is not null) throw new Rule("Feedback already exists for this registration.", 409);
        if (!creating && feedback is null) throw Missing("Feedback");
        if (feedback is null)
        {
            feedback = new Feedback
            {
                FeedbackId = await GenerateId<Feedback>(db, "FDB", ct), RegistrationId = id, SubmittedAt = now
            };
            db.Feedback.Add(feedback);
        }
        (feedback.Rating, feedback.Comment) = (input.Rating, string.IsNullOrEmpty(comment) ? null : comment);
        return NoContent();
    }
}
