using System.Linq;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Ui.Components.Elements;

namespace AlloyClient.Ui.Components.Tooltips;

/// <summary> The boosts that we have and how long they last </summary>
public sealed class BoostTooltip : Tooltip {

    private const int Padding = 8;
    private const int FontSize = 18;
    private const int LineHeight = 22;
    private const int RowGap = 6;

    private readonly CutEdgePanel _background;
    private readonly Row[] _rows;
    private readonly int _width;

    public BoostTooltip(string title, params string[] boosts) : base(0, 0) {
        _background = AddChild(new CutEdgePanel(0x363636, 0xFFFFFF, 1, 4, Shadow));
        var titleText = AddText(title, FontType.Bold, 0x00FF00);
        titleText.Y = Padding;
        _rows = Array.ConvertAll(boosts, AddRow);
        _width = Math.Max(titleText.Width, _rows.Max(row => row.Label.Width)) + Padding * 2;
    }

    /// <param name="times"> In seconds, same order as the boosts. 0 for the ones that we don't have </param>
    public void Update(params int[] times) {
        var y = Padding + LineHeight;
        for (var i = 0; i < _rows.Length; i++) {
            PlaceRow(_rows[i], times[i], ref y);
        }

        _background.Resize(_width, y + Padding);
    }

    private Row AddRow(string label) => new(AddText(label, FontType.Normal, 0xFFFFFF), AddText("", FontType.Bold, 0xFFFF8F));

    private SimpleText AddText(string text, FontType fontType, uint color) => AddChild(new SimpleText(new TextConfig {
        Text = text, X = Padding, FontSize = FontSize, FontType = fontType, Color = Color.RGB(color), GlowStyle = new GlowStyle(Color.Black, 3)
    }));

    private static void PlaceRow(Row row, int time, ref int y) {
        row.Label.Visible = row.Time.Visible = time > 0;
        if (time <= 0) {
            return;
        }

        y += RowGap;
        row.Label.Y = y;
        row.Time.Y = y + LineHeight;
        row.Time.SetText(FormatTime(time));
        y += LineHeight * 2;
    }

    // Starts at the first unit that isn't 0, like "1h 05m 09s"
    private static string FormatTime(int seconds) {
        var time = TimeSpan.FromSeconds(seconds);
        return time.ToString(time switch {
            { Days: > 0 } => @"d\d\ h\h\ mm\m\ ss\s",
            { Hours: > 0 } => @"h\h\ mm\m\ ss\s",
            { Minutes: > 0 } => @"mm\m\ ss\s",
            _ => @"ss\s"
        });
    }

    private readonly record struct Row(SimpleText Label, SimpleText Time);
}
