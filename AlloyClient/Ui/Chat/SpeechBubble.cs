using Alloy.Engine;
using AlloyClient.Game;
using AlloyClient.Game.Objects;
using AlloyClient.Game.Objects.Components;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Ui.Chat;

public record struct SpeechData(Entity Owner, string Text, string Recipient, SpeechColors Colors = SpeechColors.Default, bool Bold = false, int LifetimeMs = 5000);

public sealed class SpeechBubble : Sprite {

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
        _lifetime = time + data.LifetimeMs;
        _owner = data.Owner;
        var type = data.Colors;
        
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
            SpeechColors.New => (0xE6E6E6u, 0xFFFFFFu, 0x5A8025u),
            SpeechColors.Hurry => (0x5B2626u, 0xFC8642u, 0xFC8642u),
            SpeechColors.Discount => (0x608033u, 0xFFFF8Fu, 0xFFFF8Fu),
            _ => (0xE1DFDCu, 0xFFFFFFu, 0x545454u)
        };
        
        var txt = new RichText(new TextConfig { Text = RichText.Escape(data.Text, ChatSymbols.Allowed), FontSize = 15, FontType = data.Bold ? FontType.Bold : FontType.Normal, Color = Color.RGB(colors.Item3), MaxWidth = 120 });
        var width = Math.Max(txt.Width, MinWidth);
        width += width % 2; // even, so the tail is exactly in the middle
        
        txt.X = Padding + (width - txt.Width) / 2;
        txt.Y = Padding;
        
        DrawBubble(width, txt.Height, colors.Item1, colors.Item2);
        AddChild(txt);

        MouseEnabled = false; // the bubble is drawn on this sprite, it shouldn't block clicks
        Anchor = UiAnchor.BottomMiddle; // the tail's tip
    }
    
    private void DrawBubble(int width, int height, uint background, uint outline) {
        var right = width + Padding * 2;
        var bottom = height + Padding * 2;
        var middle = right / 2f;
        
        Graphics.SetGlow(GlowWidth, 0x000000, GlowAlpha);
        Graphics.SetOutline(OutlineWidth, outline);
        Graphics.BeginFill(background);
        
        Graphics.MoveTo(0, Cut);
        Graphics.LineTo(Cut, 0);
        Graphics.LineTo(right - Cut, 0);
        Graphics.LineTo(right, Cut);
        Graphics.LineTo(right, bottom - Cut);
        Graphics.LineTo(right - Cut, bottom);
        
        Graphics.LineTo(middle + TailWidth / 2f, bottom);
        Graphics.LineTo(middle, bottom + TailHeight);
        Graphics.LineTo(middle - TailWidth / 2f, bottom);
        
        Graphics.LineTo(Cut, bottom);
        Graphics.LineTo(0, bottom - Cut);
        Graphics.LineTo(0, Cut);
        
        Graphics.EndFill();
    }

    public bool Update(in GameTime gameTime, in Camera camera) {
        if (_lifetime < gameTime.TotalMs || !Map.Entities.TryGetValue(_owner.ObjectId, out var owner) || owner != _owner) {
            return false;
        }

        Visible = _owner.Visible;
        
        // The tail points at the middle of the effect icons' row
        var z = _owner.Z - _owner.HeightOffset + EffectIcons.Size / 2f;
        var pos = camera.WorldToScreen(new Vector3(_owner.Position, z) + _owner.GetScreenPosOffset(), Stage.Dimensions);
        
        Scale = new Vector2(Camera.EntityUiScale);
        X = pos.X;
        Y = pos.Y;
        return true;
    }
}