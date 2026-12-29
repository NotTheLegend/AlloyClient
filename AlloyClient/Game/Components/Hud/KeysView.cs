using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Signals;
using AlloyClient.Utils;

namespace AlloyClient.Game.Components.Hud;

/// <summary> The keys that were found, for the dungeons that have them. Same as the Flash client </summary>
public sealed class KeysView : Sprite {

    public const int ViewWidth = 176;
    public const int ViewHeight = 36;

    private const int KeyWidth = 32;
    private const int KeyHeight = 12;
    private const int KeyGap = 40;
    private const int KeyMargin = 12;

    private static readonly (string Color, string Texture)[] Keys = [("purple", "KeysPurple"), ("green", "KeysGreen"), ("red", "KeysRed"), ("yellow", "KeysYellow")];

    /// <summary> With the color of the key </summary>
    public static readonly SingleSignal<string> OnKeyFound = new();

    private readonly ObjectRect[] _keys = new ObjectRect[Keys.Length];

    public KeysView() {
        MouseEnabled = false;
        MouseChildren = false;

        AddChild(CreateImage("KeysBackground", 0, 0, ViewWidth, ViewHeight));
        for (var i = 0; i < Keys.Length; i++) {
            _keys[i] = AddChild(CreateImage(Keys[i].Texture, KeyMargin + KeyGap * i, KeyMargin, KeyWidth, KeyHeight));
        }

        OnNewMap(null);
        OnKeyFound.Set(ShowKey);
    }

    private static ObjectRect CreateImage(string texture, int x, int y, int width, int height) => new(new ObjectRectConfig {
        Texture = TextureHelper.FromUiAtlas(texture, padding: false), X = x, Y = y, Width = width, Height = height, OutlineEnabled = false, GlowEnabled = false
    });

    public void OnNewMap(string name) {
        Visible = name == Const.DavyJonesName;
        foreach (var key in _keys) {
            key.Visible = false;
        }
    }

    private void ShowKey(string color) {
        for (var i = 0; i < Keys.Length; i++) {
            if (Keys[i].Color == color) {
                _keys[i].Visible = true;
                Visible = true;
            }
        }
    }
}
