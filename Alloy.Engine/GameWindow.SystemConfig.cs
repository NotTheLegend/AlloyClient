using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Extensions.Logging;
using OpenTK.Platform;
using OpenTK.Platform.Native.Windows;

namespace Alloy.Engine;

internal interface ISystemConfig {

    public static ISystemConfig Create(GameWindow game) {
        if (OperatingSystem.IsWindows()) {
            return new WindowsSystemConfig(game);
        }

        return new DefaultSystemConfig();
    }

    public void SetLogger(ILoggerFactory logFactory);

    public void Initialize();

    public void Dispose();
    
    public ExceptionDispatchInfo GetPendingException();
}

internal sealed class DefaultSystemConfig : ISystemConfig {

    public void SetLogger(ILoggerFactory logFactory) { }

    public void Initialize() { }

    public void Dispose() { }

    public ExceptionDispatchInfo GetPendingException() => null;
}

[SupportedOSPlatform("windows")]
internal sealed partial class WindowsSystemConfig(GameWindow game) : ISystemConfig {

    private const int GwlpWndProc = -4;
    private const uint WmTimer = 0x0113;
    private const uint WmNcLButtonDown = 0x00A1;
    private const uint WmMouseMove = 0x0200;
    private const uint WmEnterMenuLoop = 0x0211;
    private const uint WmExitMenuLoop = 0x0212;
    private const uint WmEnterSizeMove = 0x0231;
    private const uint WmExitSizeMove = 0x0232;
    private const nint HtCaption = 2;
    private const nuint ModalTimerId = 0xA110;

    // the window proc has to be static, so it reaches the hooked config through this
    private static WindowsSystemConfig _hooked;

    private ILogger _logger;
    private nint _hwnd;
    private nint _originalWndProc;
    private bool _inModalLoop;
    private bool _inModalFrame;
    private ExceptionDispatchInfo _pendingException;

    public void SetLogger(ILoggerFactory logFactory) {
        _logger = logFactory.CreateLogger(nameof(WindowsSystemConfig));
    }

    public void Initialize() {
        TimeBeginPeriod(1);
        HookModalLoop();
    }

    public void Dispose() {
        UnhookModalLoop();
        TimeEndPeriod(1);
    }

    public ExceptionDispatchInfo GetPendingException() {
        var exception = _pendingException;
        _pendingException = null;
        return exception;
    }

    private unsafe void HookModalLoop() {
        if (Toolkit.Window is not WindowComponent windows) {
            _logger?.LogWarning("Window component isn't the native Windows one, the game will freeze while moving the window");
            return;
        }

        _hwnd = windows.GetHWND(game.Window);
        _hooked = this;
        _originalWndProc = SetWindowLongPtrW(_hwnd, GwlpWndProc, (nint)(delegate* unmanaged<nint, uint, nint, nint, nint>)&ModalWndProc);
        if (_originalWndProc == 0) {
            _logger?.LogWarning("Failed to subclass the window proc ({0}), the game will freeze while moving the window", Marshal.GetLastPInvokeError());
            _hooked = null;
        }
    }

    private void UnhookModalLoop() {
        if (_originalWndProc == 0) {
            return;
        }

        KillTimer(_hwnd, ModalTimerId);
        SetWindowLongPtrW(_hwnd, GwlpWndProc, _originalWndProc);
        _originalWndProc = 0;
        _hooked = null;
    }

    [UnmanagedCallersOnly]
    private static nint ModalWndProc(nint hwnd, uint msg, nint wParam, nint lParam) {
        var config = _hooked;

        switch (msg) {
            case WmNcLButtonDown when wParam == HtCaption:
                if (GetCursorPos(out var point) && ScreenToClient(hwnd, ref point)) {
                    PostMessageW(hwnd, WmMouseMove, 0, (nint)(uint)((point.X & 0xFFFF) | (point.Y << 16)));
                }

                break;

            case WmEnterSizeMove:
            case WmEnterMenuLoop:
                config._inModalLoop = true;
                SetTimer(hwnd, ModalTimerId, 1, 0); // clamped up to USER_TIMER_MINIMUM, RunFrame's sleep does the pacing
                break;

            case WmExitSizeMove:
            case WmExitMenuLoop:
                config._inModalLoop = false;
                KillTimer(hwnd, ModalTimerId);
                break;

            case WmTimer when wParam == (nint)ModalTimerId:
                if (config._inModalLoop) {
                    config.RunFrame();
                }

                return 0;
        }

        return CallWindowProcW(config._originalWndProc, hwnd, msg, wParam, lParam);
    }

    private void RunFrame() {
        if (game.IsExiting || _inModalFrame || _pendingException != null) {
            return;
        }

        // exceptions can't unwind through native code, so hold on to it and throw once back in the main loop
        _inModalFrame = true;
        try {
            FrameEvents.Log.FrameStart();
            game.Tick();
        } catch (Exception e) {
            _pendingException = ExceptionDispatchInfo.Capture(e);
        } finally {
            _inModalFrame = false;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point {
        public int X;
        public int Y;
    }

    [LibraryImport("kernel32", SetLastError = true)]
    private static partial nint SetThreadAffinityMask(nint hThread, nint dwThreadAffinityMask);

    [LibraryImport("kernel32")]
    private static partial nint GetCurrentThread();

    [LibraryImport("winmm.dll", EntryPoint = "timeBeginPeriod")]
    private static partial uint TimeBeginPeriod(uint ms);

    [LibraryImport("winmm.dll", EntryPoint = "timeEndPeriod")]
    private static partial uint TimeEndPeriod(uint ms);

    [LibraryImport("user32", SetLastError = true)]
    private static partial nint SetWindowLongPtrW(nint hWnd, int nIndex, nint dwNewLong);

    [LibraryImport("user32")]
    private static partial nint CallWindowProcW(nint lpPrevWndFunc, nint hWnd, uint msg, nint wParam, nint lParam);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PostMessageW(nint hWnd, uint msg, nint wParam, nint lParam);

    [LibraryImport("user32")]
    private static partial nuint SetTimer(nint hWnd, nuint nIdEvent, uint uElapse, nint lpTimerFunc);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool KillTimer(nint hWnd, nuint uIdEvent);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetCursorPos(out Point lpPoint);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ScreenToClient(nint hWnd, ref Point lpPoint);
}
