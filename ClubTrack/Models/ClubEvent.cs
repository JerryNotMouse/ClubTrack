using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ClubTrack.Models;

public sealed class ClubEvent
{
    [MaxLength(10), Unicode(false)] public string ClubEventId { get; set; } = "";
    [MaxLength(10), Unicode(false)] public string ClubId { get; set; } = "";
    public Club Club { get; set; } = null!;
    [MaxLength(100), Unicode(false)] public string Title { get; set; } = "";
    [MaxLength(100), Unicode(false)] public string Venue { get; set; } = "";
    public DateOnly EventDate { get; set; }
    public DateOnly? EndDate { get; set; }
    [Precision(0)] public TimeOnly StartTime { get; set; }
    [Precision(0)] public TimeOnly EndTime { get; set; }
    public DateOnly RegistrationDeadline { get; set; }
    public int Capacity { get; set; }
    [MaxLength(300), Unicode(false)] public string Description { get; set; } = "";
    public List<Registration> Registrations { get; set; } = [];
    public DateTime StartsAt => EventDate.ToDateTime(StartTime);
    public DateTime EndsAt => (EndDate ?? EventDate).ToDateTime(EndTime);
}
