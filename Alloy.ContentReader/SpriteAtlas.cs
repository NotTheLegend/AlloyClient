using Alloy.Common;
using Alloy.Content;
using Alloy.Engine.Graphics;
using Microsoft.Extensions.Logging;

namespace Alloy.ContentReader;

public class SpriteAtlas {

    private static ILogger _logger;
    
    public readonly TextureArray Textures;
    private readonly Dictionary<string, AtlasData[]> _atlasMapStatic;
    private readonly Dictionary<string, AnimationAtlasData[]> _atlasMapAnimation;
    private readonly Dictionary<AtlasData, Color> _dominantColors;

    private SpriteAtlas(TextureArray textures, Dictionary<string, AtlasData[]> atlasMapStatic, Dictionary<string, AnimationAtlasData[]> atlasMapAnimation, Dictionary<AtlasData, Color> dominantColors) {
        Textures = textures;
        _atlasMapStatic = atlasMapStatic;
        _atlasMapAnimation = atlasMapAnimation;
        _dominantColors = dominantColors;
    }

    public void RegisterLogger(ILogger logger) => _logger = logger;
    
    public AtlasData[] GetAtlasData(string lookup) {
        if (lookup != null) {
            var b = _atlasMapStatic.TryGetValue(lookup, out var list);
            if (b && list.Length >= 1) {
                return list;
            }
        }
        
        _logger?.LogWarning($"Unable to lookup atlas array: {lookup}");
        return [];

    }
    
    public AtlasData GetAtlasData(string lookup, int index) {
        if (lookup != null) {
            var b = _atlasMapStatic.TryGetValue(lookup, out var list);
            if (b && list.Length >= 1 && list.Length > index) {
                return list[index];
            }
        }

        _logger?.LogWarning($"Unable to lookup atlas: {lookup} - {index}");
        return new AtlasData();

    }

    public bool HasAtlasData(string lookup, int index) => _atlasMapStatic.TryGetValue(lookup, out var list) && index >= 0 && index < list.Length;

    public bool HasAnimationAtlasData(string lookup) => _atlasMapAnimation.ContainsKey(lookup);

    public AnimationAtlasData GetAnimationAtlasData(string lookup, int index) {
        if (lookup != null) {
            var b = _atlasMapAnimation.TryGetValue(lookup, out var list);
            if (b && list.Length >= 1 && list.Length > index) {
                return list[index];
            }
        }

        _logger?.LogWarning($"Unable to lookup atlas[AnimationAtlasData]: {lookup} - {index}");
        return new AnimationAtlasData();
    }
    
    /// <summary>
    /// returns most common color,
    /// invalid keys return transparent,
    /// AtlasData cant have padding removed or be rotated!
    /// </summary>
    public Color GetDominantColor(AtlasData data) => _dominantColors.GetValueOrDefault(data, Color.Transparent);

    internal static SpriteAtlas Read(BinaryReader reader, IAtlasLoader loader) {
        var file = SpriteAtlasData.Read(reader, loader);
        return new SpriteAtlas(loader.Textures, file.Static, file.Animated, file.DominantColors);
    }
}
