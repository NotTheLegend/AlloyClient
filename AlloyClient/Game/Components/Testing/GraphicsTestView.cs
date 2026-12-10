using System;
using System.Diagnostics;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Panels;

namespace AlloyClient.Game.Components.Testing;

/// <summary>
/// Polygon / Graphics feature test grid: fills, shapes, lines, curves, outline, glow, multiple fills, hit testing, transforms.
/// Opened in game with <see cref="Settings.GraphicsTest"/>
/// </summary>
public sealed class GraphicsTestView : Overlay {

    private const int Columns = 6;
    private const int CellWidth = 205;
    private const int CellHeight = 138;
    private const int MarginX = 25;
    private const int MarginY = 10;
    private const int ShapeSize = 100; // most shapes draw inside 0..100 local, centred in the cell

    private Polygon _spinner;
    private Polygon _pulse;
    private Polygon _scaled;

    private readonly long _startTime = Stopwatch.GetTimestamp();

    public GraphicsTestView() {
        AddChild(new ColorRect(new ColorRectConfig {
            Width = Settings.DefaultScreenWidth, Height = Settings.DefaultScreenHeight, Color = Color.RGB(0x202020, 0.4f)
        }));

        var i = 0;

        // ---- Row 1: basic fills ----

        Cell(i++, "DrawRect").Graphics.Draw(g => {
            g.BeginFill(0xE04040);
            g.DrawRect(0, 10, 100, 80);
            g.EndFill();
        });

        Cell(i++, "DrawCircle").Graphics.Draw(g => {
            g.BeginFill(0x40A0E0);
            g.DrawCircle(50, 50, 50);
            g.EndFill();
        });

        Cell(i++, "DrawEllipse").Graphics.Draw(g => {
            g.BeginFill(0x40E080);
            g.DrawEllipse(0, 20, 100, 60);
            g.EndFill();
        });

        Cell(i++, "Octagon").Graphics.Draw(g => {
            g.BeginFill(0xE0C040);
            g.DrawRegularPolygon(50, 50, 50, 8);
            g.EndFill();
        });

        Cell(i++, "Triangle (rot 45)").Graphics.Draw(g => {
            g.BeginFill(0xC060E0);
            g.DrawRegularPolygon(50, 55, 50, 3, MathF.PI / 4f);
            g.EndFill();
        });

        Cell(i++, "Star (LineTo)").Graphics.Draw(g => {
            g.BeginFill(0xFFD700);
            StarPath(g, 50, 50, 50, 22, 5);
            g.EndFill();
        });

        // ---- Row 2: outline / glow ----

        var outlined = Cell(i++, "Outline 4px");
        outlined.Graphics.SetOutline(4, 0xFFFFFF);
        outlined.Graphics.Draw(g => {
            g.BeginFill(0x3060C0);
            g.DrawRegularPolygon(50, 50, 50, 8);
            g.EndFill();
        });

        var glowing = Cell(i++, "Glow 12px");
        glowing.Graphics.SetGlow(12, 0x40FFFF, 0.8f);
        glowing.Graphics.Draw(g => {
            g.BeginFill(0x206060);
            g.DrawRegularPolygon(50, 50, 40, 6);
            g.EndFill();
        });

        var both = Cell(i++, "Outline + glow");
        both.Graphics.SetOutline(3, 0x000000);
        both.Graphics.SetGlow(10, 0xFFC800, 0.7f);
        both.Graphics.Draw(g => {
            g.BeginFill(0xE06020);
            g.DrawCircle(50, 50, 42);
            g.EndFill();
        });

        var lateStyle = Cell(i++, "Style set after draw");
        lateStyle.Graphics.Draw(g => {
            g.BeginFill(0x60C060);
            g.DrawRect(10, 10, 80, 80);
            g.EndFill();
        });
        lateStyle.Graphics.SetOutline(5, 0x204020); // rebuilds the existing fill
        lateStyle.Graphics.SetGlow(8, 0x80FF80, 0.6f);

        var star = Cell(i++, "Star outline + glow");
        star.Graphics.SetOutline(2, 0x804000);
        star.Graphics.SetGlow(6, 0xFFFF80, 0.8f);
        star.Graphics.Draw(g => {
            g.BeginFill(0xFFD700);
            StarPath(g, 50, 50, 46, 22, 5);
            g.EndFill();
        });

        var thin = Cell(i++, "Thin shapes, 1px outline");
        thin.Graphics.SetOutline(1, 0xFFFFFF);
        thin.Graphics.Draw(g => {
            g.BeginFill(0x8040C0);
            g.DrawRect(0, 20, 100, 6);
            g.DrawRegularPolygon(50, 65, 30, 3);
            g.EndFill();
        });

        // ---- Row 3: lines and curves ----

        Cell(i++, "LineStyle polyline").Graphics.Draw(g => {
            g.LineStyle(3, 0xFFFFFF);
            g.MoveTo(0, 80);
            g.LineTo(25, 20);
            g.LineTo(50, 70);
            g.LineTo(75, 10);
            g.LineTo(100, 60);
        });

        Cell(i++, "Fill + 2px line on top").Graphics.Draw(g => {
            g.LineStyle(2, 0xFFFFFF);
            g.BeginFill(0x404080);
            g.DrawRegularPolygon(50, 50, 48, 5);
            g.EndFill();
        });

        var bulge = Cell(i++, "CurveTo bulge out + outline");
        bulge.Graphics.SetOutline(3, 0x104030);
        bulge.Graphics.Draw(g => {
            g.BeginFill(0x40C0A0);
            g.MoveTo(0, 90);
            g.CurveTo(50, -40, 100, 90);
            g.LineTo(0, 90);
            g.EndFill();
        });

        var dip = Cell(i++, "CurveTo dip in + outline");
        dip.Graphics.SetOutline(3, 0x403010);
        dip.Graphics.Draw(g => {
            g.BeginFill(0xC0A040);
            g.MoveTo(0, 0);
            g.LineTo(100, 0);
            g.LineTo(100, 100);
            g.CurveTo(50, 30, 0, 100);
            g.LineTo(0, 0);
            g.EndFill();
        });

        var lens = Cell(i++, "Lens (2 curves) + outline");
        lens.Graphics.SetOutline(3, 0xFFFFFF);
        lens.Graphics.Draw(g => {
            g.BeginFill(0xA040A0);
            g.MoveTo(0, 50);
            g.CurveTo(50, -10, 100, 50);
            g.CurveTo(50, 110, 0, 50);
            g.EndFill();
        });

        var bell = Cell(i++, "Curve lines (no fill)");
        bell.Graphics.Draw(g => {
            g.LineStyle(2, 0xFF8080);
            g.MoveTo(0, 50);
            g.CurveTo(25, -10, 50, 50);
            g.CurveTo(75, 110, 100, 50);
        });

        // ---- Row 4: several at once / interaction / transforms ----

        Cell(i++, "3 fills, 1 Graphics").Graphics.Draw(g => {
            g.BeginFill(0xE04040, 0.8f);
            g.DrawCircle(35, 40, 30);
            g.BeginFill(0x40E040, 0.8f); // BeginFill closes the previous fill
            g.DrawCircle(65, 40, 30);
            g.BeginFill(0x4040E0, 0.8f);
            g.DrawCircle(50, 70, 30);
            g.EndFill();
        });

        Cell(i++, "MoveTo sub paths").Graphics.Draw(g => {
            g.BeginFill(0x60A0E0);
            g.DrawRect(0, 0, 40, 40);
            g.DrawRect(60, 60, 40, 40); // same fill, new sub path
            g.DrawRegularPolygon(80, 20, 20, 6);
            g.EndFill();
        });

        var hover = Cell(i++, "Hover me (hit test)");
        DrawHoverShape(hover, false);
        hover.AddEventListener(MouseEvent.MouseOver, () => DrawHoverShape(hover, true));
        hover.AddEventListener(MouseEvent.MouseOut, () => DrawHoverShape(hover, false));

        _spinner = Cell(i++, "Rotating, curves + glow");
        _spinner.Graphics.SetOutline(2, 0xFFFFFF);
        _spinner.Graphics.SetGlow(8, 0xFF40FF, 0.7f);
        _spinner.Graphics.Draw(g => {
            g.BeginFill(0x802080);
            g.MoveTo(-40, 0);
            g.CurveTo(0, -60, 40, 0);
            g.CurveTo(0, 60, -40, 0);
            g.EndFill();
        });
        _spinner.X += 50; // spins around its own origin, which is the lens centre
        _spinner.Y += 50;

        _pulse = Cell(i++, "Scale pulse, AA check");
        _pulse.Graphics.SetOutline(2, 0x000000);
        _pulse.Graphics.Draw(g => {
            g.BeginFill(0xF0F0F0);
            g.DrawRegularPolygon(0, 0, 40, 8);
            g.EndFill();
        });
        _pulse.X += 50;
        _pulse.Y += 50;

        _scaled = Cell(i++, "Translucent overlap");
        _scaled.Alpha = 0.6f;
        _scaled.Graphics.Draw(g => {
            g.BeginFill(0xFF4040);
            g.DrawRect(0, 0, 70, 70);
            g.EndFill();
        });
        var overlap = Cell(i - 1, null);
        overlap.Alpha = 0.6f;
        overlap.Graphics.Draw(g => {
            g.BeginFill(0x4040FF);
            g.DrawCircle(65, 65, 35);
            g.EndFill();
        });

        // ---- Row 5: outline colours / combinations ----

        // Per edge outline/glow colours: one octagon, each side styled before it's drawn
        uint[] rainbow = [0xFF4040, 0xFFA040, 0xFFFF40, 0x40FF40, 0x40FFFF, 0x4080FF, 0xA040FF, 0xFF40C0];
        var octagon = Cell(i++, "Per edge outline + glow");
        octagon.Graphics.SetOutline(4);
        octagon.Graphics.SetGlow(10);
        octagon.Graphics.Draw(g => {
            g.BeginFill(0x303030);
            for (var side = 0; side <= 8; side++) {
                var angle = -MathF.PI / 2f + side * MathF.Tau / 8f;
                var x = 50 + MathF.Cos(angle) * 44;
                var y = 50 + MathF.Sin(angle) * 44;
                if (side == 0) {
                    g.MoveTo(x, y);
                } else {
                    g.EdgeStyle(rainbow[side - 1], rainbow[side - 1], 1f, 0.8f);
                    g.LineTo(x, y);
                }
            }
            g.EndFill();
        });

        var stacked = Cell(i++, "Stacked fills, 3 outline colours");
        stacked.Graphics.SetOutline(5);
        stacked.Graphics.Draw(g => {
            g.BeginFill(0xFFFFFF, 1f, 0xFF4040);
            g.DrawCircle(50, 50, 50);
            g.BeginFill(0xFFFFFF, 1f, 0xFFFF40);
            g.DrawCircle(50, 50, 38);
            g.BeginFill(0x202020, 1f, 0x4080FF);
            g.DrawCircle(50, 50, 26);
            g.EndFill();
        });

        var translucent = Cell(i++, "Translucent 6px outline");
        translucent.Graphics.SetOutline(6, 0xFFFFFF, 0.4f);
        translucent.Graphics.Draw(g => {
            g.BeginFill(0xC03030);
            g.DrawRect(5, 5, 90, 90);
            g.EndFill();
        });

        var thick = Cell(i++, "Thick 14px outline");
        thick.Graphics.SetOutline(14, 0x40E0E0);
        thick.Graphics.Draw(g => {
            g.BeginFill(0x206060);
            g.DrawRegularPolygon(50, 50, 50, 8);
            g.EndFill();
        });

        var curvedGlow = Cell(i++, "Curves + outline + glow");
        curvedGlow.Graphics.SetOutline(3, 0xFFFFFF);
        curvedGlow.Graphics.SetGlow(10, 0xFF8040, 0.7f);
        curvedGlow.Graphics.Draw(g => {
            // Corners kept >= 65 degrees, slivers thinner than about twice the outline can't render cleanly
            g.BeginFill(0xC04020);
            g.MoveTo(0, 0);
            g.LineTo(100, 0);
            g.LineTo(100, 100);
            g.LineTo(70, 100);
            g.CurveTo(50, 45, 30, 100);
            g.LineTo(0, 100);
            g.CurveTo(25, 50, 0, 0);
            g.EndFill();
        });

        // C shape: no point sees inside both arms, so it can't be fanned. Should log a warning and show overlapping (darker) triangles
        var invalid = Cell(i++, "Invalid C (warns)");
        invalid.Graphics.BeginFill(0xFF0000, 0.5f);
        invalid.Graphics.MoveTo(0, 0);
        invalid.Graphics.LineTo(100, 0);
        invalid.Graphics.LineTo(100, 30);
        invalid.Graphics.LineTo(30, 30);
        invalid.Graphics.LineTo(30, 70);
        invalid.Graphics.LineTo(100, 70);
        invalid.Graphics.LineTo(100, 100);
        invalid.Graphics.LineTo(0, 100);
        invalid.Graphics.EndFill();

        var closeButton = new TextButton(new TextButtonConfig {
            Text = "close",
            FontSize = 20,
            FontType = FontType.Bold,
            OnClicked = OnClose,
            X = Settings.DefaultScreenWidth - 10,
            Y = 4,
            Anchor = UiAnchor.TopRight
        });
        AddChild(closeButton);
    }

