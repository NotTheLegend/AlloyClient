using Alloy.Common.Structs;

namespace Alloy.ContentBuilder;

public static class Utils {
    public static void Write(this AtlasData data, BinaryWriter output) {
        output.Write(data.U);
        output.Write(data.V);
        output.Write(data.W);
        output.Write(data.H);
        output.Write(data.Layer);
    }
}