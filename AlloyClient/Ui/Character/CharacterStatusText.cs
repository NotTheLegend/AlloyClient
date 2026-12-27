using Alloy.Engine;
using AlloyClient.Game;
using AlloyClient.Game.Objects;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Character;

/// <summary> Text that floats up from an entity, looks the same as in the Flash client </summary>
public class CharacterStatusText : Sprite {
    // In Flash pixels, an 8x8 sprite is 40 of them
    private const float MaxDrift = 20;
    private const float FadeDrift = 15; // starts to fade out from here
    private const float Gap = 20; // from the top of the sprite to the middle of the text
    private const float TexelSize = 5;

    private readonly Entity _owner;
    private readonly double _lifetime;
    private readonly double _startTime;
    private readonly float _offsetX;
    private readonly float _driftX;
    
    public CharacterStatusText(Entity en, string text, uint color, double lifetime, double startTime, bool scattered) {
        _owner = en;
        _lifetime = lifetime;
        _startTime = startTime;

        if (scattered) {
            _offsetX = Random.Shared.PlusMinus(en.CurrentTexture.RawW() / 2f);
            _driftX = Random.Shared.PlusMinus(MaxDrift);
        }

        AddChild(new SimpleText(new TextConfig {
            Text = text,
            Color = Color.RGB(color),
            FontSize = 24,
            FontType = FontType.Bold,
            GlowStyle = new GlowStyle(Color.Black, 3)
        }));

        Visible = false;
        Anchor = UiAnchor.Middle;
    }
    
    public bool Update(in GameTime gameTime, in Camera camera) {
        if (gameTime.TotalMs < _startTime) {
            return Map.Entities.TryGetValue(_owner.ObjectId, out var owner) && owner == _owner; // too late to show it if it's gone
        }

        var progress = (float)((gameTime.TotalMs - _startTime) / _lifetime);
        if (progress > 1) {
            return false;
        }

        Visible = _owner.Visible;
        Scale = new Vector2(Camera.EntityUiScale);
        
        // The top of the sprite includes a texel of padding
        var drift = progress * MaxDrift;
        var x = _offsetX + progress * _driftX;
        var y = Gap - TexelSize * _owner.Size / Entity.DefaultScale + drift;
        
        var pos = camera.WorldToScreen(new Vector3(_owner.Position, _owner.Z - _owner.HeightOffset) + _owner.GetScreenPosOffset(), Stage.Dimensions);
        X = pos.X + (int)MathF.Round(x * Camera.EntityUiScale);
        Y = pos.Y - (int)MathF.Round(y * Camera.EntityUiScale);
        Alpha = drift > FadeDrift ? FadeDrift / drift : 1f;
        return true;
    }
}
