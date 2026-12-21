using Microsoft.AspNetCore.Mvc.Rendering;
using Recrutement.ML;

namespace Recrutement.Controllers;

[Authorize(Roles = "Admin,RH")]
public class JobOffersController(ApplicationDbContext db, UserManager<ApplicationUser> users) : Controller
{
    public async Task<IActionResult> Index()
        => View(await db.JobOffers
            .Include(j => j.Applications)
            .OrderByDescending(j => j.CreatedAt)
            .ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        var offer = await db.JobOffers
            .Include(j => j.Applications)
            .FirstOrDefaultAsync(j => j.Id == id);
        if (offer is null) return NotFound();

        ViewBag.PublicLink = Url.Action("Apply", "Public", new { token = offer.PublicToken }, Request.Scheme);
        return View(offer);
    }

    public IActionResult Create()
    {
        SetRoles();
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Title,Description,Requirements,JobRole,BudgetMin,BudgetMax,ClosesAt")] JobOffer offer)
    {
        if (string.IsNullOrWhiteSpace(offer.JobRole) || !FeatureBuilder.Roles.Contains(offer.JobRole))
            ModelState.AddModelError(nameof(offer.JobRole), "Choisissez un poste dans la liste.");

        if (offer.BudgetMax < offer.BudgetMin)
            ModelState.AddModelError(nameof(offer.BudgetMax), "Le budget maximum doit être égal ou supérieur au minimum.");

        if (!ModelState.IsValid)
        {
            SetRoles();
            return View(offer);
        }

        offer.CreatedById = users.GetUserId(User)!;
        db.JobOffers.Add(offer);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id = offer.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Close(int id)
    {
        var offer = await db.JobOffers.FindAsync(id);
        if (offer is null) return NotFound();

        offer.IsOpen = false;
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id });
    }

    // Supprime une offre, seulement si elle n'a aucune candidature
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var offer = await db.JobOffers
            .Include(j => j.Applications)
            .FirstOrDefaultAsync(j => j.Id == id);
        if (offer is null) return NotFound();

        if (offer.Applications.Count > 0)
        {
            TempData["Error"] = $"Cette offre ne peut pas être supprimée : elle a {offer.Applications.Count} candidature(s). Supprimez d'abord ces candidatures.";
            return RedirectToAction(nameof(Index));
        }

        db.JobOffers.Remove(offer);
        await db.SaveChangesAsync();
        TempData["Success"] = "Offre supprimée.";
        return RedirectToAction(nameof(Index));
    }

    private void SetRoles()
        => ViewBag.Roles = FeatureBuilder.Roles.Select(r => new SelectListItem(r, r)).ToList();
}