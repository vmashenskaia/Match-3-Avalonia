using System;
using System.IO;
using System.Text.Json;
using Match3.Core.Config;

namespace Match3.UI.Config;

public static class GameConfigLoader
{
    private static readonly JsonSerializerOptions JSON_OPTIONS = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public static GameConfig LoadFromAppDirectory()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "gameconfig.json");
        if (!File.Exists(path))
        {
            return GameConfig.CreateDefault();
        }

        try
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<GameConfig>(json, JSON_OPTIONS)
                   ?? GameConfig.CreateDefault();
        }
        catch
        {
            return GameConfig.CreateDefault();
        }
    }
}
