using System.Runtime.InteropServices;
using AlloyClient.Game;

namespace AlloyClient.Rendering;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public readonly struct EntityTexture(AtlasData uv, Vector4 scale) {

    public readonly AtlasData UV = uv;
    public readonly Vector4 Scale = scale; // xy = size, zw = offset of the center, in tiles
    
    public static EntityTexture Create(AtlasData texture, bool attackFrame) {
        // Size of the sprite itself, the padding around it is only there for the outline and glow
        var width = texture.RawW() - SpriteAtlasData.Padding * 2;
        var height = texture.RawH() - SpriteAtlasData.Padding * 2;

        // Attack frames are twice as wide, with the body in the left half and the weapon in the right one.
        // Moving them right by a quarter keeps the body where it is in the other frames
        var offsetX = attackFrame ? width / 4 : 0;
        var offsetY = -height / 2 + SpriteAtlasData.Padding; // down by the padding, so the sprite sits on its position
        return new EntityTexture(texture, new Vector4(texture.RawW(), texture.RawH(), offsetX, offsetY) * (Camera.EntityScale / 8));
    }
    
    public static EntityTexture CreateProjectile(AtlasData texture) {
        var longestSide = Math.Max(texture.RawW(), texture.RawH()) - SpriteAtlasData.Padding * 2;
        return new EntityTexture(texture, new Vector4(texture.RawW(), texture.RawH(), 0, 0) * (Camera.EntityScale / longestSide));
    }
}
