using GachaProbabilityTool.Models;
using GachaProbabilityTool.Services;

static void Close(double actual, double expected, double tolerance = 1e-10)
{
    if (Math.Abs(actual - expected) > tolerance) throw new Exception($"Expected {expected}, got {actual}");
}

Close(StatisticsService.BinomialCdf(10, .5, 2), 56d / 1024);
Close(StatisticsService.BinomialSurvival(10, .5, 8), 56d / 1024);
Close(StatisticsService.BinomialCdf(500, .003, 1), Math.Pow(.997, 500) + 500 * .003 * Math.Pow(.997, 499), 1e-9);
Close(StatisticsService.BinomialCdf(10, 0, 0), 1);
Close(StatisticsService.BinomialSurvival(10, 1, 10), 1);
Close(StatisticsService.BinomialSurvival(10, 0, 1), 0);

var project = new GachaProject
{
    GachaName = "検証", TotalDraws = 500,
    Categories =
    [
        new() { Name = "A", ProbabilityPercent = .3, ActualCount = 1, Wanted = true, GroupName = "最高レア" },
        new() { Name = "B", ProbabilityPercent = .7, ActualCount = 4, Wanted = true, GroupName = "最高レア" },
        new() { Name = "その他", ProbabilityPercent = 99, ActualCount = 495 }
    ]
};
var report = new StatisticsService().Calculate(project);
Close(report.Wanted!.Probability, .01);
Close(report.Wanted.ExpectedCount, 5);
Close(report.Groups.Single().ExpectedCount, 5);
Close(report.TotalProbabilityPercent, 100);
if (report.TotalActualCount != 500) throw new Exception("Actual total mismatch");

var file = Path.Combine(Path.GetTempPath(), $"gacha-test-{Guid.NewGuid():N}.gacha");
try
{
    var service = new ProjectFileService();
    await service.SaveAsync(file, project);
    var loaded = await service.LoadAsync(file);
    if (loaded.Categories.Count != 3 || loaded.Categories[0].Name != "A") throw new Exception("Roundtrip mismatch");
}
finally { File.Delete(file); }
Console.WriteLine("Statistics and file roundtrip: OK");
