using System.Diagnostics;
using System.Linq;
using System.Reflection;

namespace Alloy.UiLib.Utils;

internal static class ErrorUtils {
    private static readonly Assembly LibAssembly = typeof(ErrorUtils).Assembly;

    private static bool IsLibFrame(StackFrame f) => f.GetMethod()?.DeclaringType?.Assembly == LibAssembly;

    public static string GetCallerStackTrace() {
        var frames = new StackTrace(1, true).GetFrames().SkipWhile(IsLibFrame);
        return new StackTrace(frames).ToString();
    }

    public static string GetCallerLocation() {
        var frame = new StackTrace(1, true).GetFrames().FirstOrDefault(f => !IsLibFrame(f));
        if (frame?.GetMethod() is not { } method)
            return "unknown location";

        var file = frame.GetFileName();
        return file is null ? $"{method.DeclaringType?.FullName}.{method.Name}" : $"{method.DeclaringType?.FullName}.{method.Name} in {file}:line {frame.GetFileLineNumber()}";
    }
}