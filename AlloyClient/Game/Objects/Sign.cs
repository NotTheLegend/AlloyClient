using System.Collections.Generic;
using System.Linq;
using AlloyClient.Game.Objects.Components;
using AlloyClient.Networking.Structs.DataObjects;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.Game.Objects;

/// <summary> Shows its name instead of a sprite, | starts a new line </summary>
public sealed class Sign : Entity {

    private const float FontSize = 1.2f; // times Size, which is 20 for signs

    private NameTag[] _lines = [];

    protected override void OnNameChanged(string name) => _lines = name.Split('|').Select(CreateLine).ToArray();

    public override void UpdateStats(StatData[] statData, int offset, int count) {
        var size = Size;
        base.UpdateStats(statData, offset, count);
        if (Size != size && Name != null) {
            OnNameChanged(Name);
        }
    }

    private NameTag CreateLine(string text) => new(text == "" ? " " : text, 0xFFFFFF, FontSize * Size); // it shows "Default" for an empty one

    public override void Draw(List<EntityVertexData> targets, double time) {
        for (var i = 0; i < _lines.Length; i++) {
            _lines[i].Draw(new Vector3(Position, Z), RenderInfo.SortIdAlpha, (i - _lines.Length) * _lines[i].LineHeight, targets, time);
        }
    }
}
