using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers.FastTree;

namespace Recrutement.ML;

public class HiringTreeModel
{
    private readonly MLContext _ml = new(seed: 42);
    private ITransformer? _model;
    private PredictionEngine<HireRow, HirePrediction>? _engine;

    public void Train(IEnumerable<CandidateRecord> data)
    {
        var view = _ml.Data.LoadFromEnumerable(data.Select(Map));

        var pipeline = _ml.Transforms.NormalizeMinMax("Features")
            .Append(_ml.BinaryClassification.Trainers.FastTree(new FastTreeBinaryTrainer.Options
            {
                LabelColumnName = "Label",
                FeatureColumnName = "Features",
                NumberOfTrees = 1,
                NumberOfLeaves = 20,
                MinimumExampleCountPerLeaf = 50
            }));

        _model = pipeline.Fit(view);
        _engine = _ml.Model.CreatePredictionEngine<HireRow, HirePrediction>(_model);
    }

    public float PredictProbability(CandidateRecord c) =>
        _engine!.Predict(Map(c)).Probability;

    public CalibratedBinaryClassificationMetrics Evaluate(IEnumerable<CandidateRecord> test)
    {
        var view = _ml.Data.LoadFromEnumerable(test.Select(Map));
        var scored = _model!.Transform(view);
        return _ml.BinaryClassification.Evaluate(scored, labelColumnName: "Label");
    }

    private static HireRow Map(CandidateRecord c) => new()
    {
        Features = FeatureBuilder.Full(c),
        Label = c.HiringDecision
    };
}