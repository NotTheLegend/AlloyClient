using Alloy.UiLib.Core;
using OpenTK.Mathematics;

namespace Alloy.UiLib.Data;

public readonly record struct TextureInfo(AtlasPosition AtlasPosition, TextureType TextureType) {
    public Vector3 TopLeft => new Vector3(AtlasPosition.U, AtlasPosition.V, AtlasPosition.Layer);
    public Vector3 TopRight => new Vector3(AtlasPosition.U + AtlasPosition.W, AtlasPosition.V, AtlasPosition.Layer);
    public Vector3 BottomLeft => new Vector3(AtlasPosition.U, AtlasPosition.V + AtlasPosition.H, AtlasPosition.Layer);
    public Vector3 BottomRight => new Vector3(AtlasPosition.U + AtlasPosition.W, AtlasPosition.V + AtlasPosition.H, AtlasPosition.Layer);
}

public record struct AtlasPosition(float U, float V, float W, float H, int Layer = 0); // could be replaced by atlas data??