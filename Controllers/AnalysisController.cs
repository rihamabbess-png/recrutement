using Recrutement.Services;

namespace Recrutement.Controllers;

[Authorize(Roles = "Admin,RH")]
public class AnalysisController(MlAnalysisService ml) : Controller
{
    public IActionResult Index()
    {
        // Le premier chargement entraîne les modèles (quelques minutes possibles).
        // Les chargements suivants sont instantanés.
        var result = ml.GetOrRun();
        return View(result);
    }
}