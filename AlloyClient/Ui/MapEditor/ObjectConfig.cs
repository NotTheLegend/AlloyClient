using System.Linq;

namespace AlloyClient.Ui.MapEditor;

/// <summary> The settings of an object, like "size:150;name:Bob". Older maps only have the name, without anything before it </summary>
public static class ObjectConfig {

    private const string NameSetting = "name:";
    private const string SizeSetting = "size:";

    private static string Find(string config, string setting) => config?.Split(';').FirstOrDefault(part => part.StartsWith(setting))?[setting.Length..];

    public static string GetName(string config) {
        if (string.IsNullOrEmpty(config)) {
            return null;
        }

        return config.Contains(':') ? Find(config, NameSetting) : config;
    }

    /// <returns> 0 when it doesn't have its own </returns>
    public static int GetSize(string config) => int.TryParse(Find(config, SizeSetting), out var size) ? size : 0;

    public static string WithName(string config, string name) {
        var parts = string.IsNullOrEmpty(config) || !config.Contains(':') ? [] : config.Split(';').Where(part => part != "" && !part.StartsWith(NameSetting)).ToList();
        if (!string.IsNullOrEmpty(name)) {
            parts.Add(NameSetting + name.Replace(';', ' '));
        }

        return parts.Count == 0 ? null : string.Join(';', parts);
    }
}
