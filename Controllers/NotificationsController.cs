using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Recrutement.Data;
using Recrutement.ViewComponents;

namespace Recrutement.Controllers;

[Authorize(Roles = "Admin,RH")]
public class NotificationsController(ApplicationDbContext db) : Controller
{
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead()
    {
        // On mémorise la date de la candidature la plus récente : tout ce qui est plus récent sera « nouveau »
        var latest = await db.JobApplications
            .AsNoTracking()
            .OrderByDescending(a => a.SubmittedAt)
            .Select(a => a.SubmittedAt)
            .FirstOrDefaultAsync();

        if (latest != default)
        {
            Response.Cookies.Append(NotificationsViewComponent.CookieName, latest.Ticks.ToString(),
                new CookieOptions
                {
                    Expires = DateTimeOffset.UtcNow.AddYears(1),
                    HttpOnly = true,
                    SameSite = SameSiteMode.Lax,
                    IsEssential = true
                });
        }

        return RedirectToAction("Index", "Dashboard");
    }
}