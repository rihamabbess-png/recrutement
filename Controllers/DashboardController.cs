using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Recrutement.Data;
using Recrutement.Models;

namespace Recrutement.Controllers;

[Authorize(Roles = "Admin,RH")]
public class DashboardController(ApplicationDbContext db) : Controller
{
    private static readonly CultureInfo Fr = new("fr-CA");

    public async Task<IActionResult> Index()
    {
        var today = DateTime.Today;

        var apps = await db.JobApplications
            .AsNoTracking()
            .Select(a => new
            {
                a.Id,
                a.FullName,
                a.Status,
                a.SubmittedAt,
                a.JobRole,
                a.EducationLevel,
                a.YearsExperience,
                a.ExpectedSalary,
                a.SkillScore,
                a.AptitudeTestScore,
                a.TechnicalTestScore,
                a.CommunicationScore,
                a.InterviewScore,
                a.AiScore,
                a.AiBudgetFit,
                a.AiError,
                OfferTitle = a.JobOffer != null ? a.JobOffer.Title : null,
                OfferMax = a.JobOffer != null ? (decimal?)a.JobOffer.BudgetMax : null
            })
            .ToListAsync();

        var offers = await db.JobOffers
            .AsNoTracking()
            .Select(o => new
            {
                o.Id,
                o.Title,
                o.IsOpen,
                Count = o.Applications.Count(),
                Retained = o.Applications.Count(a => a.Status == ApplicationStatus.Retenue)
            })
            .ToListAsync();

        // ---- Chiffres clés ----
        int total = apps.Count;
        int openOffers = offers.Count(o => o.IsOpen);
        int hired = apps.Count(a => a.Status == ApplicationStatus.Retenue);
        int interviews = apps.Count(a => a.Status == ApplicationStatus.Entrevue || a.Status == ApplicationStatus.Retenue);
        int analysed = apps.Count(a => a.Status == ApplicationStatus.Analysee
                                    || a.Status == ApplicationStatus.Entrevue
                                    || a.Status == ApplicationStatus.Retenue);
        int pending = apps.Count(a => a.Status == ApplicationStatus.EnAnalyse);

        int hireRate = Pct(hired, total);
        int analysedRate = Pct(analysed, total);
        int interviewRate = Pct(interviews, total);

        // ---- Tendance : 30 derniers jours contre les 30 précédents ----
        int last30 = apps.Count(a => a.SubmittedAt >= today.AddDays(-29));
        int prev30 = apps.Count(a => a.SubmittedAt >= today.AddDays(-59) && a.SubmittedAt < today.AddDays(-29));
        int trendPct = prev30 == 0 ? (last30 > 0 ? 100 : 0) : (int)Math.Round(100.0 * (last30 - prev30) / prev30);
        string trend = (trendPct >= 0 ? "+" : "") + trendPct + " %";

        // ---- Évolution : 30 jours et 12 mois ----
        var days = Enumerable.Range(0, 30).Select(i => today.AddDays(i - 29)).ToList();
        var dayLabels = days.Select(d => d.ToString("d MMM", Fr)).ToList();
        var dayCounts = days.Select(d => apps.Count(a => a.SubmittedAt.Date == d)).ToList();

        var firstMonth = new DateTime(today.Year, today.Month, 1);
        var months = Enumerable.Range(0, 12).Select(i => firstMonth.AddMonths(i - 11)).ToList();
        var monthLabels = months.Select(m => m.ToString("MMM yy", Fr)).ToList();
        var monthCounts = months.Select(m => apps.Count(a => a.SubmittedAt.Year == m.Year && a.SubmittedAt.Month == m.Month)).ToList();

        // ---- Entonnoir ----
        var funnelLabels = new List<string> { "Reçues", "Analysées", "En entrevue", "Retenues" };
        var funnelCounts = new List<int> { total, analysed, interviews, hired };

        // ---- Statuts ----
        var statusOrder = new[]
        {
            ApplicationStatus.EnAnalyse,
            ApplicationStatus.Analysee,
            ApplicationStatus.Entrevue,
            ApplicationStatus.Retenue,
            ApplicationStatus.Refusee
        };
        var statusLabels = statusOrder.Select(s => Describe(s).Label).ToList();
        var statusCounts = statusOrder.Select(s => apps.Count(a => a.Status == s)).ToList();
        var statusColors = new List<string> { "#F59E5B", "#5B8DEF", "#8A4FE0", "#17A36B", "#E8548C" };

        // ---- Profil moyen : tous les candidats contre les retenus ----
        var radarLabels = new List<string> { "Habileté", "Test d'aptitude", "Test technique", "Communication", "Entrevue" };
        var retainedApps = apps.Where(a => a.Status == ApplicationStatus.Retenue).ToList();

        double?[] allAvg =
        {
            Avg(apps.Select(a => (double?)a.SkillScore)),
            Avg(apps.Select(a => (double?)a.AptitudeTestScore)),
            Avg(apps.Select(a => (double?)a.TechnicalTestScore)),
            Avg(apps.Select(a => (double?)a.CommunicationScore)),
            Avg(apps.Select(a => (double?)a.InterviewScore))
        };
        double?[] hiredAvg =
        {
            Avg(retainedApps.Select(a => (double?)a.SkillScore)),
            Avg(retainedApps.Select(a => (double?)a.AptitudeTestScore)),
            Avg(retainedApps.Select(a => (double?)a.TechnicalTestScore)),
            Avg(retainedApps.Select(a => (double?)a.CommunicationScore)),
            Avg(retainedApps.Select(a => (double?)a.InterviewScore))
        };
        var radarAll = allAvg.Select(v => v ?? 0).ToList();
        var radarHired = hiredAvg.Select(v => v ?? 0).ToList();

        // ---- Postes demandés ----
        var roles = apps
            .GroupBy(a => string.IsNullOrWhiteSpace(a.JobRole) ? "Non précisé" : a.JobRole!)
            .OrderByDescending(g => g.Count())
            .Take(6)
            .ToList();
        var roleLabels = roles.Select(g => g.Key).ToList();
        var roleCounts = roles.Select(g => g.Count()).ToList();

        // ---- Salaires demandés (par mois) ----
        var salaryBands = new (string Label, decimal Min, decimal Max)[]
        {
            ("Moins de 2 000 $", 0m, 1999.99m),
            ("2 000 à 3 499 $", 2000m, 3499.99m),
            ("3 500 à 4 999 $", 3500m, 4999.99m),
            ("5 000 à 6 999 $", 5000m, 6999.99m),
            ("7 000 $ et plus", 7000m, decimal.MaxValue)
        };
        var salaryLabels = salaryBands.Select(b => b.Label).ToList();
        var salaryCounts = salaryBands
            .Select(b => apps.Count(a => a.ExpectedSalary >= b.Min && a.ExpectedSalary <= b.Max))
            .ToList();
        string avgSalary = total == 0 ? "0" : apps.Average(a => (double)a.ExpectedSalary).ToString("N0", Fr);

        // ---- Niveau d'études ----
        var eduMap = new (string Key, string Label)[]
        {
            ("High School", "Secondaire"),
            ("Diploma", "Diplôme prof. ou collégial"),
            ("Bachelors", "Baccalauréat"),
            ("Masters", "Maîtrise"),
            ("PhD", "Doctorat")
        };
        var eduLabels = eduMap.Select(e => e.Label).ToList();
        var eduCounts = eduMap.Select(e => apps.Count(a => a.EducationLevel == e.Key)).ToList();

        // ---- Années d'expérience ----
        var expBands = new (string Label, int Min, int Max)[]
        {
            ("0 à 2 ans", 0, 2),
            ("3 à 5 ans", 3, 5),
            ("6 à 10 ans", 6, 10),
            ("11 ans et plus", 11, 999)
        };
        var expLabels = expBands.Select(b => b.Label).ToList();
        var expCounts = expBands
            .Select(b => apps.Count(a => (a.YearsExperience ?? 0) >= b.Min && (a.YearsExperience ?? 0) <= b.Max))
            .ToList();

        // ---- Offres ----
        var offerRows = offers
            .OrderByDescending(o => o.Count)
            .ThenBy(o => o.Title)
            .Take(5)
            .Select(o => new OfferRow(o.Id, o.Title, o.IsOpen, o.Count, o.Retained, Pct(o.Count, total)))
            .ToList();

        // ---- Dernières candidatures ----
        var recent = apps
            .OrderByDescending(a => a.SubmittedAt)
            .Take(6)
            .Select(a =>
            {
                var d = Describe(a.Status);
                return new AppRow(a.Id, a.FullName, a.JobRole ?? "", a.OfferTitle ?? "", d.Label, d.Css, a.SubmittedAt);
            })
            .ToList();

        // ---- Analyse des CV par l'IA ----
        var aiApps = apps.Where(a => a.AiScore != null).ToList();
        double? aiAverage = aiApps.Count == 0
            ? null
            : Math.Round(aiApps.Average(a => (double)a.AiScore!.Value), 1);
        int aiAnalysed = aiApps.Count;
        int aiErrors = apps.Count(a => a.AiScore == null && a.AiError != null);
        int aiPending = apps.Count(a => a.AiScore == null && a.AiError == null);

        var bandDefs = new (string Label, int Min, int Max)[]
        {
            ("0 à 19", 0, 19),
            ("20 à 39", 20, 39),
            ("40 à 59", 40, 59),
            ("60 à 79", 60, 79),
            ("80 à 100", 80, 100)
        };
        var aiBandLabels = bandDefs.Select(b => b.Label).ToList();
        var aiBandCounts = bandDefs
            .Select(b => aiApps.Count(a => a.AiScore >= b.Min && a.AiScore <= b.Max))
            .ToList();

        int budgetOk = apps.Count(a => a.AiBudgetFit == true);
        int budgetOver = apps.Count(a => a.AiBudgetFit == false);
        int budgetUnknown = total - budgetOk - budgetOver;

        var aiOfferRows = aiApps
            .Where(a => a.OfferTitle != null)
            .GroupBy(a => a.OfferTitle!)
            .Select(g => new { Title = g.Key, Avg = Math.Round(g.Average(x => (double)x.AiScore!.Value), 1) })
            .OrderByDescending(x => x.Avg)
            .Take(6)
            .ToList();
        var aiOfferLabels = aiOfferRows.Select(x => x.Title).ToList();
        var aiOfferAverages = aiOfferRows.Select(x => x.Avg).ToList();

        var overBudget = apps
            .Where(a => a.AiBudgetFit == false)
            .OrderByDescending(a => a.AiScore ?? 0)
            .Take(10)
            .Select(a => new OverBudgetRow(a.Id, a.FullName, a.OfferTitle ?? "", a.ExpectedSalary, a.OfferMax, a.AiScore))
            .ToList();

        // ---- Points à retenir, en langage simple ----
        var insights = new List<Insight>();
        if (total == 0)
        {
            insights.Add(new Insight("bi-info-circle", "Pas encore de données",
                "Aucune candidature reçue. Les graphiques se rempliront dès la première candidature.", "info"));
        }
        else
        {
            if (pending > 0)
            {
                insights.Add(new Insight("bi-hourglass-split", "Candidatures à traiter",
                    $"{pending} candidature(s) attendent une analyse, soit {Pct(pending, total)} % du total.", "warn"));
            }

            insights.Add(new Insight("bi-trophy", "Taux d'embauche",
                $"{hired} candidat(s) retenu(s) sur {total}, soit {hireRate} %.", "good"));

            var top = roles.FirstOrDefault();
            if (top != null)
            {
                insights.Add(new Insight("bi-briefcase", "Poste le plus demandé",
                    $"{top.Key} : {top.Count()} candidature(s), soit {Pct(top.Count(), total)} % du total.", "info"));
            }

            if (hiredAvg[4] is double hi && allAvg[4] is double al)
            {
                insights.Add(new Insight("bi-chat-square-text", "Entrevue",
                    $"Les retenus ont {hi.ToString("0.0", Fr)} points sur 100 à l'entrevue, contre {al.ToString("0.0", Fr)} pour l'ensemble des candidats.", "good"));
            }
        }

        if (openOffers == 0)
        {
            insights.Add(new Insight("bi-exclamation-triangle", "Aucune offre ouverte",
                "Publiez une offre pour recevoir de nouvelles candidatures.", "warn"));
        }

        var vm = new DashboardViewModel(
            total, openOffers, offers.Count, hired, pending, interviews,
            hireRate, analysedRate, interviewRate,
            last30, trend, trendPct >= 0, avgSalary,
            dayLabels, dayCounts,
            monthLabels, monthCounts,
            funnelLabels, funnelCounts,
            statusLabels, statusCounts, statusColors,
            radarLabels, radarAll, radarHired,
            roleLabels, roleCounts,
            salaryLabels, salaryCounts,
            eduLabels, eduCounts,
            expLabels, expCounts,
            offerRows, recent, insights.Take(4).ToList(),
            aiAverage, aiAnalysed, aiPending, aiErrors,
            aiBandLabels, aiBandCounts,
            budgetOk, budgetOver, budgetUnknown,
            aiOfferLabels, aiOfferAverages,
            overBudget);

        return View(vm);
    }

