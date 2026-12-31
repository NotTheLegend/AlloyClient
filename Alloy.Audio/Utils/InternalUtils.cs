using System.Runtime.InteropServices;
using System.Text;
using Alloy.Common;
using OpenTK.Audio.OpenAL;
using OpenTK.Audio.OpenAL.ALC;
using StringName = OpenTK.Audio.OpenAL.ALC.StringName;

namespace Alloy.Audio.Utils;

internal static class InternalUtils {

    private const string SoftDevicePrefix = "OpenAL Soft on ";

    internal static string GetAudioBinaryPath() {
        var is64 = Environment.Is64BitProcess;

        string platform;
        string file;
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux) || RuntimeInformation.IsOSPlatform(OSPlatform.FreeBSD)) {
            platform = "linux-x64";
            file = "libopenal.so";
        } else if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) {
            platform = is64 ? "win-x64" : "win-x86";
            file = "soft_oal.dll";
        } else {
            throw new NotSupportedException($"The library name couldn't be resolved for the given platform ('{RuntimeInformation.OSDescription}').");
        }

        var path = Path.CombineAlt(AppDomain.CurrentDomain.BaseDirectory, $"runtimes/{platform}/native/{file}");
        return File.Exists(path) ? path : Path.CombineAlt(AppDomain.CurrentDomain.BaseDirectory, file); // builds for a single platform have it next to the exe
    }

    internal static Format GetChannelFormat(int channels) {
        return channels switch {
            1 => Format.Mono16,
            2 => Format.Stereo16,
            _ => throw new ArgumentOutOfRangeException(nameof(channels), channels, "Not mono or stereo")
        };
    }

    internal static float GetLogVolume(float volume) => volume <= 0f ? 0f : MathF.Pow(10f, (-24f * (1f - Math.Clamp(volume, 0f, 1f))) / 20f);

    internal static string TrimDeviceName(string fullName) => fullName.StartsWith(SoftDevicePrefix) ? fullName[SoftDevicePrefix.Length..] : fullName;

    // Some drivers can't open a device by its trimmed name
    internal static bool TryGetFullDeviceName(string name, out string fullName) {
        fullName = name == "" ? "" : ALC.GetAllDevices().FirstOrDefault(device => TrimDeviceName(device) == name);
        return fullName != null;
    }

    extension(ALC) {
        internal static unsafe string[] GetAllDevices() {
            var devices = new List<string>();
            var position = ALC.GetString_(ALCDevice.Null, StringName.AllDevicesSpecifier);

            while (true) {
                var currentString = Marshal.PtrToStringUTF8(new IntPtr(position));
                if (string.IsNullOrEmpty(currentString)) {
                    break;
                }

                devices.Add(currentString);
                position += Encoding.UTF8.GetByteCount(currentString) + 1;
            }

            return devices.ToArray();
        }
    }
}