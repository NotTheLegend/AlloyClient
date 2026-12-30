using System.Collections.Generic;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using AlloyClient.Assets;
using AlloyClient.Assets.Libraries;
using AlloyClient.Data;
using AlloyClient.Ui.Components;
using AlloyClient.Utils;

namespace AlloyClient.Game.Components;

/// <summary> Covers everything until our player is in the map, with its name and how difficult it is </summary>
public sealed class MapLoadingView : UiElement {

    private const int FadeMs = 580;
    private const int MinShownMs = 500; // local servers are so fast that it would only blink
    private const int CharacterSize = 96;
    private const int NameY = -130; // everything is from the middle of the screen
    private const int DifficultyY = 80;
    private const int MaxDifficulty = 5;
    private const int IndicatorSize = 38;
    private const int IndicatorGap = 29; // they have some space around them
    private const int IndicatorTextureSize = 56;
    private const int ContentFadeMs = 500;
    private const double WalkFrameMs = 200;
    private const uint EmptyColor = 0x272727;
    private const uint EmptyOutlineColor = 0x7A7A7A;

    // The gravestone from the texture
    private static readonly Vector2[] IndicatorShape = [
        new(12.5f, 17.5f), new(17.5f, 17.5f), new(17.5f, 12.5f), new(38.5f, 12.5f), new(38.5f, 17.5f), new(43.5f, 17.5f), new(43.5f, 48.5f), new(12.5f, 48.5f)
    ];

    private readonly ColorRect _background;
    private readonly Container _content = new();
    private readonly SimpleText _name;
    private readonly Container _difficulty = new();
    private readonly ObjectRect[] _indicators = new ObjectRect[MaxDifficulty];
    private readonly ObjectRect _character;
    private TextureData _textures;
    private int _frame = -1;
    private double _shownAt;
    private bool _isLoaded;

    public MapLoadingView() {
        _background = AddChild(new ColorRect(new ColorRectConfig()));
        AddChild(_content);
        _name = _content.AddChild(CreateText("Loading...", 38, NameY));
        _character = _content.AddChild(new ObjectRect(new ObjectRectConfig { X = -CharacterSize / 2, Y = -CharacterSize / 2, Width = CharacterSize, Height = CharacterSize }));
        _content.AddChild(_difficulty);
        AddIndicators();
        SetDifficulty(0);
        SetCharacter();
    }

    private void AddIndicators() {
        _difficulty.X = -(IndicatorGap * (MaxDifficulty - 1) + IndicatorSize) / 2;
        _difficulty.Y = DifficultyY;

        var empty = _difficulty.AddChild(new Polygon()).Graphics;
        empty.SetOutline(1, EmptyOutlineColor);
        var texture = TextureHelper.Create(Main.UiAtlas.GetAtlasData("MapLoading/DifficultyIndicator", 0), TextureType.UiAtlasLinear, false);
        for (var i = 0; i < MaxDifficulty; i++) {
            const float scale = (float)IndicatorSize / IndicatorTextureSize;
            empty.BeginFill(EmptyColor);
            for (var j = 0; j < IndicatorShape.Length; j++) {
                var (x, y) = (i * IndicatorGap + IndicatorShape[j].X * scale, IndicatorShape[j].Y * scale);
                if (j == 0) {
                    empty.MoveTo(x, y);
                } else {
                    empty.LineTo(x, y);
                }
            }
            empty.EndFill();

            _indicators[i] = _difficulty.AddChild(new ObjectRect(new ObjectRectConfig {
                Texture = texture, X = i * IndicatorGap, Width = IndicatorSize, Height = IndicatorSize, OutlineEnabled = false, GlowEnabled = false
            }));
        }
    }

    private static SimpleText CreateText(string text, int fontSize, int y) => new(new TextConfig {
        Text = text, FontSize = fontSize, FontType = FontType.Bold, Y = y, Anchor = UiAnchor.Middle
    });

    /// <summary> Has to be called before the last map is gone, it has what our player looks like </summary>
    public void Show(string name, int difficulty) {
        _name.SetText(name);
        SetDifficulty(difficulty);
        SetCharacter();

        _shownAt = Math.Max(_shownAt, Main.GetTime()); // later than now if the text is still fading in
        _isLoaded = false;
        Visible = true;
        MouseEnabled = MouseChildren = true;
        GTween.FromTo(this, TweenProperty.Alpha, 1f, 1f, 1); // it could still be fading out
    }

    /// <summary> It stays for a bit longer if it has just been shown </summary>
    public void Hide() => _isLoaded = true;

    private void FadeOut() {
        _isLoaded = false;
        MouseEnabled = MouseChildren = false;
        GTween.To(this, TweenProperty.Alpha, 0f, FadeMs, onDone: () => Visible = false);
    }

    private void SetDifficulty(int difficulty) {
        _difficulty.Visible = difficulty > 0; // the other ones are safe, or it depends on where you go
        for (var i = 0; i < MaxDifficulty; i++) {
            _indicators[i].Visible = i < difficulty;
        }
    }

    private void SetCharacter() {
        _textures = Map.LocalPlayer?.TextureData ?? GetSelectedLook();
        _character.Visible = _textures is { HasAnimationData: true };
        _frame = -1;
    }

    // The first map after the character list
    private static TextureData GetSelectedLook() {
        var (skin, type) = (GlobalData.SkinType, GlobalData.CharacterType);
        if (type == 0 && GlobalData.Get<CharacterListData>() is { } list && Array.Find(list.Characters, c => c.Id == GlobalData.SelectedCharacterId) is { } character) {
            (skin, type) = (character.SkinType, character.ObjectType);
        }

        return ObjectLibrary.TypeToTextureData.GetValueOrDefault(skin) ?? ObjectLibrary.TypeToTextureData.GetValueOrDefault(type);
    }

    private void OnEnterFrame() {
        if (_isLoaded && Main.GetTime() - _shownAt >= MinShownMs) {
            FadeOut();
        }

        if (!Visible || !_character.Visible) {
            return;
        }

        var frame = 1 + (int)(Main.GetTime() / WalkFrameMs) % 2;
        if (frame == _frame) {
            return;
        }

        _frame = frame;
        var frames = _textures.AnimatedTextures.FaceRight;
        _character.SetTexture(TextureHelper.Create(frames[frame].HasArea ? frames[frame] : frames[0], TextureType.GameAtlas));
    }

    // The menu has just faded to black, only what's over the background has to come in
    protected override void OnAddedToStage() {
        AddEventListener(Event.EnterFrame, OnEnterFrame);
        _shownAt = Main.GetTime() + ContentFadeMs;
        GTween.FromTo(_content, TweenProperty.Alpha, 0f, 1f, ContentFadeMs);
    }

    protected override void OnRemovedFromStage() => RemoveEventListener(Event.EnterFrame, OnEnterFrame);

    protected override void OnResize(ResizeEvent args) {
        _background.Resize(args.Width, args.Height);
        _content.X = args.Width / 2;
        _content.Y = args.Height / 2;
        _content.Scale = Stage.ScreenScale;
    }
}
