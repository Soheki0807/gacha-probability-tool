using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using GachaProbabilityTool.Models;

namespace GachaProbabilityTool.Services;

public sealed class JevApiService
{
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(30) };
    public static readonly IReadOnlyDictionary<string, string> Questions = new Dictionary<string, string>
    {
        ["overallValid"] = "統計計算結果を踏まえ、全体の排出結果は設定確率から見て妥当な範囲ですか。数学的確率を再計算せず、提供された片側確率を参照してください。",
        ["categoryBias"] = "特定のカテゴリに注意すべき不自然な偏りがありますか。提供された統計結果を参照してください。",
        ["wantedUnderperforming"] = "欲しい対象の合計が設定確率に対して下振れしていますか。欲しい対象がない場合はいいえと答えてください。",
        ["topGroupNormal"] = "グループ別の結果は概ね設定確率の範囲内ですか。グループがない場合は判断できないためいいえと答えてください。",
        ["randomVariance"] = "観測された偏りは偶然のランダムな変動として説明可能ですか。",
        ["needMoreSamples"] = "現在の試行数では判断が難しく、追加試行が必要ですか。"
    };

    public async Task TestConnectionAsync(JevSettings settings, CancellationToken cancellationToken = default)
    {
        var payload = new { state = new { purpose = "API接続テスト" }, model = "jev-latest", questions = new { connection = new { type = "noul", instructions = "これはAPI接続テストですか。" } } };
        using var response = await SendAsync(settings, payload, cancellationToken);
        using var json = await ParseAsync(response, cancellationToken);
        if (!json.RootElement.TryGetProperty("answers", out var answers) || !answers.TryGetProperty("connection", out _))
            throw new InvalidDataException("Jevの応答に接続テスト結果がありません。");
    }

    public async Task<JevAnalysisResult> AnalyzeAsync(JevSettings settings, GachaProject project, StatisticsReport report, CancellationToken cancellationToken = default)
    {
        var state = new
        {
            gachaName = project.GachaName, totalDraws = project.TotalDraws,
            note = "数学計算はアプリ側で実施済み。各片側確率は観測数以下または以上になる二項分布の確率。AIのNoul値は数学的確率ではない。",
            categories = project.Categories.Zip(report.Categories, (category, stat) => new
            {
                name = category.Name, group = category.GroupName, wanted = category.Wanted,
                settingProbability = stat.Probability, actualCount = stat.ActualCount,
                expectedCount = stat.ExpectedCount, observedProbability = stat.ObservedProbability,
                difference = stat.Difference, differenceRate = stat.DifferenceRate,
                tailProbability = double.IsFinite(stat.TailProbability) ? stat.TailProbability : (double?)null, statisticalEvaluation = stat.Evaluation
            }),
            wantedSummary = ToSummary(report.Wanted),
            groups = report.Groups.Select(ToSummary),
            probabilityTotal = report.TotalProbabilityPercent / 100,
            actualCountTotal = report.TotalActualCount
        };
        var questions = Questions.ToDictionary(q => q.Key, q => new { type = "noul", instructions = q.Value });
        using var response = await SendAsync(settings, new { state, model = "jev-latest", questions }, cancellationToken);
        using var json = await ParseAsync(response, cancellationToken);
        if (!json.RootElement.TryGetProperty("answers", out var answers)) throw new InvalidDataException("Jevの応答にanswersがありません。");
        var result = new JevAnalysisResult { CalculatedAt = DateTimeOffset.Now };
        foreach (var key in Questions.Keys)
        {
            if (!answers.TryGetProperty(key, out var item) || !item.TryGetProperty("noul", out var value) || !value.TryGetDouble(out double score) || !double.IsFinite(score) || score is < 0 or > 1)
                throw new InvalidDataException($"Jevの応答に有効な {key} がありません。");
            result.Scores[key] = score;
        }
        return result;
    }

    private static object? ToSummary(CategoryStatistics? stat) => stat is null ? null : new
    {
        name = stat.Name, settingProbability = stat.Probability, expectedCount = stat.ExpectedCount,
        actualCount = stat.ActualCount, observedProbability = stat.ObservedProbability,
        difference = stat.Difference, differenceRate = stat.DifferenceRate,
        tailProbability = double.IsFinite(stat.TailProbability) ? stat.TailProbability : (double?)null, statisticalEvaluation = stat.Evaluation
    };

    private static async Task<HttpResponseMessage> SendAsync(JevSettings settings, object payload, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(settings.ApiKey)) throw new ArgumentException("APIキーが未設定です。Jev API設定を開いてください。");
        if (!Uri.TryCreate(settings.ApiUrl, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            throw new ArgumentException("API URLには有効なHTTPS URLを設定してください。");
        for (int attempt = 0; ; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, uri) { Content = JsonContent.Create(payload) };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
            try
            {
                var response = await Client.SendAsync(request, cancellationToken);
                if ((response.StatusCode == HttpStatusCode.TooManyRequests || (int)response.StatusCode == 529) && attempt < 2)
                {
                    response.Dispose();
                    await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt + 1)), cancellationToken);
                    continue;
                }
                if (!response.IsSuccessStatusCode)
                {
                    string message = response.StatusCode == HttpStatusCode.Unauthorized ? "APIキーを確認してください。" :
                        response.StatusCode == HttpStatusCode.UnprocessableEntity ? "Jevへ送信したデータの形式を確認してください。" : "Jev側APIエラーです。";
                    string detail = await response.Content.ReadAsStringAsync(cancellationToken);
                    response.Dispose();
                    throw new HttpRequestException($"Jev APIへの接続に失敗しました。HTTP {(int)response.StatusCode} {response.ReasonPhrase}\n{message}\n{detail[..Math.Min(detail.Length, 400)]}");
                }
                return response;
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException("Jev APIへの通信がタイムアウトしました。接続を確認してください。");
            }
            catch (HttpRequestException ex) when (ex.StatusCode is null && !ex.Message.StartsWith("Jev APIへの接続"))
            {
                throw new HttpRequestException("Jev APIに接続できません。インターネット接続とAPI URLを確認してください。", ex);
            }
        }
    }

    private static async Task<JsonDocument> ParseAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try { return JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken)); }
        catch (JsonException ex) { throw new InvalidDataException("Jevの応答JSONを解析できません。", ex); }
    }
}
