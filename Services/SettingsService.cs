using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using GachaProbabilityTool.Models;

namespace GachaProbabilityTool.Services;

public sealed class SettingsService
{
    private readonly string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GachaProbabilityTool", "settings.json");
    private sealed class StoredSettings
    {
        public string ApiUrl { get; set; } = "https://api.typesafe.ai/v1/systemone";
        public string? EncryptedApiKey { get; set; }
    }

    public JevSettings Load()
    {
        if (!File.Exists(path)) return new JevSettings { ApiUrl = "https://api.typesafe.ai/v1/systemone" };
        var stored = JsonSerializer.Deserialize<StoredSettings>(File.ReadAllText(path)) ?? throw new InvalidDataException("API設定を読み込めません。");
        return new JevSettings
        {
            ApiUrl = stored.ApiUrl,
            ApiKey = string.IsNullOrEmpty(stored.EncryptedApiKey) ? "" : Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(stored.EncryptedApiKey), null, DataProtectionScope.CurrentUser))
        };
    }

    public void Save(JevSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var stored = new StoredSettings
        {
            ApiUrl = settings.ApiUrl.Trim(),
            EncryptedApiKey = string.IsNullOrEmpty(settings.ApiKey) ? null : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(settings.ApiKey), null, DataProtectionScope.CurrentUser))
        };
        File.WriteAllText(path, JsonSerializer.Serialize(stored, new JsonSerializerOptions { WriteIndented = true }));
    }
}
