using System.Collections.Generic;
using AlloyClient.Game.Objects;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.Rendering.Types.SubTypes;

public class TypeHpBar : SubRenderBase {
    public override float Height {
        get => 0.12f * 2;
    }

    private Color _bgColor = Color.RGB(0x111111);
    private Vector4 _bgScale = new(0.72f, 0.12f, 0, 0);

    private static readonly Color HighFill = Color.RGB(0x10FF00);
    private static readonly Color MedFill = Color.RGB(0xFF8010);
    private static readonly Color LowFill = Color.RGB(0xE01010);

    public TypeHpBar(RenderBase parent, Entity entity) {
        Parent = parent;
        Entity = entity;

        UV = new Vector4();
        Scale = new Vector4(0.68f, 0.08f, 0, 0);
        Rotation = new Vector4(0, 1, 1, -1);
        Extra = new ExtraData(RenderConfig.TypeBar, RenderConfig.NoShade);
    }

    public void SetFill(float percent) {
        if (percent < 0f) {
            return;
        }
        
        Color = percent < 0.5f ? percent >= 0.2f ? MedFill : LowFill : HighFill;
        
        Scale.Z = 0.68f * percent - 0.68f;
        Scale.X = 0.68f * percent;
    }
    
    public override void Draw(float yOffset, List<VertexObject> targets, double time) {
        _bgScale.W = yOffset;
        Scale.W = yOffset;
        targets.Add(new VertexObject(Parent.Position, UV, UVLayer, Scale, Rotation, Extra, Color));
        targets.Add(new VertexObject(Parent.Position, UV, UVLayer, _bgScale, Rotation, Extra/* + new Vector4(0, 0.001f, 0, 0)*/, _bgColor)); // TODO: make bar outlines ddx/ddy instead of 2nd quad
    }
}