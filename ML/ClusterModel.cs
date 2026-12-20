using Microsoft.ML;
using Microsoft.ML.Data;

namespace Recrutement.ML;

public class ClusterModel
{
    public const int K = 4;

    private readonly MLContext _ml = new(seed: 42);
    private ITransformer? _model;
    private PredictionEngine<HireRow, ClusterPrediction>? _engine;

    public void Train(IEnumerable<CandidateRecord> data)
    {
        var view = _ml.Data.LoadFromEnumerable(data.Select(c => new HireRow
        {
            Features = FeatureBuilder.Full(c)
        }));

        var pipeline = _ml.Transforms.NormalizeMinMax("Features")
            .Append(_ml.Clustering.Trainers.KMeans(featureColumnName: "Features", numberOfClusters: K));

        _model = pipeline.Fit(view);
        _engine = _ml.Model.CreatePredictionEngine<HireRow, ClusterPrediction>(_model);
    }

    public int Assign(CandidateRecord c) =>
        (int)_engine!.Predict(new HireRow { Features = FeatureBuilder.Full(c) }).PredictedClusterId - 1;

    public ClusteringMetrics Evaluate(IEnumerable<CandidateRecord> test)
    {
        var view = _ml.Data.LoadFromEnumerable(test.Select(c => new HireRow
        {
            Features = FeatureBuilder.Full(c)
        }));

        var scored = _model!.Transform(view);
        return _ml.Clustering.Evaluate(scored, scoreColumnName: "Score", featureColumnName: "Features");
    }
}