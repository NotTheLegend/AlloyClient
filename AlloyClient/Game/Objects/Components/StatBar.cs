using System.Collections.Generic;
using AlloyClient.Rendering;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.Game.Objects.Components;

public class StatBar : EntityPart {

    public override float Height {
        get => 0.12f + 0.03f; // bar + gap below it
    }

    public Color Background;

    public StatBar(Color color) : this(color, Color.RGB(0x111111)) { }
    
    public StatBar(Color color, Color background) {
        Color = color;
        Background = background;

        Scale = new Vector4(0.72f, 0.12f, 0, 0);
        Rotation = new Vector4(0, 1, 1, -1);
        Extra = new EntityVertexInfo(EntityVertexType.Bar, false);
    }

    public void SetFill(float percent) {
        if (percent < 0f) return;
        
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
