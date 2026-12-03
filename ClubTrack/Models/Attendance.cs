using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ClubTrack.Models;

public sealed class Attendance
{
    [MaxLength(10), Unicode(false)] public string AttendanceId { get; set; } = "";
    [MaxLength(10), Unicode(false)] public string RegistrationId { get; set; } = "";
    [MaxLength(7), Unicode(false)] public string Status { get; set; } = "";
    [Precision(0)] public DateTime RecordedAt { get; set; }
    public Registration Registration { get; set; } = null!;
}