    protected override void OnAddedToStage() => AddEventListener(Event.EnterFrame, OnEnterFrame);

    protected override void OnRemovedFromStage() => RemoveEventListener(Event.EnterFrame, OnEnterFrame);

    protected override void OnResize(ResizeEvent args) {
        Scale = Stage.ScreenScale;
    }

    private void OnEnterFrame() {
        var seconds = (float)Stopwatch.GetElapsedTime(_startTime).TotalSeconds;
        _spinner.Rotation = seconds;
        _pulse.Scale = new OpenTK.Mathematics.Vector2(0.5f + 0.75f * (0.5f + 0.5f * MathF.Sin(seconds * 1.5f)));
    }

    private void OnClose() {
        CloseOverlay();
        UserInput.SetManualFocus(true);
    }

    private static void DrawHoverShape(Polygon polygon, bool hovered) {
        polygon.Graphics.Clear();
        polygon.Graphics.SetGlow(hovered ? 10 : 0, 0xFFFFFF, 0.8f);
        polygon.Graphics.Draw(g => {
            g.BeginFill(hovered ? 0x40E040u : 0x408040u);
            StarPath(g, 50, 50, 48, 20, 6); // hit area follows the star's triangles, not its box
            g.EndFill();
        });
    }

    private static void StarPath(Graphics g, float cx, float cy, float outer, float inner, int points) {
        for (var p = 0; p <= points * 2; p++) {
            var angle = -MathF.PI / 2f + p * MathF.PI / points;
            var radius = p % 2 == 0 ? outer : inner;
            var x = cx + MathF.Cos(angle) * radius;
            var y = cy + MathF.Sin(angle) * radius;
            if (p == 0) {
                g.MoveTo(x, y);
            } else {
                g.LineTo(x, y);
            }
        }
    }

    /// <summary>
    /// New polygon positioned in grid cell <paramref name="index"/>, with a label above it
    /// </summary>
    private Polygon Cell(int index, string label) {
        var x = MarginX + index % Columns * CellWidth + (CellWidth - ShapeSize) / 2 - 20;
        var y = MarginY + index / Columns * CellHeight + 28;

        var polygon = new Polygon { X = x, Y = y };
        AddChild(polygon);

        if (label != null) {
            AddLabel(x - 20, y - 26, label);
        }

        return polygon;
    }

    private void AddLabel(int x, int y, string text) {
        AddChild(new SimpleText(new TextConfig {
            Text = text, FontSize = 15, X = x, Y = y, Color = Color.RGB(0xC0C0C0), OutlineThickness = 1
        }));
    }
}

internal static class GraphicsTestExtensions {
    /// <summary>
    /// Keeps the test cases compact: <c>polygon.Graphics.Draw(g => ...)</c>
    /// </summary>
    public static void Draw(this Graphics graphics, Action<Graphics> draw) => draw(graphics);
}
