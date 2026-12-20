using Recrutement.ML;
using Recrutement.Models;

namespace Recrutement.Services;

// Une ligne du tableau : une note, comparée à la moyenne des embauchés
public record ScoreRow(string Name, int CandidateScore, double HiredAverage, string Verdict);

// Le résultat d'une aide, avec son nom et sa fiabilité
public record ModelResult(string ModelName, string Headline, string Explanation, string Reliability);

public record CandidateInsight(
    bool Ready,
    List<string> Missing,
    List<ScoreRow> Rows,
    List<ModelResult> Models);

public class CandidateAdvisor(MlAnalysisService ml)
{
    // Écart en points à partir duquel on dit « au-dessus » ou « en dessous »
    private const double Margin = 5;

    // Les moteurs ML.NET ne sont pas faits pour être utilisés en parallèle
    private readonly object _gate = new();

    public CandidateInsight Analyze(JobApplication app)
    {
        var missing = new List<string>();
        if (app.SkillScore is null) missing.Add("habileté");
        if (app.AptitudeTestScore is null) missing.Add("test d'aptitude");
        if (app.TechnicalTestScore is null) missing.Add("test technique");
        if (app.CommunicationScore is null) missing.Add("communication");
        if (app.InterviewScore is null) missing.Add("entrevue");
        if (app.YearsExperience is null) missing.Add("années d'expérience");
        if (string.IsNullOrEmpty(app.EducationLevel)) missing.Add("niveau d'études");
        if (string.IsNullOrEmpty(app.JobRole)) missing.Add("poste de l'offre");

        if (missing.Count > 0)
            return new CandidateInsight(false, missing, new List<ScoreRow>(), new List<ModelResult>());

        var result = ml.GetOrRun();

        var values = new[]
        {
            app.SkillScore!.Value,
            app.AptitudeTestScore!.Value,
            app.TechnicalTestScore!.Value,
            app.CommunicationScore!.Value,
            app.InterviewScore!.Value
        };

        var rows = ml.ScoreAverages
            .Select((avg, i) => new ScoreRow(avg.Name, values[i], avg.Hired, Verdict(values[i], avg.Hired)))
            .ToList();

        // Le salaire des données est annuel : on convertit le salaire mensuel demandé
        double annualSalary = (double)app.ExpectedSalary * 12;

        var record = new CandidateRecord(
            Gender: "",
            Age: 0,
            EducationLevel: app.EducationLevel!,
            ExperienceYears: app.YearsExperience!.Value,
            SkillScore: app.SkillScore!.Value,
            AptitudeTestScore: app.AptitudeTestScore!.Value,
            TechnicalTestScore: app.TechnicalTestScore!.Value,
            CommunicationScore: app.CommunicationScore!.Value,
            CertificationsCount: app.CertificationsCount ?? 0,
            PreviousCompanies: app.PreviousCompanies ?? 0,
            InterviewScore: app.InterviewScore!.Value,
            Location: "",
            JobRole: app.JobRole!,
            ExpectedSalary: (float)annualSalary,
            HiringDecision: false);

        List<ModelResult> models;
        lock (_gate)
        {
            models = new List<ModelResult>
            {
                TreeResult(record, result),
                KnnResult(record, result),
                ClusterResult(record, result),
                SalaryResult(record, app, annualSalary, result)
            };
        }

        return new CandidateInsight(true, missing, rows, models);
    }

    private ModelResult TreeResult(CandidateRecord r, MlAnalysisResult res)
    {
        double p = ml.Tree!.PredictProbability(r);
        return new ModelResult(
            "Arbre de décision",
            $"Chance d'embauche estimée : {p:P0}",
            "Le modèle compare ce profil à tous les candidats des données et estime la probabilité d'embauche.",
            $"Fiabilité bonne : il a raison pour environ {res.TreeAccuracy:P0} des candidats de test.");
    }

    private ModelResult KnnResult(CandidateRecord r, MlAnalysisResult res)
    {
        var knn = ml.Knn!.Predict(r);
        int hired = knn.Neighbours.Count(n => n.Hired);
        string decisions = string.Join(", ", knn.Neighbours.Select(n => n.Hired ? "embauché" : "refusé"));

        return new ModelResult(
            "KNN (profils les plus proches)",
            $"Sur les {knn.Neighbours.Count} profils les plus proches, {hired} ont été embauchés",
            $"Décisions de ces profils : {decisions}.",
            $"Fiabilité bonne : il a raison pour environ {res.KnnAccuracy:P0} des candidats de test.");
    }

    private ModelResult ClusterResult(CandidateRecord r, MlAnalysisResult res)
    {
        int group = ml.Cluster!.Assign(r) + 1;
        var profile = res.Clusters.FirstOrDefault(c => c.Id == group - 1);
        string rate = profile is null
            ? ""
            : $" Les candidats de ce profil ont été embauchés à {profile.HiredShare:P0}.";

        return new ModelResult(
            "K-means (profils types)",
            $"Ce candidat appartient au profil {group} sur 4",
            "Le modèle regroupe les candidats qui se ressemblent." + rate,
            "Fiabilité faible : les 4 profils se ressemblent beaucoup.");
    }

    private ModelResult SalaryResult(CandidateRecord r, JobApplication app, double annualSalary, MlAnalysisResult res)
    {
        float estimate = ml.Salary!.Predict(r);
        double diff = estimate - annualSalary;

        string comparison = Math.Abs(diff) < 1
            ? "Le candidat demande à peu près ce que le modèle estime pour ce profil."
            : diff > 0
                ? $"Le candidat demande {diff:N0} $ de moins que l'estimation du modèle."
                : $"Le candidat demande {-diff:N0} $ de plus que l'estimation du modèle.";

        return new ModelResult(
            "Régression linéaire (salaire annuel)",
            $"Salaire estimé pour ce profil : {estimate:N0} $ par année",
            $"Le candidat demande {app.ExpectedSalary:N0} $ par mois, soit {annualSalary:N0} $ par année. {comparison}",
            $"Fiabilité très faible : en moyenne, l'estimation se trompe d'environ {res.SalaryMae:N0} $. À utiliser avec prudence.");
    }

    private static string Verdict(int candidate, double hiredAverage)
    {
        if (candidate >= hiredAverage + Margin) return "Au-dessus des embauchés";
        if (candidate <= hiredAverage - Margin) return "En dessous des embauchés";
        return "Proche des embauchés";
    }
}