using System.Globalization;
using Microsoft.AspNetCore.Hosting;
using Recrutement.ML;

namespace Recrutement.Services;

public record CleaningReport(
    int RawRows,
    int DuplicatesRemoved,
    int IncompleteRowsRemoved,
    int CertificationsFilled,
    int SalaryOutliersRemoved,
    int FinalRows);

public record DatasetSplit(
    List<CandidateRecord> Train,
    List<CandidateRecord> Test,
    CleaningReport Report);

public class DataPreparationService(IWebHostEnvironment env)
{
    private const string FileName = "fair_recrutment_dataset.csv";

    // Charge, nettoie et sépare le jeu de données.
    // Le CSV ne contient aucun champ entre guillemets, donc un simple Split(',') suffit.
    public DatasetSplit Load(int seed = 42)
    {
        var path = Path.Combine(env.ContentRootPath, "App_Data", "datasets", FileName);
        if (!File.Exists(path))
            throw new FileNotFoundException("Jeu de données introuvable. Vérifiez App_Data/datasets.", path);

        var lines = File.ReadLines(path).Skip(1).ToList(); // on saute l'en-tête
        int rawRows = lines.Count;

        var seen = new HashSet<string>();
        var rows = new List<CandidateRecord>();
        int duplicates = 0;
        int incomplete = 0;

        // 1. Doublons et lignes incomplètes
        foreach (var line in lines)
        {
            if (!seen.Add(line))
            {
                duplicates++;
                continue;
            }

            var c = line.Split(',');
            if (c.Length < 16 || string.IsNullOrWhiteSpace(c[1]) || string.IsNullOrWhiteSpace(c[3]))
            {
                incomplete++;
                continue;
            }

            rows.Add(Parse(c));
        }

        // 2. Certifications manquantes : remplacées par la médiane
        var known = rows.Where(r => !float.IsNaN(r.CertificationsCount))
                        .Select(r => r.CertificationsCount)
                        .OrderBy(x => x)
                        .ToList();
        float median = known.Count == 0 ? 0
                     : known.Count % 2 == 1 ? known[known.Count / 2]
                     : (known[known.Count / 2 - 1] + known[known.Count / 2]) / 2f;

        int filled = 0;
        for (int i = 0; i < rows.Count; i++)
        {
            if (float.IsNaN(rows[i].CertificationsCount))
            {
                rows[i] = rows[i] with { CertificationsCount = median };
                filled++;
            }
        }

        // 3. Valeurs aberrantes sur le salaire (méthode de l'écart interquartile)
        var salaries = rows.Select(r => r.ExpectedSalary).OrderBy(x => x).ToList();
        float q1 = Percentile(salaries, 0.25f);
        float q3 = Percentile(salaries, 0.75f);
        float iqr = q3 - q1;
        float low = q1 - 1.5f * iqr;
        float high = q3 + 1.5f * iqr;

        int beforeOutliers = rows.Count;
        rows = rows.Where(r => r.ExpectedSalary >= low && r.ExpectedSalary <= high).ToList();
        int outliers = beforeOutliers - rows.Count;

        // 4. Séparation stratifiée 80/20 (même proportion d'embauches dans les deux ensembles)
        var rng = new Random(seed);
        var train = new List<CandidateRecord>();
        var test = new List<CandidateRecord>();

        foreach (var group in rows.GroupBy(r => r.HiringDecision))
        {
            var shuffled = group.OrderBy(_ => rng.Next()).ToList();
            int nTest = (int)Math.Round(shuffled.Count * 0.2);
            test.AddRange(shuffled.Take(nTest));
            train.AddRange(shuffled.Skip(nTest));
        }

        train = train.OrderBy(_ => rng.Next()).ToList();
        test = test.OrderBy(_ => rng.Next()).ToList();

        var report = new CleaningReport(
            RawRows: rawRows,
            DuplicatesRemoved: duplicates,
            IncompleteRowsRemoved: incomplete,
            CertificationsFilled: filled,
            SalaryOutliersRemoved: outliers,
            FinalRows: rows.Count);

        return new DatasetSplit(train, test, report);
    }

    private static CandidateRecord Parse(string[] c) => new(
        Gender: c[1].Trim(),
        Age: F(c[2]),
        EducationLevel: c[3].Trim(),
        ExperienceYears: F(c[4]),
        SkillScore: F(c[5]),
        AptitudeTestScore: F(c[6]),
        TechnicalTestScore: F(c[7]),
        CommunicationScore: F(c[8]),
        CertificationsCount: string.IsNullOrWhiteSpace(c[9]) ? float.NaN : F(c[9]),
        PreviousCompanies: F(c[10]),
        InterviewScore: F(c[11]),
        Location: c[12].Trim(),
        JobRole: c[13].Trim(),
        ExpectedSalary: F(c[14]),
        HiringDecision: c[15].Trim() == "1");

    private static float F(string s) =>
        float.Parse(s.Trim(), CultureInfo.InvariantCulture);

    private static float Percentile(List<float> sorted, float p)
    {
        if (sorted.Count == 0) return 0;
        int index = (int)(p * (sorted.Count - 1));
        return sorted[index];
    }
}