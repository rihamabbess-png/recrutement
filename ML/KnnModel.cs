namespace Recrutement.ML;

public class KnnModel
{
    public record Neighbour(int Index, double Distance, bool Hired);

    public record KnnResult(bool Hired, double HiredShare, List<Neighbour> Neighbours);

    private readonly List<float[]> _points = new();
    private readonly List<bool> _labels = new();
    private float[] _min = Array.Empty<float>();
    private float[] _max = Array.Empty<float>();

    public void Train(IEnumerable<CandidateRecord> data)
    {
        var list = data.ToList();
        var raw = list.Select(FeatureBuilder.Full).ToList();

        int dim = FeatureBuilder.FullCount;
        _min = new float[dim];
        _max = new float[dim];
        for (int d = 0; d < dim; d++)
        {
            _min[d] = raw.Min(x => x[d]);
            _max[d] = raw.Max(x => x[d]);
        }

        for (int i = 0; i < raw.Count; i++)
        {
            _points.Add(Scale(raw[i]));
            _labels.Add(list[i].HiringDecision);
        }
    }

    public KnnResult Predict(CandidateRecord c, int k = 5)
    {
        var query = Scale(FeatureBuilder.Full(c));

        // Garde seulement les k meilleurs voisins, triés par distance (pas de tri complet)
        var bestIdx = new int[k];
        var bestDist = new double[k];
        for (int j = 0; j < k; j++)
        {
            bestIdx[j] = -1;
            bestDist[j] = double.MaxValue;
        }

        for (int i = 0; i < _points.Count; i++)
        {
            double d = Distance(query, _points[i]);
            if (d >= bestDist[k - 1]) continue;

            int pos = k - 1;
            while (pos > 0 && bestDist[pos - 1] > d)
            {
                bestDist[pos] = bestDist[pos - 1];
                bestIdx[pos] = bestIdx[pos - 1];
                pos--;
            }
            bestDist[pos] = d;
            bestIdx[pos] = i;
        }

        var neighbours = new List<Neighbour>();
        for (int j = 0; j < k; j++)
        {
            if (bestIdx[j] < 0) continue;
            neighbours.Add(new Neighbour(bestIdx[j], bestDist[j], _labels[bestIdx[j]]));
        }

        double share = neighbours.Count == 0 ? 0 : (double)neighbours.Count(n => n.Hired) / neighbours.Count;
        return new KnnResult(share >= 0.5, share, neighbours);
    }

    public (double Accuracy, double Precision, double Recall) Evaluate(IEnumerable<CandidateRecord> test, int sample = 500)
    {
        int tp = 0, fp = 0, fn = 0, tn = 0;

        foreach (var c in test.Take(sample))
        {
            bool predicted = Predict(c).Hired;
            if (predicted && c.HiringDecision) tp++;
            else if (predicted) fp++;
            else if (c.HiringDecision) fn++;
            else tn++;
        }

        double total = Math.Max(1, tp + tn + fp + fn);
        double accuracy = (tp + tn) / total;
        double precision = tp + fp == 0 ? 0 : (double)tp / (tp + fp);
        double recall = tp + fn == 0 ? 0 : (double)tp / (tp + fn);

        return (accuracy, precision, recall);
    }

    private float[] Scale(float[] x)
    {
        var r = new float[x.Length];
        for (int d = 0; d < x.Length; d++)
        {
            float range = _max[d] - _min[d];
            r[d] = range == 0 ? 0 : (x[d] - _min[d]) / range;
        }
        return r;
    }

    private static double Distance(float[] a, float[] b)
    {
        double sum = 0;
        for (int i = 0; i < a.Length; i++)
        {
            double diff = a[i] - b[i];
            sum += diff * diff;
        }
        return Math.Sqrt(sum);
    }
}