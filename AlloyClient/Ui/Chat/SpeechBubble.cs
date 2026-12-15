using Alloy.Engine;
using AlloyClient.Game;
using AlloyClient.Game.Objects;
using AlloyClient.Game.Objects.Components;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Ui.Chat;

public record struct SpeechData(Entity Owner, string Text, string Recipient);

public sealed class SpeechBubble : Sprite {

    private const double DefaultLifetimeMs = 5000;

    private const int Padding = 6; // between the text and the bubble's edge
    private const int Cut = 4;
    private const int OutlineWidth = 2;
    private const int TailWidth = 16;
    private const int TailHeight = 12;
    private const int MinWidth = TailWidth; // keeps the tail between the bottom corners on short messages

    // Closest match to flash's DropShadowFilter(0, 0, 0, 1, 16, 16), which fades linearly from half alpha over 8px.
    // The vector glow fades with a square falloff, so it's wider to add up to the same amount of shadow
    private const int GlowWidth = 6;
    private const float GlowAlpha = 0.5f;

    private readonly double _lifetime;
    private readonly Entity _owner;

    public SpeechBubble(SpeechData data, double time) {
        _lifetime = time + DefaultLifetimeMs;
        _owner = data.Owner;
        var type = SpeechColors.Default;
        
        switch (data.Recipient) {
            case "*Guild*":
                type = SpeechColors.Guild;
                break;
            case "*Party*":
                type = SpeechColors.Party;
                break;
            default: {
                if (!string.IsNullOrEmpty(data.Recipient)) {
                    type = SpeechColors.Tell;
                    break;
                }

                if (_owner.Properties.IsEnemy)
                    type = SpeechColors.Enemy; 
                break;
            }
        }

        // colors = (background, outline, text)
        var colors = type switch {
            SpeechColors.Enemy => (0x561F1Cu, 0xFC8642u, 0xCDC0BFu),
            SpeechColors.Tell => (0x260AB6u, 0x00F0FFu, 0xD3CCF7u),
            SpeechColors.Guild => (0x3E8A00u, 0xA6FF5Du, 0xD3F7CCu),
            SpeechColors.Party => (0x6428AFu, 0xB478FFu, 0xF0C8E6u),
            _ => (0xE1DFDCu, 0xFFFFFFu, 0x545454u)
        };
        
        var txt = new RichText(new TextConfig { Text = RichText.Escape(data.Text, ChatSymbols.Allowed), FontSize = 15, Color = Color.RGB(colors.Item3), MaxWidth = 120 });
        var width = Math.Max(txt.Width, MinWidth);
        width += width % 2; // even, so the tail is exactly in the middle
        
        // The tail's tip is at (0, 0), an anchor would count the glow as part of the bubble
        txt.X = -txt.Width / 2;
        txt.Y = -(txt.Height + Padding + TailHeight);
        
        DrawBubble(width, txt.Height, colors.Item1, colors.Item2);
        AddChild(txt);

        MouseEnabled = false; // the bubble is drawn on this sprite, it shouldn't block clicks
    }

    /// <summary> Cut edge box with room for width x height inside its padding, and a tail pointing down to (0, 0) </summary>
    private void DrawBubble(int width, int height, uint background, uint outline) {
        const int bottom = -TailHeight;
        var top = bottom - height - Padding * 2;
        var right = width / 2 + Padding;
        var left = -right;
        
        Graphics.SetGlow(GlowWidth, 0x000000, GlowAlpha);
        Graphics.SetOutline(OutlineWidth, outline);
        Graphics.BeginFill(background);
        
        Graphics.MoveTo(left, top + Cut);
        Graphics.LineTo(left + Cut, top);
        Graphics.LineTo(right - Cut, top);
        Graphics.LineTo(right, top + Cut);
        Graphics.LineTo(right, bottom - Cut);
        Graphics.LineTo(right - Cut, bottom);
        
        Graphics.LineTo(TailWidth / 2f, bottom);
        Graphics.LineTo(0, 0);
        Graphics.LineTo(-TailWidth / 2f, bottom);
        
        Graphics.LineTo(left + Cut, bottom);
        Graphics.LineTo(left, bottom - Cut);
        Graphics.LineTo(left, top + Cut);
        
        Graphics.EndFill();
    }

    public bool Update(in GameTime gameTime, in Camera camera) {
        if (_lifetime < gameTime.TotalMs || _owner == null) {
            return false;
        }
        
        // The tail points at the middle of the effect icons' row
        var z = _owner.Z - _owner.HeightOffset + EffectIcons.Size / 2f;
        var pos = camera.WorldToScreen(new Vector3(_owner.X, _owner.Y, z), Stage.Dimensions);
        
        Scale = new Vector2(Settings.CameraZoom);
        X = pos.X;
        Y = pos.Y;
        return true;
    }
}