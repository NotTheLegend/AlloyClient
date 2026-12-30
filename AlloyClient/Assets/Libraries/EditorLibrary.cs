using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Xml.Linq;
using AlloyClient.Logging;
using AlloyClient.Ui.MapEditor;
using Microsoft.Extensions.Logging;

namespace AlloyClient.Assets.Libraries;

/// <summary> The whole xml of everything that can be on a map. The game doesn't keep it, so it's only loaded for the editor </summary>
public static class EditorLibrary {

    private static readonly ILogger Logger = ILogger.CreateLogger(nameof(EditorLibrary));

    private static Task<Dictionary<(DrawType, ushort), (XElement Xml, string File)>> _loading;

    public static void Load() => _loading ??= Task.Run(ReadFiles);

    /// <summary> Null when it doesn't exist, or while they're still loading </summary>
    public static XElement GetXml(DrawType type, ushort element) => IsLoaded && _loading.Result.TryGetValue((type, element), out var found) ? found.Xml : null;

    /// <summary> The name of the file it's in without the extension, same as <see cref="GetXml"/> </summary>
    public static string GetFile(DrawType type, ushort element) => IsLoaded && _loading.Result.TryGetValue((type, element), out var found) ? found.File : null;

    public static bool IsLoaded => _loading is { IsCompletedSuccessfully: true };

    private static Dictionary<(DrawType, ushort), (XElement, string)> ReadFiles() {
        var elements = new Dictionary<(DrawType, ushort), (XElement, string)>();
        foreach (var file in Directory.GetFiles("Content/Xmls", "*.xml")) {
            try {
                foreach (var xml in XElement.Parse(File.ReadAllText(file)).Elements()) {
                    DrawType? type = xml.Name.LocalName switch {
                        "Ground" => DrawType.Ground,
                        "Object" => DrawType.Objects,
                        "Region" => DrawType.Regions,
                        _ => null
                    };

                    if (type != null) {
                        elements.TryAdd((type.Value, xml.GetAttribute<ushort>("type")), (xml, Path.GetFileNameWithoutExtension(file)));
                    }
                }
            } catch (Exception e) { // the others are still useful
                Logger.Error($"Failed to read {file}", e);
            }
        }

        return elements;
    }
}
