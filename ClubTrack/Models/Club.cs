using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace ClubTrack.Models;

public sealed class Club
{
    [MaxLength(10), Unicode(false)] public string ClubId { get; set; } = "";
    [MaxLength(10), Unicode(false)] public string AdminId { get; set; } = "";
    [MaxLength(100), Unicode(false)] public string ClubName { get; set; } = "";
    [MaxLength(50), Unicode(false)] public string SuperAdvisor { get; set; } = "";
    [MaxLength(50), Unicode(false)] public string? Email { get; set; }
    [MaxLength(300), Unicode(false)] public string Description { get; set; } = "";
    [MaxLength(300), Unicode(false), JsonIgnore] public string Password { get; set; } = "";
}
