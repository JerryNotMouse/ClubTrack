using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ClubTrack.Models;

public sealed class Feedback
{
    [MaxLength(10), Unicode(false)] public string FeedbackId { get; set; } = "";
    [MaxLength(10), Unicode(false)] public string RegistrationId { get; set; } = "";
    public int Rating { get; set; }
    [MaxLength(300), Unicode(false)] public string? Comment { get; set; }
    [Precision(0)] public DateTime SubmittedAt { get; set; }
    public Registration Registration { get; set; } = null!;
}
