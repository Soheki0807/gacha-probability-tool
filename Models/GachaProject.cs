namespace GachaProbabilityTool.Models;

public sealed class GachaProject
{
    public int Version { get; set; } = 1;
    public string GachaName { get; set; } = "";
    public int TotalDraws { get; set; }
    public List<GachaCategory> Categories { get; set; } = [];
    public JevAnalysisResult? LastJevAnalysis { get; set; }
}

public sealed class GachaCategory
{
    public string Name { get; set; } = "";
    public double ProbabilityPercent { get; set; }
    public int ActualCount { get; set; }
    public bool Wanted { get; set; }
    public string GroupName { get; set; } = "";
}

public sealed class CategoryStatistics
{
    public string Name { get; init; } = "";
    public double Probability { get; init; }
    public double ObservedProbability { get; init; }
    public double ExpectedCount { get; init; }
    public int ActualCount { get; init; }
    public double Difference => ActualCount - ExpectedCount;
    public double? DifferenceRate => ExpectedCount == 0 ? null : Difference / ExpectedCount;
    public double TailProbability { get; init; }
    public string Evaluation { get; init; } = "";
}

public sealed class StatisticsReport
{
    public List<CategoryStatistics> Categories { get; init; } = [];
    public CategoryStatistics? Wanted { get; init; }
    public List<CategoryStatistics> Groups { get; init; } = [];
    public double TotalProbabilityPercent { get; init; }
    public long TotalActualCount { get; init; }
}

public sealed class JevAnalysisResult
{
    public DateTimeOffset CalculatedAt { get; set; }
    public Dictionary<string, double> Scores { get; set; } = [];
    public string? Summary { get; set; }
}

public sealed class JevSettings
{
    public string ApiUrl { get; set; } = "";
    public string ApiKey { get; set; } = "";
}
