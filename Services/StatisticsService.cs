using GachaProbabilityTool.Models;

namespace GachaProbabilityTool.Services;

public sealed class StatisticsService
{
    public const double NormalThreshold = 0.10;
    public const double SlightThreshold = 0.05;
    public const double RareThreshold = 0.01;

    public StatisticsReport Calculate(GachaProject project)
    {
        Validate(project);
        var categories = project.Categories.Select(c => CalculateOne(c.Name, c.ProbabilityPercent / 100, c.ActualCount, project.TotalDraws)).ToList();
        var wantedItems = project.Categories.Where(c => c.Wanted).ToList();
        var wanted = wantedItems.Count == 0 ? null : CalculateOne("欲しい対象", wantedItems.Sum(c => c.ProbabilityPercent) / 100, wantedItems.Sum(c => c.ActualCount), project.TotalDraws);
        var groups = project.Categories.Where(c => !string.IsNullOrWhiteSpace(c.GroupName))
            .GroupBy(c => c.GroupName.Trim(), StringComparer.Ordinal)
            .Select(g => CalculateOne(g.Key, g.Sum(c => c.ProbabilityPercent) / 100, g.Sum(c => c.ActualCount), project.TotalDraws)).ToList();
        return new StatisticsReport
        {
            Categories = categories, Wanted = wanted, Groups = groups,
            TotalProbabilityPercent = project.Categories.Sum(c => c.ProbabilityPercent),
            TotalActualCount = project.Categories.Sum(c => (long)c.ActualCount)
        };
    }

    public static void Validate(GachaProject project)
    {
        if (project.TotalDraws < 0) throw new ArgumentException("総ガチャ回数は0以上にしてください。");
        if (project.Categories.Count == 0) throw new ArgumentException("カテゴリを1件以上追加してください。");
        foreach (var c in project.Categories)
        {
            if (string.IsNullOrWhiteSpace(c.Name)) throw new ArgumentException("カテゴリ名を入力してください。");
            if (!double.IsFinite(c.ProbabilityPercent) || c.ProbabilityPercent is < 0 or > 100)
                throw new ArgumentException($"「{c.Name}」の設定確率は0～100%にしてください。");
            if (c.ActualCount < 0 || c.ActualCount > project.TotalDraws)
                throw new ArgumentException($"「{c.Name}」の排出数は0～総ガチャ回数にしてください。");
        }
    }

    public CategoryStatistics CalculateOne(string name, double probability, int count, int draws)
    {
        double expected = draws * probability;
        bool validAggregate = probability <= 1 && count <= draws;
        double tail = !validAggregate ? double.NaN : count < expected ? BinomialCdf(draws, probability, count) : BinomialSurvival(draws, probability, count);
        return new CategoryStatistics
        {
            Name = name, Probability = probability, ObservedProbability = draws == 0 ? 0 : (double)count / draws,
            ExpectedCount = expected, ActualCount = count, TailProbability = tail, Evaluation = validAggregate ? Evaluate(tail) : "集計値を確認"
        };
    }

    public static string Evaluate(double tail) => tail >= NormalThreshold ? "通常の範囲" :
        tail >= SlightThreshold ? "やや珍しい" : tail >= RareThreshold ? "かなり珍しい" : "非常に珍しい";

    public static double BinomialCdf(int n, double p, int k)
    {
        if (k < 0) return 0;
        if (k >= n || p == 0) return 1;
        if (p == 1) return 0;
        return RegularizedBeta(n - k, k + 1, 1 - p);
    }

    public static double BinomialSurvival(int n, double p, int k)
    {
        if (k <= 0) return 1;
        if (k > n || p == 0) return 0;
        if (p == 1) return 1;
        return RegularizedBeta(k, n - k + 1, p);
    }

    // 正則化不完全ベータ関数を連分数で評価し、希少事象でも桁落ちを抑える。
    private static double RegularizedBeta(double a, double b, double x)
    {
        if (x <= 0) return 0;
        if (x >= 1) return 1;
        double factor = Math.Exp(LogGamma(a + b) - LogGamma(a) - LogGamma(b) + a * Math.Log(x) + b * Math.Log(1 - x));
        double result = x < (a + 1) / (a + b + 2)
            ? factor * BetaFraction(a, b, x) / a
            : 1 - factor * BetaFraction(b, a, 1 - x) / b;
        return Math.Clamp(result, 0, 1);
    }

    private static double BetaFraction(double a, double b, double x)
    {
        const double tiny = 1e-300;
        double c = 1, d = 1 - (a + b) * x / (a + 1);
        if (Math.Abs(d) < tiny) d = tiny;
        d = 1 / d;
        double result = d;
        for (int m = 1; m <= 10000; m++)
        {
            double aa = m * (b - m) * x / ((a + 2 * m - 1) * (a + 2 * m));
            d = 1 + aa * d; if (Math.Abs(d) < tiny) d = tiny;
            c = 1 + aa / c; if (Math.Abs(c) < tiny) c = tiny;
            d = 1 / d; result *= d * c;
            aa = -(a + m) * (a + b + m) * x / ((a + 2 * m) * (a + 2 * m + 1));
            d = 1 + aa * d; if (Math.Abs(d) < tiny) d = tiny;
            c = 1 + aa / c; if (Math.Abs(c) < tiny) c = tiny;
            d = 1 / d;
            double delta = d * c; result *= delta;
            if (Math.Abs(delta - 1) < 3e-14) return result;
        }
        throw new ArithmeticException("二項分布の計算が収束しませんでした。");
    }

    private static double LogGamma(double z)
    {
        double[] coefficients = [0.99999999999980993, 676.5203681218851, -1259.1392167224028,
            771.32342877765313, -176.61502916214059, 12.507343278686905,
            -0.13857109526572012, 9.9843695780195716e-6, 1.5056327351493116e-7];
        if (z < 0.5) return Math.Log(Math.PI) - Math.Log(Math.Sin(Math.PI * z)) - LogGamma(1 - z);
        z -= 1;
        double sum = coefficients[0];
        for (int i = 1; i < coefficients.Length; i++) sum += coefficients[i] / (z + i);
        double t = z + 7.5;
        return 0.5 * Math.Log(2 * Math.PI) + (z + 0.5) * Math.Log(t) - t + Math.Log(sum);
    }
}
