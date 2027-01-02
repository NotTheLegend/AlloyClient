using AlloyClient.Game;
using AlloyClient.Game.Objects.Enums;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Data;
using Alloy.UiLib.Core;
using AlloyClient.AssetLibraries;
using AlloyClient.AssetLibraries.Properties;

namespace AlloyClient.Utils;

public static class TextureHelper {
    // Frames of an animated texture: standing, two for walking, an unused one and two for attacking
    private const int FirstWalkFrame = 1;
    private const int FirstAttackFrame = 4;
    public const int WideFrame = 5; // the last one is twice as wide, to fit the weapon

    public static TextureInfo FromUiAtlas(string lookup, int index = 0, bool padding = true) {
        var uv = Main.UiAtlas.GetAtlasData(lookup, index);
        if (!padding) uv.RemovePadding();
        return new TextureInfo(uv, TextureType.UiAtlas);
    }
    
    public static TextureInfo FromGameAtlas(string lookup, int index, bool padding = true) {
        var uv = Main.Atlas.GetAtlasData(lookup, index);
        if (!padding) uv.RemovePadding();
        return new TextureInfo(uv, TextureType.GameAtlas);
    }
    
    public static TextureInfo FromGameAtlas(string lookup, int index, uint removePadding) {
        var uv = Main.Atlas.GetAtlasData(lookup, index);
        uv.RemovePadding(removePadding);
        return new TextureInfo(uv, TextureType.GameAtlas);
    }
    
    public static TextureInfo FromGameAtlas(ushort id) {
        if (!ObjectLibrary.TypeToTextureData.TryGetValue(id, out var data))
            return FromGameAtlas("invisible", 0);
        var uv = data.GetTexture();
        return new TextureInfo(uv, TextureType.GameAtlas);
    }

    public static TextureInfo Create(AtlasData uv, TextureType type, bool padding = true) {
        if (!padding) {
            uv.RemovePadding();
        }
        
        return new TextureInfo(uv, type);
    }

    extension(ObjectRect rect) {

        /// <summary> Dyes and cloths all have the same texture, this also shows their color </summary>
        public void SetItem(ItemDesc item) {
            var mask = ObjectLibrary.TypeToTextureData.TryGetValue(item.ObjectType, out var data) ? data.Mask : new AtlasData();
            rect.SetTexture(FromGameAtlas(item.ObjectType), mask);
            if (mask.HasArea) {
                rect.SetDyes(ItemLibrary.LookupDye(item.Texture1), ItemLibrary.LookupDye(item.Texture2), ItemLibrary.LookupDye(item.Texture3));
            }
        }
    }

    extension(AnimationAtlasData data) {

        public AtlasData TextureFromFacing(float angle, AnimationType action, float idx, out int frame, out bool flipped) {
            var frames = data.FramesFromFacing(angle, out flipped);
            frame = GetFrame(frames, action, idx);
            return frames[frame];
        }

        public AtlasData[] FramesFromFacing(float angle, out bool flipped) {
            var ca = MathUtils.BoundToPi(angle - Settings.CameraAngle);
            var sec = (int) (ca / MathHelper.PiOver4 + 4) % 8;

            var frames = sec switch {
                0 or 7 => data.FaceRight,
                1 or 2 => data.FaceUp,
                3 or 4 => data.FaceRight,
                5 or 6 => data.FaceDown,
                _ => data.FaceRight
            };

            flipped = sec switch {
                0 or 7 => true,
                _ => false
            };

            return frames;
        }
    }

    // Many enemies don't have all of the frames. Without a walk frame they stand, without one of the attack frames they
    // only use the other one, and the ones that have none walk instead
    private static int GetFrame(AtlasData[] frames, AnimationType action, float idx) {
        var second = idx >= 0.5f ? 1 : 0;
        if (action == AnimationType.Attack) {
            var attack = FirstAttackFrame + second;
            if (frames[attack].HasArea) {
                return attack;
            }

            attack = FirstAttackFrame + 1 - second;
            if (frames[attack].HasArea) {
                return attack;
            }
        }

        var walk = FirstWalkFrame + second;
        return action != AnimationType.Stand && frames[walk].HasArea ? walk : 0;
    }
}