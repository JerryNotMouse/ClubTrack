using System.Security.Claims;
using ClubTrack.Data;
using ClubTrack.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
var demo = builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Demo");
var provider = demo ? "Sqlite" : builder.Configuration["DatabaseProvider"];
if (demo || (builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("EphemeralKeys")))
    builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
builder.Services.AddDbContext<ClubDatabase>(options =>
{
    if (string.Equals(provider, "Sqlite", StringComparison.OrdinalIgnoreCase))
    {
        var connection = demo
            ? builder.Configuration.GetConnectionString("DemoSqlite") ?? "Data Source=clubtrack.demo.db;Foreign Keys=True"
            : builder.Configuration.GetConnectionString("Sqlite");
        options.UseSqlite(connection);
    }
    else if (string.Equals(provider, "SqlServer", StringComparison.OrdinalIgnoreCase))
    {
        options.UseSqlServer(builder.Configuration.GetConnectionString("SqlServer"));
    }
    else
    {
        throw new InvalidOperationException("DatabaseProvider must be SqlServer or Sqlite.");
    }
});
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.Cookie.Name = demo ? "ClubTrack.DemoSession" : "ClubTrack.Session";
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
    options.Events.OnValidatePrincipal = async context =>
    {
        var db = context.HttpContext.RequestServices.GetRequiredService<ClubDatabase>();
        var id = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var ct = context.HttpContext.RequestAborted;
        var role = context.Principal?.FindFirstValue(ClaimTypes.Role);
        var active = id is not null && (role switch
        {
            ClubRules.AdminRole => await db.Admins.AnyAsync(x => x.AdminId == id, ct),
            ClubRules.ClubAdministratorRole => await db.Clubs.AnyAsync(x => x.ClubId == id && x.Email != null, ct),
            ClubRules.StudentRole => await db.Students.AnyAsync(x => x.StudentId == id, ct),
            _ => false
        });
        if (!active)
            context.RejectPrincipal();
    };
});
builder.Services.AddAuthorization();
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.Name = demo ? "ClubTrack.DemoCsrf" : "ClubTrack.Csrf";
});
builder.Services.AddProblemDetails();

var app = builder.Build();
app.UseExceptionHandler();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api"))
    {
        context.Response.OnStarting(() =>
        {
            context.Response.Headers.TryAdd("Cache-Control", "no-store");
            return Task.CompletedTask;
        });
        if (HttpMethods.IsPost(context.Request.Method) || HttpMethods.IsPut(context.Request.Method)
            || HttpMethods.IsDelete(context.Request.Method))
        {
            try
            {
                await context.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(context);
            }
            catch (AntiforgeryValidationException)
            {
                await Results.BadRequest(new { error = "Your session changed. Refresh the page and try again." })
                    .ExecuteAsync(context);
                return;
            }
        }
    }
    await next(context);
});

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ClubDatabase>();
    if (db.Database.IsSqlite()) await db.Database.EnsureCreatedAsync();
    await ClubEmailUpgrade.RunAsync(db);
    if (demo) await DemoData.SeedAsync(db);
}

app.MapControllers();
app.Run();
