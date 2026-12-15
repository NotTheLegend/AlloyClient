using System.Collections.Generic;
using AlloyClient.Rendering;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.Game.Objects.Components;

public class EffectIcons : EntityPart {

    public override float Height {
        get => 0.12f * 2;
    }

    public const float Size = 16 * Camera.EntityPixel;
    private const float SizeDouble = Size * 2;

    private readonly Entity _entity;

    public EffectIcons(Entity entity) {
        _entity = entity;
        
        Scale = new Vector4(Size, Size, 0, -Size / 2f); // bottom edge sits on yOffset
        Rotation = new Vector4(0, 1, 1f, -1);
        Extra = new EntityVertexInfo(EntityVertexType.Effect, true);
        Color = Color.Black; // outline
    }
    
    public override void Draw(Vector3 position, Vector2 info, float yOffset, List<EntityVertexData> targets, double time) {
        Extra.SortId = info.X;
        Extra.Alpha = info.Y;
        
        var total = _entity.EffectBuckets.TotalIcons;
        if (total < 1) {
            return;
        }

        Span<AtlasData> effects = stackalloc AtlasData[total];
        _entity.EffectBuckets.GetEffectsData(effects, (int)(time / 500));
        
        var num = (total - 1) * Size / 2f;
        
        var s = MathF.Sin(-Settings.CameraAngle);
        var c = MathF.Cos(-Settings.CameraAngle);

        for (var i = 0; i < total; i++) {
            var x = num * c - yOffset * s;
            var y = num * s + yOffset * c;

            var p = new Vector3(position.X - x, position.Y + y, position.Z);
            
            targets.Add(new EntityVertexData(p, effects[i], Scale, Rotation, Extra, Color));
            num -= Size;
        }
    }
}
