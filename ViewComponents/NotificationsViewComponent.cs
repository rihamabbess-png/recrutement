using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Recrutement.Data;

namespace Recrutement.ViewComponents;

public class NotificationsViewComponent(ApplicationDbContext db) : ViewComponent
{
    // Cookie qui garde la date de la dernière candidature vue par ce navigateur
    public const string CookieName = "recrutement_notif_seen";

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var seen = DateTime.MinValue;
        if (long.TryParse(HttpContext.Request.Cookies[CookieName], out var ticks) && ticks > 0)
        {
            seen = new DateTime(ticks);
        }

        var latest = await db.JobApplications
            .AsNoTracking()
            .OrderByDescending(a => a.SubmittedAt)
            .Take(8)
            .Select(a => new { a.Id, a.FullName, a.JobRole, a.SubmittedAt })
            .ToListAsync();

        var items = latest
            .Select(a => new NotificationItem(
                a.Id,
                a.FullName,
                a.JobRole ?? "",
                a.SubmittedAt,
                a.SubmittedAt > seen))
            .ToList();

        int unread = await db.JobApplications.CountAsync(a => a.SubmittedAt > seen);

        return View(new NotificationsModel(items, unread));
    }
}

public record NotificationItem(int Id, string FullName, string Role, DateTime SubmittedAt, bool IsNew);

public record NotificationsModel(IReadOnlyList<NotificationItem> Items, int Unread);