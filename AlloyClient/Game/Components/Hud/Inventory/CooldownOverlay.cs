using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Game.Components.Hud.Inventory;

/// <summary> Darkens an item slot, clears up clockwise and shows how many seconds are left </summary>
public sealed class CooldownOverlay : Sprite {

    private const float MinProgress = 0.005f; // vector graphics can't draw a gap or slice without any width

    private readonly float _half;
    private readonly SimpleText _text;
    private int _tenths;

    public CooldownOverlay(int size) {
        _half = size / 2f;
        MouseEnabled = false;
        MouseChildren = false;
        Visible = false;
        _text = AddChild(new SimpleText(new TextConfig { X = size / 2, Y = size / 2, FontSize = 17, FontType = FontType.Bold, GlowStyle = new GlowStyle(Color.Black, 3), Anchor = UiAnchor.Middle }));
    }

    public void Update(double msLeft, double cooldown) {
        Visible = msLeft > 0;
        if (!Visible) {
            return;
        }

        DrawSweep(Math.Clamp((float)(1 - msLeft / cooldown), MinProgress, 1 - MinProgress));

        var tenths = (int)Math.Ceiling(msLeft / 100);
        if (tenths != _tenths) {
            _tenths = tenths;
            _text.SetText($"{tenths / 10}.{tenths % 10}s");
        }
    }

    // From where the hand of the clock is, past the corners it didn't get to yet, back to the top
    private void DrawSweep(float progress) {
        Graphics.Clear();
        Graphics.BeginFill(0x000000, 0.8f);
        Graphics.MoveTo(_half, _half);
        LineToEdge(progress);
        for (var corner = 0.125f; corner < 1; corner += 0.25f) {
            if (corner > progress) {
                LineToEdge(corner);
            }
        }
        LineToEdge(1);
        Graphics.EndFill();
    }

    private void LineToEdge(float turn) {
        var (sin, cos) = MathF.SinCos(turn * MathF.Tau);
        var scale = _half / Math.Max(Math.Abs(sin), Math.Abs(cos));
        Graphics.LineTo(_half + sin * scale, _half - cos * scale);
    }
}
