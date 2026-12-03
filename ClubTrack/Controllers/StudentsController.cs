using System.Text.RegularExpressions;
using ClubTrack.Data;
using ClubTrack.Filters;
using ClubTrack.Models;
using ClubTrack.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static ClubTrack.Services.ClubRules;

namespace ClubTrack.Controllers;

[ApiController]
[Route("api/students")]
[ClubWrite]
public sealed class StudentsController(ClubDatabase db) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = AdminRole)]
    public Task<IActionResult> Create(StudentInput input, CancellationToken ct) =>
        SaveStudent(null, input, ct, UserId(HttpContext));

    [HttpPost("/api/signup")]
    public async Task<IActionResult> SignUp(StudentInput input, CancellationToken ct)
    {
        if (User.Identity?.IsAuthenticated == true)
            throw new Rule("Sign out before creating a student account.", 403);

        var adminId = await db.Admins.OrderBy(x => x.AdminId).Select(x => x.AdminId).FirstOrDefaultAsync(ct)
            ?? throw new Rule("An administrator must set up ClubTrack before students can sign up.", 409);
        return await SaveStudent(null, input, ct, adminId);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = AdminRole)]
    public Task<IActionResult> Update(string id, StudentInput input, CancellationToken ct) => SaveStudent(id, input, ct);

    [HttpPut("/api/profile")]
    [Authorize(Roles = StudentRole)]
    public Task<IActionResult> UpdateProfile(StudentInput input, CancellationToken ct) =>
        SaveStudent(UserId(HttpContext), input, ct);

    [HttpDelete("{id}")]
    [Authorize(Roles = AdminRole)]
    public async Task<IActionResult> DeleteStudent(string id, CancellationToken ct)
    {
        var student = await db.Students.FindAsync([id], ct) ?? throw Missing("Student");
        if (await db.Registrations.AnyAsync(x => x.StudentId == id, ct))
            throw new Rule("This student cannot be deleted because they have event registrations.", 409);
        db.Students.Remove(student);
        return NoContent();
    }

    private async Task<IActionResult> SaveStudent(string? id, StudentInput input, CancellationToken ct, string? adminId = null)
    {
        var name = Required(input.StudentName, "Full name", 50, "studentName");
        var email = Email(input.Email);
        var phone = Phone(input.PhoneNum);
        var programme = Required(input.Programme, "Programme", 5, "programme").ToUpperInvariant();
        if (!Regex.IsMatch(programme, @"\A[A-Z][A-Z0-9]{0,4}\z"))
            throw new Rule("Programme must start with a letter and contain up to five letters or digits.", field: "programme");

        Student student;
        if (id is null)
        {
            id = Required(input.StudentId, "Student number", 10, "studentId").ToUpperInvariant();
            if (!Regex.IsMatch(id, @"\A2[0-9]PMD[0-9]{5}\z"))
                throw new Rule("Student number must use the format 2#PMD#####.", field: "studentId");
            if (await db.Students.FindAsync([id], ct) is not null)
                throw new Rule("That student number already exists.", 409, field: "studentId");
            student = new Student
            {
                StudentId = id, AdminId = adminId ?? throw new InvalidOperationException("Student creation requires an administrator."),
                Password = HashPassword(id, input.Password)
            };
            db.Students.Add(student);
        }
        else
        {
            student = await db.Students.FindAsync([id], ct) ?? throw Missing("Student");
            if (!string.IsNullOrEmpty(input.Password)) student.Password = HashPassword(id, input.Password);
        }

        if (await db.Students.AnyAsync(x => x.StudentId != id && x.Email.ToLower() == email, ct))
            throw new Rule("That student email already exists.", 409, field: "email");
        (student.StudentName, student.Email, student.PhoneNum, student.Programme) = (name, email, phone, programme);
        return NoContent();
    }
}