    private static int Pct(int part, int whole) =>
        whole == 0 ? 0 : (int)Math.Round(100.0 * part / whole);

    private static double? Avg(IEnumerable<double?> values)
    {
        var list = values.Where(v => v.HasValue).Select(v => v!.Value).ToList();
        return list.Count == 0 ? null : Math.Round(list.Average(), 1);
    }

    private static (string Label, string Css) Describe(ApplicationStatus s) => s switch
    {
        ApplicationStatus.EnAnalyse => ("En analyse", "bg-warning-subtle"),
        ApplicationStatus.Analysee => ("Analysée", "bg-info-subtle"),
        ApplicationStatus.Entrevue => ("En entrevue", "bg-primary-subtle"),
        ApplicationStatus.Retenue => ("Retenue", "bg-success-subtle"),
        ApplicationStatus.Refusee => ("Refusée", "bg-danger-subtle"),
        _ => (s.ToString(), "bg-secondary-subtle")
    };
}

public record DashboardViewModel(
    int Total,
    int OpenOffers,
    int OffersTotal,
    int Hired,
    int Pending,
    int Interviews,
    int HireRate,
    int AnalysedRate,
    int InterviewRate,
    int Last30,
    string Trend,
    bool TrendUp,
    string AvgSalary,
    IReadOnlyList<string> DayLabels,
    IReadOnlyList<int> DayCounts,
    IReadOnlyList<string> MonthLabels,
    IReadOnlyList<int> MonthCounts,
    IReadOnlyList<string> FunnelLabels,
    IReadOnlyList<int> FunnelCounts,
    IReadOnlyList<string> StatusLabels,
    IReadOnlyList<int> StatusCounts,
    IReadOnlyList<string> StatusColors,
    IReadOnlyList<string> RadarLabels,
    IReadOnlyList<double> RadarCandidates,
    IReadOnlyList<double> RadarHired,
    IReadOnlyList<string> RoleLabels,
    IReadOnlyList<int> RoleCounts,
    IReadOnlyList<string> SalaryLabels,
    IReadOnlyList<int> SalaryCounts,
    IReadOnlyList<string> EduLabels,
    IReadOnlyList<int> EduCounts,
    IReadOnlyList<string> ExpLabels,
    IReadOnlyList<int> ExpCounts,
    IReadOnlyList<OfferRow> Offers,
    IReadOnlyList<AppRow> Recent,
    IReadOnlyList<Insight> Insights,
    double? AiAverage,
    int AiAnalysed,
    int AiPending,
    int AiErrors,
    IReadOnlyList<string> AiBandLabels,
    IReadOnlyList<int> AiBandCounts,
    int BudgetOk,
    int BudgetOver,
    int BudgetUnknown,
    IReadOnlyList<string> AiOfferLabels,
    IReadOnlyList<double> AiOfferAverages,
    IReadOnlyList<OverBudgetRow> OverBudget);

public record OfferRow(int Id, string Title, bool IsOpen, int Count, int Retained, int SharePct);

public record AppRow(int Id, string FullName, string Role, string Offer, string StatusLabel, string StatusCss, DateTime SubmittedAt);

public record Insight(string Icon, string Title, string Text, string Tone);

public record OverBudgetRow(int Id, string FullName, string Offer, decimal Salary, decimal? OfferMax, int? AiScore);