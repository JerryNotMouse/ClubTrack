using Microsoft.AspNetCore.Mvc;

namespace ClubTrack.Controllers;

public sealed class HomeController : Controller
{
    [HttpGet("/")]
    [HttpGet("/index.html")]
    public IActionResult Index() => View();
}
