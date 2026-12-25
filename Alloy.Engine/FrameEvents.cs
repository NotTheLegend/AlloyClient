//#define FRAME_EVENTS // frame tags for dotnet-trace, needs --providers Alloy-Frames

using System.Diagnostics;
using System.Diagnostics.Tracing;

namespace Alloy.Engine;

[EventSource(Name = "Alloy-Frames")]
internal sealed class FrameEvents : EventSource {

    public static readonly FrameEvents Log = new();

    [Event(1)] public void FrameStart() => Write(1);
    [Event(2)] public void FrameStop() => Write(2);
    [Event(3)] public void EventStart() => Write(3);
    [Event(4)] public void EventStop() => Write(4);
    [Event(5)] public void UpdateStart() => Write(5);
    [Event(6)] public void UpdateStopDrawStart() => Write(6);
    [Event(7)] public void DrawStop() => Write(7);
    [Event(8)] public void SwapStart() => Write(8);
    [Event(9)] public void SwapStop() => Write(9);
    [Event(10)] public void VsyncStart() => Write(10);

    [NonEvent, Conditional("FRAME_EVENTS")]
    private void Write(int id) => WriteEvent(id);
}
