using Recrutement.Services;

namespace Recrutement.ML;

public record ClusterProfile(
    int Id,
    int Size,
    double HiredShare,
    double AvgExperience,
    double AvgSkill,
    double AvgInterview);

public record MlAnalysisResult(
    int TrainCount,
    int TestCount,
    CleaningReport Cleaning,
    double SalaryRSquared,
    double SalaryRmse,
    double SalaryMae,
    double TreeAccuracy,
    double TreePrecision,
    double TreeRecall,
    double TreeF1,
    double TreeAuc,
    double ClusterAverageDistance,
    double ClusterDaviesBouldin,
    IReadOnlyList<ClusterProfile> Clusters,
    double KnnAccuracy,
    double KnnPrecision,
    double KnnRecall);