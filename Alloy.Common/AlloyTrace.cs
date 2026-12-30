using System.Diagnostics.Tracing;

namespace Alloy.Common;

/// <summary>
/// Writes start/stop trace events for timing sections of a frame, using enum values as event names.
/// Recommended usage is to wrap the work in a <c>using</c> with <see cref="Measure{T}(T)"/>,
/// so the stop event is always written:
/// <code>
/// using (AlloyTrace.Measure(ExampleEvents.Update)) {
///     // update work
/// }
/// </code>
/// </summary>
/// <remarks>
/// Each enum type gets its own <see cref="EventSource"/>, named after the enum's
/// <see cref="Type.FullName"/>. For example, <c>ExampleEvents</c> in the <c>Alloy.Common</c>
/// namespace is traced as <c>Alloy.Common.ExampleEvents</c>:
/// <code>dotnet-trace collect -p &lt;pid&gt; --providers Alloy.Common.ExampleEvents</code>
/// Renaming the enum or changing its namespace changes the source name.
/// Nothing is written unless a listener is attached.
/// </remarks>
public static class AlloyTrace {

    /// <summary>
    /// Writes a start event for <paramref name="id"/>, then a matching stop event when the returned scope is disposed.
    /// The event source name is the <see cref="Type.FullName"/> of <typeparamref name="T"/>,
    /// such as <c>Alloy.Common.ExampleEvents</c>.
    /// </summary>
    /// <typeparam name="T">The enum that defines the events. Its full name is the event source name.</typeparam>
    /// <param name="id">The event to measure. Its member name is used as the event name.</param>
    /// <returns>A scope to use in a <c>using</c> statement or declaration.</returns>
    /// <example>
    /// <code>
    /// using (AlloyTrace.Measure(ExampleEvents.Update)) {
    ///     // update work
    /// }
    /// </code>
    /// </example>
    public static Scope<T> Measure<T>(T id) where T : struct, Enum => new(id);

    public readonly ref struct Scope<T> where T : struct, Enum {

        private readonly T _id;
        private readonly bool _active;

        internal Scope(T id) {
            _id = id;
            _active = ScopeSource<T>.Log.IsEnabled();
            if (_active) {
                ScopeSource<T>.Write(id, EventOpcode.Start);
            }
        }

        public void Dispose() {
            if (_active) {
                ScopeSource<T>.Write(_id, EventOpcode.Stop);
            }
        }
    }
    
    private static class ScopeSource<T> where T : struct, Enum {

        internal static readonly EventSource Log = new(typeof(T).FullName!);

        // Only made once, new strings for every event were most of the garbage in a trace
        private static readonly Dictionary<T, string> StartNames = CreateNames(EventOpcode.Start);
        private static readonly Dictionary<T, string> StopNames = CreateNames(EventOpcode.Stop);

        private static Dictionary<T, string> CreateNames(EventOpcode opcode) => Enum.GetValues<T>().ToDictionary(id => id, id => $"{id}{opcode}");

        internal static void Write(T id, EventOpcode opcode) => Log.Write((opcode == EventOpcode.Start ? StartNames : StopNames)[id], new EventSourceOptions { Level = EventLevel.Informational });
    }
}