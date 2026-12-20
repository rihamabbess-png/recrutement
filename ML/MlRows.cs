using Microsoft.ML.Data;

namespace Recrutement.ML;

public class SalaryRow
{
    [VectorType(FeatureBuilder.BaseCount)]
    public float[] Features { get; set; } = Array.Empty<float>();

    public float Label { get; set; }
}

public class HireRow
{
    [VectorType(FeatureBuilder.FullCount)]
    public float[] Features { get; set; } = Array.Empty<float>();

    public bool Label { get; set; }
}

public class SalaryPrediction
{
    public float Score { get; set; }
}

public class HirePrediction
{
    public bool PredictedLabel { get; set; }
    public float Probability { get; set; }
    public float Score { get; set; }
}

public class ClusterPrediction
{
    [ColumnName("PredictedLabel")]
    public uint PredictedClusterId { get; set; }

    public float[] Score { get; set; } = Array.Empty<float>();
}