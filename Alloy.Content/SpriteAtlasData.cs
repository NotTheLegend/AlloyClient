using Alloy.Common;

namespace Alloy.Content;

public sealed record SpriteAtlasData(Dictionary<string, AtlasData[]> Static, Dictionary<string, AnimationAtlasData[]> Animated, Dictionary<string, Color[]> DominantColors) {
    
    public const float AtlasSize = 2048f;
    public const float Padding = 1f;

    public SpriteAtlasData() : this([], [], []) { }

    public void Write(BinaryWriter writer, TextureLayers layers) {
        layers.Write(writer);

        writer.Write(Static.Count);
        foreach (var (key, value) in Static) {
            writer.Write(key);
            WriteArray(writer, value);
        }

        writer.Write(Animated.Count);
        foreach (var (key, value) in Animated) {
            writer.Write(key);
            writer.Write(value.Length);
            foreach (var anim in value) {
                WriteArray(writer, anim.FaceRight);
                WriteArray(writer, anim.FaceDown);
                WriteArray(writer, anim.FaceUp);
            }
        }

        writer.Write(DominantColors.Count);
        foreach (var (key, value) in DominantColors) {
            writer.Write(key);
            writer.Write(value.Length);
            foreach (var color in value) {
                writer.Write(color.PackedValue);
            }
        }
    }

    public static SpriteAtlasData Read(BinaryReader reader, ILayerLoader layers) {
        TextureLayers.Read(reader, layers);

        var count = reader.ReadInt32();
        var statics = new Dictionary<string, AtlasData[]>(count);
        for (var i = 0; i < count; i++) {
            statics[reader.ReadString()] = ReadArray(reader);
        }

        count = reader.ReadInt32();
        var animated = new Dictionary<string, AnimationAtlasData[]>(count);
        for (var i = 0; i < count; i++) {
            var key = reader.ReadString();
            var anims = new AnimationAtlasData[reader.ReadInt32()];
            for (var j = 0; j < anims.Length; j++) {
                anims[j] = new AnimationAtlasData {
                    FaceRight = ReadArray(reader),
                    FaceDown = ReadArray(reader),
                    FaceUp = ReadArray(reader)
                };
            }

            animated[key] = anims;
        }

        count = reader.ReadInt32();
        var colors = new Dictionary<string, Color[]>(count);
        for (var i = 0; i < count; i++) {
            var key = reader.ReadString();
            var value = new Color[reader.ReadInt32()];
            for (var j = 0; j < value.Length; j++) {
                value[j] = new Color(reader.ReadUInt32());
            }

            colors[key] = value;
        }

        return new SpriteAtlasData(statics, animated, colors);
    }

    private static void WriteArray(BinaryWriter writer, AtlasData[] data) {
        writer.Write(data.Length);
        foreach (var item in data) {
            writer.Write(item);
        }
    }

    private static AtlasData[] ReadArray(BinaryReader reader) {
        var data = new AtlasData[reader.ReadInt32()];
        for (var i = 0; i < data.Length; i++) {
            data[i] = reader.ReadAtlasData();
        }

        return data;
    }
}
