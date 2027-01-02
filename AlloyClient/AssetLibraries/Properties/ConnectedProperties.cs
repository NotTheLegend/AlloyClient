using System.Collections.Generic;
using System.Xml.Linq;
using AlloyClient.Game.Objects;

namespace AlloyClient.AssetLibraries.Properties;

/// <summary> Size and textures of a <see cref="ConnectedWall"/> </summary>
public class ConnectedProperties {
    public readonly float BaseIndent;
    public readonly float TopIndent;
    public readonly float Height;

    public readonly bool WallRepeat;
    public readonly bool TopRepeat;

    /// <summary> Shapes without one use the object's texture on top </summary>
    public readonly Dictionary<ConnectedShape, AtlasData> TopTextures = [];

    public ConnectedProperties(XElement e) {
        BaseIndent = e.GetValue("BaseIndent", 0f);
        TopIndent = e.GetValue("TopIndent", 0.25f);
        Height = e.GetValue("Height", 1f);

        WallRepeat = !e.HasElement("NoWallTextureRepeat");
        TopRepeat = !e.HasElement("NoTopTextureRepeat");

        foreach (var shape in Enum.GetValues<ConnectedShape>()) {
            if (e.GetElement($"{shape}Texture", out var elem)) {
                TopTextures[shape] = Main.Atlas.GetAtlasData(elem.GetValue<string>("File"), elem.GetValue<int>("Index"));
            }
        }
    }
}