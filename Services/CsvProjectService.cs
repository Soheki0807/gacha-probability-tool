using System.Globalization;
using System.Text;
using GachaProbabilityTool.Models;
using Microsoft.VisualBasic.FileIO;

namespace GachaProbabilityTool.Services;

public sealed class CsvProjectService
{
    private static readonly string[] Header =
        ["gachaName", "totalDraws", "name", "probabilityPercent", "actualCount", "wanted", "groupName"];

    public string Serialize(GachaProject project)
    {
        StatisticsService.Validate(project);
        var lines = new List<string> { string.Join(',', Header) };
        foreach (var category in project.Categories)
        {
            string[] fields =
            [
                project.GachaName, project.TotalDraws.ToString(CultureInfo.InvariantCulture), category.Name,
                category.ProbabilityPercent.ToString("R", CultureInfo.InvariantCulture),
                category.ActualCount.ToString(CultureInfo.InvariantCulture),
                category.Wanted ? "true" : "false", category.GroupName
            ];
            lines.Add(string.Join(',', fields.Select(Escape)));
        }
        return string.Join("\r\n", lines) + "\r\n";
    }

    public GachaProject Deserialize(string csv)
    {
        using var reader = new StringReader(csv.TrimStart('\uFEFF'));
        using var parser = new TextFieldParser(reader) { TextFieldType = FieldType.Delimited, HasFieldsEnclosedInQuotes = true };
        parser.SetDelimiters(",");
        var header = parser.ReadFields();
        if (header is null || !header.SequenceEqual(Header, StringComparer.OrdinalIgnoreCase))
            throw new InvalidDataException($"CSVの先頭行は {string.Join(',', Header)} にしてください。");
        var project = new GachaProject();
        int rowNumber = 1;
        while (!parser.EndOfData)
        {
            rowNumber++;
            string[] fields;
            try { fields = parser.ReadFields() ?? []; }
            catch (MalformedLineException ex) { throw new InvalidDataException($"CSVの{rowNumber}行目の引用符を確認してください。", ex); }
            if (fields.Length != Header.Length) throw new InvalidDataException($"CSVの{rowNumber}行目は{Header.Length}列にしてください。");
            if (!int.TryParse(fields[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int draws) || draws < 0)
                throw new InvalidDataException($"CSVの{rowNumber}行目のtotalDrawsは0以上の整数にしてください。");
            if (!double.TryParse(fields[3], NumberStyles.Float, CultureInfo.InvariantCulture, out double probability))
                throw new InvalidDataException($"CSVの{rowNumber}行目のprobabilityPercentは数値にしてください。");
            if (!int.TryParse(fields[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int count))
                throw new InvalidDataException($"CSVの{rowNumber}行目のactualCountは整数にしてください。");
            bool wanted = fields[5].Trim().ToLowerInvariant() switch
            {
                "true" or "1" or "はい" => true,
                "false" or "0" or "いいえ" => false,
                _ => throw new InvalidDataException($"CSVの{rowNumber}行目のwantedはtrue/falseにしてください。")
            };
            if (project.Categories.Count == 0) { project.GachaName = fields[0]; project.TotalDraws = draws; }
            else if (project.GachaName != fields[0] || project.TotalDraws != draws)
                throw new InvalidDataException($"CSVの{rowNumber}行目のガチャ名または総回数が他の行と一致しません。");
            project.Categories.Add(new GachaCategory
            {
                Name = fields[2], ProbabilityPercent = probability, ActualCount = count,
                Wanted = wanted, GroupName = fields[6]
            });
        }
        StatisticsService.Validate(project);
        return project;
    }

    public void Export(string path, GachaProject project) => File.WriteAllText(path, Serialize(project), new UTF8Encoding(true));
    public GachaProject Import(string path) => Deserialize(File.ReadAllText(path, Encoding.UTF8));

    private static string Escape(string value) => value.IndexOfAny([',', '"', '\r', '\n']) >= 0
        ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
}
