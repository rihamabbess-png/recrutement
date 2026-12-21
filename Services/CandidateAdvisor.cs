using Recrutement.ML;
using Recrutement.Models;

namespace Recrutement.Services;

public class CandidateAdvisor(MlAnalysisService ml)
{
    private static readonly string[] ScoreNames =
    {
        "Habileté", "Test d'aptitude", "Test technique", "Communication", "Entrevue"
    };

    public CandidateInsight Analyze(JobApplication app)
    {
        var missing = new List<string>();
        if (app.SkillScore is null) missing.Add("Habileté");
        if (app.AptitudeTestScore is null) missing.Add("Test d'aptitude");
        if (app.TechnicalTestScore is null) missing.Add("Test technique");
        if (app.CommunicationScore is null) missing.Add("Communication");
        if (app.InterviewScore is null) missing.Add("Entrevue");
        if (app.YearsExperience is null) missing.Add("Années d'expérience");
        if (string.IsNullOrWhiteSpace(app.EducationLevel)) missing.Add("Niveau d'études");
        if (string.IsNullOrWhiteSpace(app.JobRole)) missing.Add("Poste");

        if (missing.Count > 0)
        {
            return new CandidateInsight(false, missing, null, null, null, null, Array.Empty<ScoreRow>());
        }

        var result = ml.GetOrRun();

        // Ordre des paramètres : celui de ML/CandidateRecord.cs
        // Gender, Age, Location ne sont pas des entrées des modèles : valeurs neutres.
        var record = new CandidateRecord(
            "",                                              // Gender (non utilisé)
            0f,                                              // Age (non utilisé)
            app.EducationLevel!,                             // EducationLevel
            (float)app.YearsExperience!.Value,               // ExperienceYears
            (float)app.SkillScore!.Value,                    // SkillScore
            (float)app.AptitudeTestScore!.Value,             // AptitudeTestScore
            (float)app.TechnicalTestScore!.Value,            // TechnicalTestScore
            (float)app.CommunicationScore!.Value,            // CommunicationScore
            (float)app.CertificationsCount,                  // CertificationsCount
            (float)app.PreviousCompanies,                    // PreviousCompanies
            (float)app.InterviewScore!.Value,                // InterviewScore
            "",                                              // Location (non utilisé)
            app.JobRole!,                                    // JobRole
            (float)(app.ExpectedSalary * 12m),               // ExpectedSalary (annuel)
            false);                                          // HiringDecision (inconnu pour un nouveau candidat)

        // 1. Chance d'embauche
        double chance = Convert.ToDouble(ml.Tree.PredictProbability(record));
        int hirePct = (int)Math.Round(Math.Clamp(chance, 0, 1) * 100);
        string level = hirePct >= 70 ? "Chance élevée" : hirePct >= 40 ? "Chance moyenne" : "Chance faible";
        int hireReliability = (int)Math.Round(ToPercent(Convert.ToDouble(result.TreeAccuracy)));
        var hire = new HireCard(hirePct, level, hireReliability);

        // 2. Dossiers les plus proches
        var knn = ml.Knn.Predict(record, 5);
        var hiredFlags = knn.Neighbours.Select(n => n.Hired).ToList();
        var similar = new SimilarCard(hiredFlags, hiredFlags.Count(h => h));

        // 3. Type de profil
        int groupIndex = Convert.ToInt32(ml.Cluster.Assign(record));
        var clusters = result.Clusters.OrderBy(c => Convert.ToInt32(c.Id)).ToList();
        var rates = clusters
            .Select(c => (int)Math.Round(ToPercent(Convert.ToDouble(c.HiredShare))))
            .ToList();
        int myRate = groupIndex < rates.Count ? rates[groupIndex] : 0;
        var group = new GroupCard(groupIndex + 1, rates, myRate, rates.Count);

        // 4. Salaire
        decimal demanded = app.ExpectedSalary * 12m;
        decimal estimated = Convert.ToDecimal(ml.Salary.Predict(record));
        int diff = estimated > 0 ? (int)Math.Round((demanded - estimated) / estimated * 100m) : 0;
        var salary = new SalaryCard(demanded, estimated, diff);

        // 5. Comparaison des notes
        var averages = ml.ScoreAverages.ToList();
        int[] candidateScores =
        {
            app.SkillScore!.Value,
            app.AptitudeTestScore!.Value,
            app.TechnicalTestScore!.Value,
            app.CommunicationScore!.Value,
            app.InterviewScore!.Value
        };
        var scores = ScoreNames
            .Select((name, i) => new ScoreRow(
                name,
                candidateScores[i],
                i < averages.Count ? Convert.ToDouble(averages[i].Hired) : 0))
            .ToList();

        return new CandidateInsight(true, Array.Empty<string>(), hire, similar, group, salary, scores);
    }

    // Certains résultats sont écrits en fraction (0,90) et d'autres en pourcentage (90)
    private static double ToPercent(double value) => value <= 1 ? value * 100 : value;
}

public record CandidateInsight(
    bool Ready,
    IReadOnlyList<string> Missing,
    HireCard? Hire,
    SimilarCard? Similar,
    GroupCard? Group,
    SalaryCard? Salary,
    IReadOnlyList<ScoreRow> Scores);

public record HireCard(int Percent, string Level, int Reliability);

public record SimilarCard(IReadOnlyList<bool> Hired, int HiredCount);

public record GroupCard(int Number, IReadOnlyList<int> Rates, int Rate, int TotalGroups);

public record SalaryCard(decimal Demanded, decimal Estimated, int DiffPercent);

public record ScoreRow(string Name, int Candidate, double Average);