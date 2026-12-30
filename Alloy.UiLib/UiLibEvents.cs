namespace Alloy.UiLib;

/// <summary>
/// For <see cref="Common.AlloyTrace"/>, needs <c>--providers Alloy.UiLib.UiLibEvents</c>
/// </summary>
public enum UiLibEvents {

    // Every frame
    EnterFrame, // everything that listens to Event.EnterFrame
    UpdateTree, // state of every object and what's under the mouse
    DrawTree, // includes Flush
    Flush, // upload and draw call, more than one when there's too much for a single batch

    // Only when there's something to do
    Tweens,
    Timers,
    FinishedTasks, // callbacks of web requests and other tasks
    Hover, // MouseOut and MouseOver
    Input, // every window event, includes the listeners of clicks and keys
    Resize, // inside of Input
    
    // Inside of any of the others
    BuildText,
    BuildVector
}
