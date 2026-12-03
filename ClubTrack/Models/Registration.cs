using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ClubTrack.Models;

public sealed class Registration
{
    [MaxLength(10), Unicode(false)] public string RegistrationId { get; set; } = "";
    [MaxLength(10), Unicode(false)] public string StudentId { get; set; } = "";
    [MaxLength(10), Unicode(false)] public string ClubEventId { get; set; } = "";
    [Precision(0)] public DateTime RegisteredAt { get; set; }
    public Student Student { get; set; } = null!;
    public ClubEvent Event { get; set; } = null!;
    public Attendance? Attendance { get; set; }
    public Feedback? Feedback { get; set; }
}
