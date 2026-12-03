using ClubTrack.Models;
using ClubTrack.Services;
using Microsoft.EntityFrameworkCore;

namespace ClubTrack.Data;

internal static class DemoData
{
    internal static async Task SeedAsync(ClubDatabase db)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (await db.Admins.AnyAsync()) return;
        const string password = "ClubTrack2026!";
        const string adminId = "ADM001";
        db.Admins.Add(new Admin
        {
            AdminId = adminId, Email = "admin@clubtrack.example", PhoneNum = "0125550100",
            Password = ClubRules.HashPassword(adminId, password)
        });
        var clubNames = new[] { "Robotics & Automation Club", "Photography Society", "Debate Club", "Hiking & Outdoor Club" };
        var clubDescriptions = new[]
        {
            "Build robots, experiment with electronics and learn together in hands-on workshops.",
            "Explore photography through campus walks, editing workshops and showcases.",
            "Practice public speaking, research and competitive debating with other students.",
            "Discover local trails and build practical skills for outdoor activities."
        };
        var clubEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var index = 0; index < clubNames.Length; index++)
        {
            var clubId = $"CLB{index + 1:000}";
            var advisor = "Dr. " + new[] { "Tan", "Lee", "Kaur", "Wong" }[index];
            db.Clubs.Add(new Club
            {
                ClubId = clubId, AdminId = adminId, ClubName = clubNames[index],
                SuperAdvisor = advisor, Email = ClubEmail.Assign(advisor, clubEmails),
                Description = clubDescriptions[index], Password = ClubRules.HashPassword(clubId, password)
            });
        }

        var names = new[] { "Aisha Tan", "Daniel Lim", "Mei Wong", "Arjun Kumar", "Sara Lee", "Adam Chan", "Divya Raj", "Kai Ng" };
        const int studentCount = 68;
        for (var number = 1; number <= studentCount; number++)
        {
            var id = StudentId(number);
            db.Students.Add(new Student
            {
                StudentId = id, AdminId = adminId, StudentName = number <= names.Length ? names[number - 1] : $"Demo Student {number:00}",
                Email = number == 1 ? "student@clubtrack.example" : $"student{number:00}@clubtrack.example",
                PhoneNum = $"012555{number:0000}", Programme = number % 2 == 0 ? "DCS" : "DIT",
                Password = ClubRules.HashPassword(id, password)
            });
        }

        var today = DateOnly.FromDateTime(ClubRules.Now);
        var samples = new[]
        {
            new Sample("Arduino Basics Workshop", 1, "Lab B204", 8, 14, 17, 40, 38, "Build and program your first Arduino circuit, with help from the Robotics & Automation Club."),
            new Sample("Night Street Photo Walk", 2, "Main Gate Plaza", 10, 19, 22, 25, 25, "Practice low-light street photography on a guided walk around campus."),
            new Sample("Inter-Faculty Debate Heats", 3, "Main Hall A", 14, 9, 13, 120, 64, "Join the opening round of the inter-faculty debate competition."),
            new Sample("Sunrise Hike at Bukit Kiara", 4, "Bus Bay 2", 18, 6, 10, 30, 12, "Meet at Bus Bay 2 for a guided early-morning hike. Bring water and suitable shoes."),
            new Sample("Intro to Lightroom Editing", 2, "Media Lab", -2, 13, 15, 24, 14, "Learn the Lightroom workflow for colour, exposure and organising photos."),
            new Sample("Campus Trail Briefing", 4, "Student Centre", -5, 9, 11, 20, 10, "Prepare for club hikes with practical safety and navigation exercises.")
        };

        var sequence = 0;
        for (var index = 0; index < samples.Length; index++)
        {
            var sample = samples[index];
            var eventId = $"EVT{index + 1:000}";
            var day = today.AddDays(sample.DayOffset);
            var entity = new ClubEvent
            {
                ClubEventId = eventId, ClubId = $"CLB{sample.Club:000}", Title = sample.Title,
                Venue = sample.Venue, EventDate = day, EndDate = day, StartTime = new TimeOnly(sample.Start, 0),
                EndTime = new TimeOnly(sample.End, 0), RegistrationDeadline = day.AddDays(-1),
                Capacity = sample.Capacity, Description = sample.Description
            };
            db.Events.Add(entity);
            for (var number = 1; number <= sample.Registered; number++)
            {
                sequence++;
                var registrationId = $"REG{sequence:000}";
                db.Registrations.Add(new Registration
                {
                    RegistrationId = registrationId, ClubEventId = eventId,
                    StudentId = StudentId((number + index * 7 - 1) % studentCount + 1),
                    RegisteredAt = day.AddDays(-2).ToDateTime(new TimeOnly(10, 0))
                });
                if (sample.DayOffset > 0 || (index == 4 && number > sample.Registered - 2)) continue;

                var present = number % 5 != 0;
                db.Attendance.Add(new Attendance
                {
                    AttendanceId = $"ATT{sequence:000}", RegistrationId = registrationId,
                    Status = present ? "Present" : "Absent", RecordedAt = entity.StartsAt.AddMinutes(10)
                });
                if (!present || number % 2 == 0) continue;
                db.Feedback.Add(new Feedback
                {
                    FeedbackId = $"FDB{sequence:000}", RegistrationId = registrationId, Rating = 3 + number % 3,
                    Comment = "The practical examples were easy to follow.", SubmittedAt = entity.EndsAt.AddHours(1)
                });
            }
        }
        // Give the demo student a completed event they can rate.
        db.Registrations.Add(new Registration
        {
            RegistrationId = "REG999", StudentId = StudentId(1), ClubEventId = "EVT005",
            RegisteredAt = today.AddDays(-4).ToDateTime(new TimeOnly(10, 0))
        });
        db.Attendance.Add(new Attendance
        {
            AttendanceId = "ATT999", RegistrationId = "REG999", Status = "Present",
            RecordedAt = today.AddDays(-2).ToDateTime(new TimeOnly(13, 10))
        });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static string StudentId(int number) => $"26PMD{number:00000}";
    private sealed record Sample(string Title, int Club, string Venue, int DayOffset, int Start, int End,
        int Capacity, int Registered, string Description);
}
