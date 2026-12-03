using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace ClubTrack.Models;

public sealed class Student
{
    [MaxLength(10), Unicode(false)] public string StudentId { get; set; } = "";
    [MaxLength(10), Unicode(false)] public string AdminId { get; set; } = "";
    [MaxLength(11), Unicode(false)] public string PhoneNum { get; set; } = "";
    [MaxLength(50), Unicode(false)] public string StudentName { get; set; } = "";
    [MaxLength(50), Unicode(false)] public string Email { get; set; } = "";
    [MaxLength(5), Unicode(false)] public string Programme { get; set; } = "";
    [MaxLength(300), Unicode(false), JsonIgnore] public string Password { get; set; } = "";
}
