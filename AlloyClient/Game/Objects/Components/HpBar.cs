using System.Collections.Generic;
using AlloyClient.Rendering;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.Game.Objects.Components;

public class HpBar : EntityPart {
    public override float Height {
        get => 0.12f + 0.03f; // bar + gap below it
    }

    public Color Background;

    private static readonly Color HighFill = Color.RGB(0x10FF00);
    private static readonly Color MedFill = Color.RGB(0xFF8010);
    private static readonly Color LowFill = Color.RGB(0xE01010);

    public HpBar() : this(Color.RGB(0x111111)) { }
    
    public HpBar(Color background) {
        Background = background;
        Scale = new Vector4(0.72f, 0.12f, 0, 0);
        Rotation = new Vector4(0, 1, 1, -1);
        Extra = new EntityVertexInfo(EntityVertexType.Bar, false);
    }

    public void SetFill(float percent) {
        if (percent < 0f) {
            return;
        }
        
        Color = percent < 0.5f ? percent >= 0.2f ? MedFill : LowFill : HighFill;
        UV.U = percent;
    }
    
    public override void Draw(Vector3 position, Vector2 info, float yOffset, List<EntityVertexData> targets, double time) {
        Scale.W = yOffset;
        Extra.SortId = info.X;
        Extra.Alpha = info.Y;
        
        var bar = new EntityVertexData(position, UV, Scale, Rotation, Extra, Color);
        bar.SetFlash((uint)Background); // bars don't flash, the shader reads their background from it
        targets.Add(bar);
    }
}
