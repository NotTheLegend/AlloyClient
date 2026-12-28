using System.Collections.Generic;
using System.IO;
using AlloyClient.Logging;
using Microsoft.Extensions.Logging;
using OpenTK.Platform;

namespace AlloyClient.Ui.MapEditor;

/// <summary> The ones of the operating system. Some don't have any, the path has to be typed then </summary>
public static class FileDialogs {

    private static readonly ILogger Logger = ILogger.CreateLogger(nameof(FileDialogs));

    private static string _directory = Directory.GetCurrentDirectory(); // where the last file was

    /// <param name="paths"> Empty when it was cancelled </param>
    /// <returns> False when it couldn't be shown </returns>
    public static bool TryOpen(out List<string> paths) {
        paths = [];
        try {
            var filter = CreateFilter("Maps", MapFile.WMapExtension, MapFile.JsonExtension, MapFile.OldJsonExtension);
            var selected = Toolkit.Dialog.ShowOpenDialog(Main.WindowHandle, "Load map", _directory, [filter], OpenDialogOptions.AllowMultiSelect) ?? [];
            foreach (var path in selected) {
                AddPaths(path, paths);
            }
        } catch (Exception e) { // depends on what's installed
            Logger.Error("Can't show the dialog to open files", e);
            return false;
        }

        if (paths.Count > 0) {
            Remember(paths[0]);
        }

        return true;
    }

    /// <param name="path"> Always has the extension, null when it was cancelled </param>
    /// <returns> False when it couldn't be shown </returns>
    public static bool TrySave(MapModel map, string extension, out string path) {
        path = null;
        try {
            path = Toolkit.Dialog.ShowSaveDialog(Main.WindowHandle, "Save map", _directory, $"{Editor.GetFileName(map.Name)}.{extension}", [CreateFilter("Map", extension)], default);
        } catch (Exception e) {
            Logger.Error("Can't show the dialog to save files", e);
            return false;
        }

        path = path?.Trim('\r', '\n'); // see AddPaths
        if (string.IsNullOrEmpty(path)) {
            path = null;
        } else {
            path = AddExtension(path, extension);
            Remember(path);
        }

        return true;
    }

    /// <summary> OpenTK removes the first letter of the first one on Linux, so that one is there twice </summary>
    private static DialogFileFilter CreateFilter(string name, params string[] extensions) => new(name, $"{extensions[0]};{string.Join(';', extensions)}");

    /// <summary> On Linux it's what zenity printed: it ends with a new line, and more than one file can come together with | between them </summary>
    private static void AddPaths(string output, List<string> paths) {
        var path = output.Trim('\r', '\n');
        if (OperatingSystem.IsLinux() && !File.Exists(path)) {
            paths.AddRange(path.Split(['|', '\n'], StringSplitOptions.RemoveEmptyEntries));
        } else if (path.Length > 0) {
            paths.Add(path);
        }
    }

    /// <summary> What to start with when the path has to be typed </summary>
    public static string GetDefaultPath(string fileName) => Path.Combine(_directory, fileName);

    public static string AddExtension(string path, string extension) => path.EndsWith("." + extension, StringComparison.OrdinalIgnoreCase) ? path : $"{path}.{extension}";

    private static void Remember(string path) => _directory = Path.GetDirectoryName(Path.GetFullPath(path));
}
