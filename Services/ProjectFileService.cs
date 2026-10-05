using System.Text.Json;
using GachaProbabilityTool.Models;

namespace GachaProbabilityTool.Services;

public sealed class ProjectFileService
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true };

    public Task SaveAsync(string path, GachaProject project)
    {
        StatisticsService.Validate(project);
        File.WriteAllText(path, JsonSerializer.Serialize(project, Options));
        return Task.CompletedTask;
    }

    public async Task<GachaProject> LoadAsync(string path)
    {
        await using var file = File.OpenRead(path);
        var project = await JsonSerializer.DeserializeAsync<GachaProject>(file, Options) ?? throw new InvalidDataException("ガチャデータが空です。");
        if (project.Version != 1) throw new InvalidDataException($"対応していないファイルバージョン: {project.Version}");
        if (project.Categories is null) throw new InvalidDataException("カテゴリがありません。");
        StatisticsService.Validate(project);
        return project;
    }
}
