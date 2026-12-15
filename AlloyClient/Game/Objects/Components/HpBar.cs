using System.Collections.Generic;
using AlloyClient.Rendering;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.Game.Objects.Components;

public class HpBar : EntityPart {
    public override float Height {
        get => 0.12f + 0.03f; // bar + gap below it
    }

    private Color _bgColor = Color.RGB(0x111111);
    private Vector4 _bgScale = new(0.72f, 0.12f, 0, 0);

    private static readonly Color HighFill = Color.RGB(0x10FF00);
    private static readonly Color MedFill = Color.RGB(0xFF8010);
    private static readonly Color LowFill = Color.RGB(0xE01010);

    public HpBar() {
        Scale = new Vector4(0.68f, 0.08f, 0, 0);
        Rotation = new Vector4(0, 1, 1, -1);
        Extra = new EntityVertexInfo(EntityVertexType.Bar, false);
    }

    public void SetFill(float percent) {
        if (percent < 0f) {
            return;
        }
        
        Color = percent < 0.5f ? percent >= 0.2f ? MedFill : LowFill : HighFill;
        
        Scale.Z = (0.68f * percent - 0.68f) / 2f; // keeps the left edge in place
        Scale.X = 0.68f * percent;
    }
    
    public override void Draw(Vector3 position, Vector2 info, float yOffset, List<EntityVertexData> targets, double time) {
        _bgScale.W = yOffset;
        Scale.W = yOffset;
        Extra.SortId = info.X;
        Extra.Alpha = info.Y;
        
        targets.Add(new EntityVertexData(position, UV, Scale, Rotation, Extra, Color));
        targets.Add(new EntityVertexData(position, UV, _bgScale, Rotation, Extra/* + new Vector4(0, 0.001f, 0, 0)*/, _bgColor)); // TODO: make bar outlines ddx/ddy instead of 2nd quad
    }
}
