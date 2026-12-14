using System.Buffers;

namespace Alloy.Content;

public interface ILayerLoader {
    void Begin(int width, int height, int layerCount);
    void SetLayer(int index, ReadOnlySpan<byte> rgba);
}

public interface IFontLoader : ILayerLoader {
    bool IsValidEnum(int value);
}

public sealed record TextureLayers(int Width, int Height, IReadOnlyList<byte[]> Layers) {

    public int LayerSize => Width * Height * 4;

    public void Write(BinaryWriter writer) {
        writer.Write(Width);
        writer.Write(Height);
        writer.Write(Layers.Count);

        for (var i = 0; i < Layers.Count; i++) {
            if (Layers[i].Length != LayerSize) {
                throw new InvalidDataException($"Layer {i} is {Layers[i].Length} bytes, a {Width}x{Height} RGBA layer is {LayerSize}");
            }

            writer.Write(Layers[i]);
        }
    }

    public static void Read(BinaryReader reader, ILayerLoader loader) {
        var width = reader.ReadInt32();
        var height = reader.ReadInt32();
        var count = reader.ReadInt32();
        loader.Begin(width, height, count);

        var size = checked(width * height * 4);
        var buffer = ArrayPool<byte>.Shared.Rent(size);
        try {
            var layer = buffer.AsSpan(0, size);
            for (var i = 0; i < count; i++) {
                reader.BaseStream.ReadExactly(layer);
                loader.SetLayer(i, layer);
            }
        } finally {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }
}
