using System.Globalization;
using System.IO;
using System.Runtime;
using AlloyClient.Logging;
using Microsoft.Extensions.Logging;

namespace AlloyClient;

public static class Program {
    
    private static readonly ILogger Log = ILogger.CreateLogger(nameof(Program));

    public static void Main() {
        Directory.SetCurrentDirectory(AppContext.BaseDirectory); // the content is loaded from there, and shortcuts can start it from anywhere

        Log.Log(LogLevel.Information, "Starting Game...");
        
        AppDomain.CurrentDomain.ProcessExit += OnProcessExit;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        CultureInfo.CurrentCulture = CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture; // the other threads too
        GCSettings.LatencyMode = GCLatencyMode.SustainedLowLatency;

        Settings.LoadSettings();
        
        var game = new Main();
        game.Run();
    }
    
    private static void OnProcessExit(object sender, EventArgs e) {
        Settings.SaveSettings();
    }

    private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e) {
        CrashLog.Show(e.ExceptionObject);
        Settings.SaveSettings();
    }
}