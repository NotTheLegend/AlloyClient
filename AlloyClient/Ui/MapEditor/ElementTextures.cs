using System.Linq;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Data;
using AlloyClient.Assets.Libraries;
using AlloyClient.Utils;

namespace AlloyClient.Ui.MapEditor;

/// <summary> How grounds, objects and regions look when they aren't on the map </summary>
public static class ElementTextures {

    private const float RegionAlpha = 0x5F / 255f;

    /// <summary> Has no area when there's nothing to show </summary>
    public static AtlasData GetTexture(DrawType type, ushort element) {
        switch (type) {
            case DrawType.Ground:
                return GroundLibrary.TypeToTextureData.TryGetValue(element, out var ground) ? ground.GetTexture() : new AtlasData();
            case DrawType.Objects:
                if (!ObjectLibrary.TypeToTextureData.TryGetValue(element, out var data)) {
                    return new AtlasData();
                }

                var texture = data.EditorTexture is { HasArea: true } editorTexture ? editorTexture : data.GetTexture();
                return texture.HasArea ? texture : data.GetTopTexture();
            default:
                return new AtlasData(); // they only have a color
        }
    }

    public static Color GetRegionColor(ushort region) => RegionLibrary.TypeToRegion.TryGetValue((byte)region, out var props) ? new Color(props.Color, RegionAlpha) : Color.Transparent;

    public static string GetName(DrawType type, ushort element) => type switch {
        DrawType.Ground => GroundLibrary.TypeToGroundProps.TryGetValue(element, out var ground) ? ground.ObjectId : null,
        DrawType.Objects => ObjectLibrary.TypeToObjectProps.TryGetValue(element, out var props) ? props.ObjectId : null,
        _ => RegionLibrary.TypeToRegion.TryGetValue((byte)element, out var region) ? region.Id : null
    } ?? $"0x{element:x4}";

    /// <summary> An image for the UI, just as wide as it's high </summary>
    public static DisplayObject CreateIcon(DrawType type, ushort element, int size) {
        if (type == DrawType.Regions) {
            var color = RegionLibrary.TypeToRegion.TryGetValue((byte)element, out var props) ? props.Color : Color.Transparent;
            return new ColorRect(new ColorRectConfig { Width = size, Height = size, Color = color, MouseEnabled = false });
        }

        return EditorStyle.CreateIcon(TextureHelper.Create(GetTexture(type, element), TextureType.GameAtlas, false), size, size);
    }

    /// <summary> Everything that can be on a map, from the lowest type to the highest </summary>
    public static ushort[] GetAll(DrawType type) => type switch {
        DrawType.Ground => GroundLibrary.TypeToGroundProps.Keys.Where(ground => ground != MapTileData.GetEmpty(type)).Order().ToArray(),
        DrawType.Objects => ObjectLibrary.TypeToObjectProps.Keys.Where(objectType => objectType != MapTileData.GetEmpty(type)).Order().ToArray(),
        _ => RegionLibrary.TypeToRegion.Keys.Select(region => (ushort)region).ToArray()
    };
}
