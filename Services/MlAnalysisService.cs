using Recrutement.ML;

namespace Recrutement.Services;

// Moyenne des candidats embauchés pour une note
public record ScoreAverage(string Name, double Hired);

public class MlAnalysisService(DataPreparationService prep)
{
    private readonly object _gate = new();
    private MlAnalysisResult? _result;

    // Modèles entraînés
    public SalaryModel? Salary { get; private set; }
    public HiringTreeModel? Tree { get; private set; }
    public KnnModel? Knn { get; private set; }
    public ClusterModel? Cluster { get; private set; }

    // Moyennes des candidats embauchés, note par note
    public IReadOnlyList<ScoreAverage> ScoreAverages { get; private set; } = Array.Empty<ScoreAverage>();

    // L'entraînement se fait une seule fois, au premier appel
    public MlAnalysisResult GetOrRun()
    {
        lock (_gate)
        {
            if (_result is null) Run();
            return _result!;
        }
    }

    private void Run()
    {
        var data = prep.Load();

        var salary = new SalaryModel();
        salary.Train(data.Train);
        var salaryMetrics = salary.Evaluate(data.Test);

        var tree = new HiringTreeModel();
        tree.Train(data.Train);
        var treeMetrics = tree.Evaluate(data.Test);

        var cluster = new ClusterModel();
        cluster.Train(data.Train);
        var clusterMetrics = cluster.Evaluate(data.Test);

        var profiles = data.Train.Take(20000)
            .Select(c => (Group: cluster.Assign(c), Row: c))
            .GroupBy(t => t.Group)
            .OrderBy(g => g.Key)
            .Select(g => new ClusterProfile(
                g.Key,
                g.Count(),
                g.Average(t => t.Row.HiringDecision ? 1.0 : 0.0),
                g.Average(t => (double)t.Row.ExperienceYears),
                g.Average(t => (double)t.Row.SkillScore),
                g.Average(t => (double)t.Row.InterviewScore)))
            .ToList();

        var knn = new KnnModel();
        knn.Train(data.Train);
        var knnMetrics = knn.Evaluate(data.Test);

        // Moyennes des candidats embauchés dans les données d'entraînement
        var hired = data.Train.Where(c => c.HiringDecision).ToList();
        ScoreAverages = new List<ScoreAverage>
        {
            new("Habileté", hired.Average(c => (double)c.SkillScore)),
            new("Test d'aptitude", hired.Average(c => (double)c.AptitudeTestScore)),
            new("Test technique", hired.Average(c => (double)c.TechnicalTestScore)),
            new("Communication", hired.Average(c => (double)c.CommunicationScore)),
            new("Entrevue", hired.Average(c => (double)c.InterviewScore))
        };

        Salary = salary;
        Tree = tree;
        Knn = knn;
        Cluster = cluster;

        _result = new MlAnalysisResult(
            TrainCount: data.Train.Count,
            TestCount: data.Test.Count,
            Cleaning: data.Report,
            SalaryRSquared: salaryMetrics.RSquared,
            SalaryRmse: salaryMetrics.RootMeanSquaredError,
            SalaryMae: salaryMetrics.MeanAbsoluteError,
            TreeAccuracy: treeMetrics.Accuracy,
            TreePrecision: treeMetrics.PositivePrecision,
            TreeRecall: treeMetrics.PositiveRecall,
            TreeF1: treeMetrics.F1Score,
            TreeAuc: treeMetrics.AreaUnderRocCurve,
            ClusterAverageDistance: clusterMetrics.AverageDistance,
            ClusterDaviesBouldin: clusterMetrics.DaviesBouldinIndex,
            Clusters: profiles,
            KnnAccuracy: knnMetrics.Accuracy,
            KnnPrecision: knnMetrics.Precision,
            KnnRecall: knnMetrics.Recall);
    }
}