using GachaProbabilityTool.Models;
using GachaProbabilityTool.Services;
using Microsoft.AspNetCore.Http.Features;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    WebRootPath = Path.Combine(AppContext.BaseDirectory, "wwwroot")
});
builder.WebHost.UseUrls("http://127.0.0.1:5187");
var app = builder.Build();
var statistics = new StatisticsService();
var jev = new JevApiService();

app.Use(async (context, next) =>
{
    context.Response.Headers.CacheControl = "no-store";
    if (context.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } sizeFeature)
        sizeFeature.MaxRequestBodySize = 1024 * 1024;
    await next();
});
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapPost("/api/calculate", (GachaProject project) =>
{
    try
    {
        var report = statistics.Calculate(project);
        return Results.Ok(new
        {
            categories = report.Categories.Select(ToDto),
            wanted = report.Wanted is null ? null : ToDto(report.Wanted),
            groups = report.Groups.Select(ToDto),
            report.TotalProbabilityPercent, report.TotalActualCount
        });
    }
    catch (ArgumentException ex) { return Results.BadRequest(new { error = ex.Message }); }
    catch (ArithmeticException ex) { return Results.Problem(ex.Message, statusCode: 422); }
});

app.MapPost("/api/jev", async (JevRequest input, CancellationToken cancellationToken) =>
{
    try
    {
        if (input.Project is null) return Results.BadRequest(new { error = "入力データがありません。" });
        var report = statistics.Calculate(input.Project);
        var result = await jev.AnalyzeAsync(new JevSettings
        {
            ApiUrl = "https://api.typesafe.ai/v1/systemone",
            ApiKey = input.ApiKey ?? ""
        }, input.Project, report, cancellationToken);
        return Results.Ok(result);
    }
    catch (ArgumentException ex) { return Results.BadRequest(new { error = ex.Message }); }
    catch (TimeoutException ex) { return Results.Problem(ex.Message, statusCode: 504); }
    catch (HttpRequestException ex) { return Results.Problem(ex.Message, statusCode: 502); }
    catch (InvalidDataException ex) { return Results.Problem(ex.Message, statusCode: 502); }
});

app.Run();

static object ToDto(CategoryStatistics stat) => new
{
    stat.Name, stat.Probability, stat.ObservedProbability, stat.ExpectedCount, stat.ActualCount,
    stat.Difference, stat.DifferenceRate,
    TailProbability = double.IsFinite(stat.TailProbability) ? stat.TailProbability : (double?)null,
    stat.Evaluation
};

public sealed record JevRequest(GachaProject? Project, string? ApiKey);
