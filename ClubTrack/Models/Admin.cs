using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ClubTrack.Models;

public sealed class Admin
{
    [MaxLength(10), Unicode(false)] public string AdminId { get; set; } = "";
    [MaxLength(11), Unicode(false)] public string PhoneNum { get; set; } = "";
    [MaxLength(50), Unicode(false)] public string Email { get; set; } = "";
    [MaxLength(300), Unicode(false)] public string Password { get; set; } = "";
}
