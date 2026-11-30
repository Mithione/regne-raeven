using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Regneraeven.Web.Services;

namespace Regneraeven.Server.Auth;

/// <summary>Who runs the site, how to reach them (Privacy:Contact), and the date the text was last changed.</summary>
public sealed record PrivacyModel(string? Contact, DateOnly Updated);

/// <summary>The privacy policy: what is stored about families and children, where, for how long, and the cookies. Open to everyone.</summary>
[Route(Path), AllowAnonymous, AllowWithoutProfile, AllowWithoutMfa]
public class PrivacyController(IConfiguration config) : Controller
{
    public const string Path = "/privatliv";

    /// <summary>Change this whenever the text changes.</summary>
    public static readonly DateOnly Updated = new(2026, 11, 30);

    [HttpGet("")]
    public IActionResult Index()
    {
        ViewData["Nav"] = "privatliv";
        return View(new PrivacyModel(config["Privacy:Contact"] is { Length: > 0 } c ? c.Trim() : null, Updated));
    }
}
