using System.Buffers;
using System.Runtime.InteropServices;
using Alloy.Common;
using Alloy.Common.Structs;
using Alloy.Engine.Graphics;

namespace Alloy.ContentReader;

public class Atlas {
    
    public readonly TextureArray Textures;
    private readonly Dictionary<string, AtlasData[]> _atlasMapStatic;
    private readonly Dictionary<string, AnimationAtlasData[]> _atlasMapAnimation;
    private readonly Dictionary<string, Color[]> _dominantColors;

    private Atlas(TextureArray textures, Dictionary<string, AtlasData[]> atlasMapStatic, Dictionary<string, AnimationAtlasData[]> atlasMapAnimation, Dictionary<string, Color[]> dominantColors) {
        Textures = textures;
        _atlasMapStatic = atlasMapStatic;
        _atlasMapAnimation = atlasMapAnimation;
        _dominantColors = dominantColors;
    }
    
    public AtlasData[] GetAtlasData(string lookup) {
        if (lookup != null) {
            var b = _atlasMapStatic.TryGetValue(lookup, out var list);
            if (b && list.Length >= 1) {
                return list;
            }
        }

        //Console.WriteLine($"Unable to lookup atlas array: {lookup}");
        return [];

    }
    
    public AtlasData GetAtlasData(string lookup, int index) {
        if (lookup != null) {
            var b = _atlasMapStatic.TryGetValue(lookup, out var list);
            if (b && list.Length >= 1 && list.Length > index) {
                return list[index];
            }
        }

        //Console.WriteLine($"Unable to lookup atlas: {lookup} - {index}");
        return new AtlasData();

    }

    public AnimationAtlasData GetAnimationAtlasData(string lookup, int index) {
        if (lookup != null) {
            var b = _atlasMapAnimation.TryGetValue(lookup, out var list);
            if (b && list.Length >= 1 && list.Length > index) {
                return list[index];
            }
        }

        //Console.WriteLine($"Unable to lookup atlas[AnimationAtlasData]: {lookup} - {index}");
        return new AnimationAtlasData();
    }

    public Color GetDominantColor(string lookup, int index) {
        if (lookup != null) {
            var b = _dominantColors.TryGetValue(lookup, out var list);
            if (b && list.Length >= 1 && list.Length > index) {
                return list[index];
            }
        }

        //Console.WriteLine($"Unable to lookup atlas[DominantColor]: {lookup} - {index}");
        return new Color(0);
    }

    internal static Atlas Read(BinaryReader reader) {
        var width = reader.ReadInt32();
        var height = reader.ReadInt32();
        var layerCount = reader.ReadInt32();
        var textures = new TextureArray(width, height, layerCount);
        var layer = ArrayPool<Color>.Shared.Rent(width * height);
        try {
            var pixels = layer.AsSpan(0, width * height);
            for (var i = 0; i < layerCount; i++) {
                reader.BaseStream.ReadExactly(MemoryMarshal.AsBytes(pixels));
                textures.SetLayer(i, pixels);
            }
        } finally {
            ArrayPool<Color>.Shared.Return(layer);
        }

        var atlasMapStatic = new Dictionary<string, AtlasData[]>();
        var atlasDataMapCount = reader.ReadInt32();

        for (var i = 0; i < atlasDataMapCount; i++) {
            var key = reader.ReadString();
            var value = new AtlasData[reader.ReadInt32()];

            for (var j = 0; j < value.Length; j++) {
                value[j] = reader.ReadAtlasData();
            }

            atlasMapStatic[key] = value;
        }

        var atlasMapAnimation = new Dictionary<string, AnimationAtlasData[]>();
        var animationMapCount = reader.ReadInt32();

        for (var i = 0; i < animationMapCount; i++) {
            var key = reader.ReadString();
            var animData = new AnimationAtlasData[reader.ReadInt32()];

            for (var j = 0; j < animData.Length; j++) {
                var data = new AnimationAtlasData();
                var right = new AtlasData[reader.ReadInt32()];

                for (var k = 0; k < right.Length; k++) {
                    right[k] = reader.ReadAtlasData();
                }

                data.FaceRight = right;

                var down = new AtlasData[reader.ReadInt32()];

                for (var k = 0; k < down.Length; k++) {
                    down[k] = reader.ReadAtlasData();
                }

                data.FaceDown = down;

                var up = new AtlasData[reader.ReadInt32()];

                for (var k = 0; k < up.Length; k++) {
                    up[k] = reader.ReadAtlasData();
                }

                data.FaceUp = up;

                animData[j] = data;
            }

            atlasMapAnimation[key] = animData;
        }

        var dominantColors = new Dictionary<string, Color[]>();
        var dominantColorsCount = reader.ReadInt32();

        for (var i = 0; i < dominantColorsCount; i++) {
            var key = reader.ReadString();
            var value = new Color[reader.ReadInt32()];

            for (var j = 0; j < value.Length; j++) {
                value[j] = new Color(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), reader.ReadByte());
            }

            dominantColors[key] = value;
        }

        return new Atlas(textures, atlasMapStatic, atlasMapAnimation, dominantColors);
    }
}