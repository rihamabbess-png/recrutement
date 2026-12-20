using Microsoft.ML;
using Microsoft.ML.Data;

namespace Recrutement.ML;

public class SalaryModel
{
    private readonly MLContext _ml = new(seed: 42);
    private ITransformer? _model;
    private PredictionEngine<SalaryRow, SalaryPrediction>? _engine;

    public void Train(IEnumerable<CandidateRecord> data)
    {
        var view = _ml.Data.LoadFromEnumerable(data.Select(c => new SalaryRow
        {
            Features = FeatureBuilder.Base(c),
            Label = c.ExpectedSalary
        }));

        var pipeline = _ml.Transforms.NormalizeMinMax("Features")
            .Append(_ml.Regression.Trainers.Sdca(labelColumnName: "Label", featureColumnName: "Features"));

        _model = pipeline.Fit(view);
        _engine = _ml.Model.CreatePredictionEngine<SalaryRow, SalaryPrediction>(_model);
    }

    public float Predict(CandidateRecord c) =>
        _engine!.Predict(new SalaryRow { Features = FeatureBuilder.Base(c) }).Score;

    public RegressionMetrics Evaluate(IEnumerable<CandidateRecord> test)
    {
        var view = _ml.Data.LoadFromEnumerable(test.Select(c => new SalaryRow
        {
            Features = FeatureBuilder.Base(c),
            Label = c.ExpectedSalary
        }));

        var scored = _model!.Transform(view);
        return _ml.Regression.Evaluate(scored, labelColumnName: "Label", scoreColumnName: "Score");
    }
}