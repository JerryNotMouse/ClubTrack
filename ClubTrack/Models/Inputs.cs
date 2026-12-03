namespace ClubTrack.Models;

public sealed record LoginInput(string? Role, string? Email, string? Password);
public sealed record SetupInput(string? Email, string? PhoneNum, string? Password);
public sealed record StudentInput(string? StudentId, string? StudentName, string? Email, string? PhoneNum, string? Programme, string? Password);
public sealed record ClubInput(string? ClubName, string? SuperAdvisor, string? Description, string? Password);
public sealed record EventInput(string? ClubId, string? Title, string? Venue, DateOnly? EventDate, DateOnly? EndDate,
    TimeOnly? StartTime, TimeOnly? EndTime, DateOnly? RegistrationDeadline, int Capacity, string? Description);
public sealed record RegistrationInput(string? StudentId, string? ClubEventId);
public sealed record AttendanceInput(string? Status);
public sealed record FeedbackInput(int Rating, string? Comment);
