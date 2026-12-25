using System.Diagnostics;
using System.Runtime.InteropServices;
using Alloy.Common;
using Alloy.Engine.Utils;
using Microsoft.Extensions.Logging;
using OpenTK.Graphics;
using OpenTK.Platform;

namespace Alloy.Engine;

public abstract class GameWindow {
    
    private static ILogger _logger;

    private readonly ISystemConfig _systemConfig;
    
    public readonly WindowHandle Window;
    public readonly OpenGLContextHandle Context;

    protected double TargetFrameTime = 1000d / 60;
    
    private bool _exitFlag;
    internal bool IsExiting => _exitFlag;

    protected GameWindow(Version openglVersion, ILoggerFactory logFactory, LogLevel minOpenTkLogLevel = LogLevel.Warning) {
        _logger = logFactory.CreateLogger(nameof(GameWindow));
        
        _systemConfig = ISystemConfig.Create(this);
        _systemConfig.SetLogger(logFactory);
        
        var options = new ToolkitOptions {
            FeatureFlags = ToolkitFlags.EnableOpenGL,
            Logger = new CustomLogger(logFactory.CreateLogger(nameof(Toolkit)), minOpenTkLogLevel)
        };
        
        Toolkit.Init(options);
        
        var hints = new OpenGLGraphicsApiHints {
            Version = openglVersion
        };

        if (!TryCreateContext(hints, out Window, out Context)) {
            _exitFlag = true;
            return;
        }
        
        Toolkit.OpenGL.SetCurrentContext(Context);
        GLLoader.LoadBindings(Toolkit.OpenGL.GetBindingsContext(Context));
        
        EnableDebugOutput();
        
        Toolkit.Event.EventRaised += HandleEvents;
    }

    protected virtual void Initialize() { }
    
    protected virtual void LoadContent() { }

    protected abstract void Update(GameTime gameTime);
    
    protected abstract void Draw(GameTime gameTime);
    
    protected void Exit() => _exitFlag = true;
    
    protected virtual void Stop() { }

    protected abstract void HandleEvents(EventArgs args);

    public void Run() {
        if (_exitFlag) { // context creation failed
            return;
        }

        using (new TimedScope(_logger, null, "Initialize took {0}")) {
            Initialize();
        }
        
        using (new TimedScope(_logger, null, "LoadContent took {0}")) {
            LoadContent();
        }

        _systemConfig.Initialize();

        _previousTicks = Stopwatch.GetTimestamp();
        _totalMs = 0d;

        try {
            while (true) {
                FrameEvents.Log.FrameStart();
                
                FrameEvents.Log.EventStart();
                Toolkit.Window.ProcessEvents(false);
                _systemConfig.GetPendingException()?.Throw();
                FrameEvents.Log.EventStop();

                if (_exitFlag) {
                    break;
                }

                Tick();
            }
        } finally {
            _systemConfig.Dispose();
        }

        Stop();
        
        Toolkit.OpenGL.DestroyContext(Context);
        Toolkit.Window.Destroy(Window);
    }
    
    private static readonly double ClockFrequency = 1000d / Stopwatch.Frequency;
    private long _previousTicks;
    private double _totalMs;
    
    internal void Tick() {
        var currentTicks = Stopwatch.GetTimestamp();
        var deltaMs = (currentTicks - _previousTicks) * ClockFrequency;
        _previousTicks = currentTicks;
        _totalMs += deltaMs;

        var gameTime = new GameTime(_totalMs, deltaMs);

        FrameEvents.Log.UpdateStart();
        Update(gameTime);
        FrameEvents.Log.UpdateStopDrawStart();
        Draw(gameTime);
        FrameEvents.Log.DrawStop();

        FrameEvents.Log.SwapStart();
        Toolkit.OpenGL.SwapBuffers(Context);
        FrameEvents.Log.SwapStop();
        
        if (TargetFrameTime > 0) {
            FrameEvents.Log.VsyncStart();
            var workMs = (Stopwatch.GetTimestamp() - currentTicks) * ClockFrequency;
            var remainingMs = TargetFrameTime - workMs;
            if (remainingMs > 0) {
                OpenTK.Core.Utils.AccurateSleep(remainingMs / 1000.0d, 2);
            }
        }
        FrameEvents.Log.FrameStop();
    }

    private static bool TryCreateContext(OpenGLGraphicsApiHints hints, out WindowHandle window, out OpenGLContextHandle context) {
        window = Toolkit.Window.Create(hints);
        context = null;
        
        try {
            context = Toolkit.OpenGL.CreateFromWindow(window);
        } catch {
            Toolkit.Dialog.ShowMessageBox(window, "OpenGL creation failure", $"Application requires a minimum opengl version of {hints.Version.Major}.{hints.Version.Minor}", MessageBoxType.Information);
            return false;
        }

        return true;
    }

    [Conditional("DEBUG")]
    private static void EnableDebugOutput() {
        GL.DebugMessageCallback(OnDebugMessage, nint.Zero);
        GL.DebugMessageControl(DebugSource.DebugSourceApi, DebugType.DebugTypeOther, DebugSeverity.DontCare, 1, [131185], false);
        GL.Enable(EnableCap.DebugOutput);
        GL.Enable(EnableCap.DebugOutputSynchronous);
    }
    
    private static void OnDebugMessage(DebugSource source, DebugType type, uint id, DebugSeverity severity, int length, nint pmessage, nint userParam) {
        var message = Marshal.PtrToStringAnsi(pmessage, length);
        _logger.Log(LogLevel.Warning, "[{0} source={1} type={2} id={3}] {4}", severity, source, type, id, message);
    }
}