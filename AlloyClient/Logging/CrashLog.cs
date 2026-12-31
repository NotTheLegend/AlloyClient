using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace AlloyClient.Logging;

/// <summary> Saves what made the game crash and opens it, so players can send it to the developers </summary>
public static class CrashLog {

    public static void Show(object exception) {
        try {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Settings.LocalFolderName, "crashes");
            Directory.CreateDirectory(folder);

            var now = DateTime.Now;
            var path = Path.Combine(folder, $"crash-{now:yyyy-MM-dd-HH-mm-ss}.txt");
            File.WriteAllText(path, $"""
                Alloy crashed, sorry! Please send this file to the developers and tell them what you were doing.

                Version: {Settings.BuildLabel}
                Time: {now:yyyy-MM-dd HH:mm:ss}
                System: {RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})
                Runtime: {RuntimeInformation.FrameworkDescription}

                {exception}
                """);

            if (!Debugger.IsAttached) {
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); // the game's window can't be trusted to show it
            }
        } catch (Exception e) {
            Console.Error.WriteLine($"Failed to save the crash log: {e}");
        }
    }
}
