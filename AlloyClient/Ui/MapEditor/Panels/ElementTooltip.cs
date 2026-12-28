using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Alloy.UiLib.BuiltIn;
using AlloyClient.Assets.Libraries;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Ui.Components.Tooltips;

namespace AlloyClient.Ui.MapEditor.Panels;

public sealed class ElementTooltip : Tooltip {

    private const int Padding = 8;
    private const int ImageSize = 80;
    private const int MaxTextWidth = 300;

    // What's worth showing, by the name it has in the xml
    private static readonly (string Name, string Text)[] GroundProperties = [
        ("Damage", "Damage"), ("CompositePriority", "Composite priority"), ("Speed", "Speed"), ("BlendPriority", "Blend priority"), ("Color", "Color"),
        ("XOffset", "X offset"), ("YOffset", "Y offset"), ("Push", "Push"), ("Sink", "Sink"), ("Sinking", "Sinking"), ("NoWalk", "No walk"),
        ("RandomOffset", "Random offset"), ("SameTypeEdgeMode", "Same type edge mode")
    ];

    private static readonly (string Name, string Text)[] ObjectProperties = [
        ("DisplayId", "Display id"), ("Group", "Group"), ("Class", "Class"), ("Model", "Model"), ("Effect", "Effect"), ("MaxHitPoints", "Max hit points"),
        ("Defense", "Defense"), ("XpMult", "Xp mult"), ("Size", "Size"), ("Terrain", "Terrain"), ("SpawnProb", "Spawn prob"), ("Static", "Static"),
        ("DrawOnGround", "Draw on ground"), ("Enemy", "Enemy"), ("God", "God"), ("Encounter", "Encounter"), ("Quest", "Quest"), ("Oryx", "Oryx")
    ];

    public ElementTooltip(DrawType type, ushort element) : base(0, 0) {
        var background = AddChild(new CutEdgePanel(0x363636, 0x9B9B9B, 1, 4, Shadow));

        var image = AddChild(ElementTextures.CreateIcon(type, element, ImageSize));
        image.X = image.Y = Padding;

        var name = AddChild(EditorStyle.CreateText(ElementTextures.GetName(type, element), 16, 0xFFFFFF, true, MaxTextWidth));
        name.X = Padding * 2 + ImageSize;
        name.Y = Padding + (ImageSize - name.Height) / 2;

        var width = name.X + name.Width;
        var height = Padding + ImageSize;

        var properties = string.Join('\n', GetProperties(type, element));
        if (properties != "") {
            var text = AddChild(EditorStyle.CreateText(properties, 14, EditorStyle.TextColor, false, MaxTextWidth));
            text.X = Padding;
            text.Y = height + Padding / 2;
            width = Math.Max(width, text.X + text.Width);
            height = text.Y + text.Height;
        }

        var hint = AddChild(EditorStyle.CreateText("Press 0-9 to bind!", 12, EditorStyle.TextColor, true));
        width = Math.Max(width, Padding + hint.Width) + Padding;
        hint.X = (width - hint.Width) / 2;
        hint.Y = height + Padding / 2;

        background.Resize(width, hint.Y + hint.Height + Padding);
    }

    private static IEnumerable<string> GetProperties(DrawType type, ushort element) {
        if (type == DrawType.Regions || EditorLibrary.GetXml(type, element) is not { } xml) {
            return [];
        }

        return (type == DrawType.Ground ? GroundProperties : ObjectProperties)
            .Select(property => (property.Text, Xml: xml.Element(property.Name)))
            .Where(property => property.Xml != null)
            .Select(property => property.Xml.HasElements || property.Xml.Value == "" ? property.Text : $"{property.Text}: {property.Xml.Value.Trim()}");
    }
}
