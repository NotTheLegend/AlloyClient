using System.Linq;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.AssetLibraries;
using AlloyClient.AssetLibraries.Properties;

namespace AlloyClient.Ui.Screens.Components;

public sealed class StatSpread : Container {

    private const int RowHeight = 18;
    private const int BarX = 40;
    private const int BarHeight = 9;
    private const int ValueWidth = 48;
    private const uint DimColor = 0xB3B3B3;

    private static readonly (string Name, Func<PlayerProperties, int> Start, Func<PlayerProperties, int> Max)[] Stats = [
        ("HP", c => c.Hp, c => c.MaxHp),
        ("MP", c => c.Mp, c => c.MaxMp),
        ("ATT", c => c.Attack, c => c.MaxAttack),
        ("DEF", c => c.Defense, c => c.MaxDefense),
        ("SPD", c => c.Speed, c => c.MaxSpeed),
        ("DEX", c => c.Dexterity, c => c.MaxDexterity),
        ("VIT", c => c.Vitality, c => c.MaxVitality),
        ("WIS", c => c.Wisdom, c => c.MaxWisdom),
    ];

    private readonly StatRow[] _rows = new StatRow[Stats.Length];

    public StatSpread(int width) {
        AddChild(CreateText("Stat spread", 0, 0, 16, 0xFFFFFF, UiAnchor.None));
        AddChild(CreateText("Start", width - ValueWidth, 2, 14, 0xFFFFFF, UiAnchor.TopRight));
        AddChild(CreateText("Max", width, 2, 14, DimColor, UiAnchor.TopRight));

        for (var i = 0; i < Stats.Length; i++) {
            _rows[i] = AddChild(new StatRow(width, Stats[i].Name, ObjectLibrary.TypeToClassProps.Values.Max(Stats[i].Max)));
            _rows[i].Y = 24 + i * RowHeight;
        }
    }

    public void SetClass(ushort classType) {
        var properties = ObjectLibrary.TypeToClassProps[classType];
        for (var i = 0; i < Stats.Length; i++) {
            _rows[i].SetValues(Stats[i].Start(properties), Stats[i].Max(properties));
        }
    }

    private static SimpleText CreateText(string text, int x, int y, int fontSize, uint color, UiAnchor anchor) => new(new TextConfig {
        Text = text, X = x, Y = y, FontSize = fontSize, FontType = FontType.Bold, Color = Color.RGB(color), GlowStyle = new GlowStyle(Color.Black, 3), Anchor = anchor
    });

    private class StatRow : Container {

        private readonly int _best;
        private readonly int _barWidth;
        private readonly ColorRect _maxBar;
        private readonly ColorRect _startBar;
        private readonly SimpleText _start;
        private readonly SimpleText _max;

        public StatRow(int width, string name, int best) {
            _best = best;
            _barWidth = width - BarX - ValueWidth * 2 + 2;

            AddChild(CreateText(name, 0, 0, 14, DimColor, UiAnchor.None));
            AddBar(0x282828).Resize(_barWidth, BarHeight);
            _maxBar = AddBar(0x8C8C8C);
            _startBar = AddBar(0xFFFFFF);
            _start = AddChild(CreateText("", width - ValueWidth, 0, 14, 0xFFFFFF, UiAnchor.TopRight));
            _max = AddChild(CreateText("", width, 0, 14, DimColor, UiAnchor.TopRight));
        }

        public void SetValues(int start, int max) {
            _startBar.Resize(_barWidth * start / _best, BarHeight);
            _maxBar.Resize(_barWidth * max / _best, BarHeight);
            _start.SetText($"{start}");
            _max.SetText($"{max}");
        }

        private ColorRect AddBar(uint color) => AddChild(new ColorRect(new ColorRectConfig { X = BarX, Y = 2, Color = Color.RGB(color) }));
    }
}