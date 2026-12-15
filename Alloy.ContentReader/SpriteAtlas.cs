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
    private readonly Dictionary<string, Color[]> _dominantColors;

    private SpriteAtlas(TextureArray textures, Dictionary<string, AtlasData[]> atlasMapStatic, Dictionary<string, AnimationAtlasData[]> atlasMapAnimation, Dictionary<string, Color[]> dominantColors) {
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

    public Color GetDominantColor(string lookup, int index) {
        if (lookup != null) {
            var b = _dominantColors.TryGetValue(lookup, out var list);
            if (b && list.Length >= 1 && list.Length > index) {
                return list[index];
            }
        }

        _logger?.LogWarning($"Unable to lookup atlas[DominantColor]: {lookup} - {index}");
        return new Color(0);
    }

    internal static SpriteAtlas Read(BinaryReader reader, IAtlasLoader loader) {
        var file = SpriteAtlasData.Read(reader, loader);
        return new SpriteAtlas(loader.Textures, file.Static, file.Animated, file.DominantColors);
    }
}
