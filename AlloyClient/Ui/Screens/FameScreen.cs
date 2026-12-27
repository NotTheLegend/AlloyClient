using System.Collections.Generic;
using System.Globalization;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using AlloyClient.AppEngine;
using AlloyClient.Assets.Libraries;
using AlloyClient.Data;
using AlloyClient.Display;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Ui.Components.Graphics;
using AlloyClient.Ui.Screens.Components;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Screens;

public class FameScreen : ScreenBase {

    private const int BoxWidth = 1045;
    private const int BoxY = 379;
    private const int FooterHeight = 161;
    private const int FrameSize = 232;
    private const int FrameY = 24;
    private const int IconSize = 155;
    private const int LineHeight = 34;
    private const int NextLineTime = 500;
    private const uint TitleColor = 0xCCCCCC;
    private const uint StatColor = 0x57AD62;

    private readonly Container _content = new();
    private readonly Sprite _border;
    private readonly ScrollableContainerV _scores;
    private readonly Container _total;
    private readonly SimpleText _message;
    private readonly MenuBarButton _continueButton;
    private readonly Action _onContinue;
    private readonly bool _isNewDeath;
    private readonly Queue<ScoreLine> _nextLines = [];
    private readonly Timer _lineTimer = new(NextLineTime);

    // You just died: the scores come in one by one, then it's on to the legends and the characters
    public FameScreen(int accountId, int charId) : this(accountId, charId, true, () => ScreenManager.FadeTo(new LegendsScreen(() => new CharacterListScreen()))) {
        Audio.SfxChannel.Play("Effects/death_screen.ogg");
        _lineTimer.AddEventListener(TimerEvent.Timer, ShowNextLine);
        AddEventListener(Event.AddedToStage, _lineTimer.Start);
        AddEventListener(Event.RemovedFromStage, _lineTimer.Stop);
    }

    public FameScreen(int accountId, int charId, Screen previous) : this(accountId, charId, false, () => ScreenManager.FadeTo(previous)) { }

    private FameScreen(int accountId, int charId, bool isNewDeath, Action onContinue) {
        _isNewDeath = isNewDeath;
        _onContinue = onContinue;
        AddChild(_content);
        _content.Visible = false;
        _border = _content.AddChild(new Sprite());
        _border.Y = BoxY;
        _scores = _content.AddChild(new ScrollableContainerV(new ScrollableContainerConfig { Y = BoxY, Width = BoxWidth, Padding = 6 }));
        _total = _content.AddChild(new Container());

        _message = AddChild(CreateText("Loading...", 0, 29, 0xB3B3B3));
        _message.Anchor = UiAnchor.Middle;

        _continueButton = AddChild(new MenuBarButton("continue", 55, onContinue));
        _continueButton.Anchor = UiAnchor.Middle;

        AddEventListener(AppRequests.GetFame(accountId, charId), ShowFame);
    }

    public override DisplayObject MainTarget => _continueButton;

    public override void OnCancel() => _onContinue();

    private static SimpleText CreateText(string text, int y, int fontSize, uint color) => new(new TextConfig {
        Text = text, X = BoxWidth / 2, Y = y, FontSize = fontSize, FontType = FontType.Bold, Color = Color.RGB(color), GlowStyle = new GlowStyle(Color.Black, 3), Anchor = UiAnchor.TopMiddle
    });

    private void ShowFame(FameData fame) {
        GlobalData.Remove<AppRequestFailedFlag>();
        _message.SetText(fame.Error);
        if (fame.Error != "") {
            return;
        }

        var character = fame.Character;
        _content.AddChild(new ObjectRect(new ObjectRectConfig { Texture = TextureHelper.FromUiAtlas("FameBackground/FameBackground", 0, false), X = (BoxWidth - FrameSize) / 2, Y = FrameY, Width = FrameSize, Height = FrameSize }));
        _content.AddChild(new CharacterIcon(character, (BoxWidth - IconSize) / 2, FrameY + (FrameSize - IconSize) / 2, IconSize));
        _content.AddChild(CreateText($"{fame.Name}, Level {character.Level} {ObjectLibrary.TypeToObjectProps[character.ObjectType].DisplayName}", 270, 46, TitleColor));

        var date = fame.DeathDate.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture);
        _content.AddChild(CreateText(fame.Killer == "" ? $"died {date}" : $"killed on {date} by {fame.Killer}", 326, 29, TitleColor));

        foreach (var (name, value, unit) in fame.Stats) {
            AddScore(new ScoreLine(name, "", value, unit, StatColor));
        }

        AddScore(new ScoreLine("Base Fame Earned", "", fame.BaseFame, "", ScoreLine.FameColor));
        foreach (var bonus in fame.Bonuses) {
            var line = AddScore(new ScoreLine($"Bonus: {bonus.Name}", "+", bonus.Fame, "", ScoreLine.FameColor));
            if (bonus.Description != "") {
                line.SetTooltip(bonus.Description);
            }
        }

        var total = new ScoreLine("Total Fame Earned", "", fame.TotalFame, "", ScoreLine.FameColor, 29, TitleColor);
        if (_isNewDeath) {
            total.CountUp();
        }

        _total.AddChild(total);
        _content.Visible = true;
        _scores.SetPosition(1); // the fame is at the end
    }

    private ScoreLine AddScore(ScoreLine line) {
        if (_isNewDeath) {
            line.CountUp();
            _nextLines.Enqueue(line);
        } else {
            ShowLine(line);
        }

        return line;
    }

    private void ShowNextLine() {
        if (_nextLines.TryDequeue(out var line)) {
            ShowLine(line);
            _scores.SetPosition(1);
        }
    }

    private void ShowLine(ScoreLine line) {
        line.Y = _scores.Content.NumChildren * LineHeight;
        _scores.Content.AddChild(line);
    }

    protected override void OnResize(ResizeEvent args) {
        var scale = Stage.ScreenScale;
        var boxHeight = (int)(args.Height / scale.Y) - BoxY - FooterHeight;

        _content.Scale = scale;
        _content.X = (args.Width - (int)(BoxWidth * scale.X)) / 2;
        _scores.Resize(BoxWidth, boxHeight);
        _total.Y = BoxY + boxHeight + 6;

        _border.Graphics.Clear();
        _border.Graphics.LineStyle(1, 0x494949);
        _border.Graphics.DrawRect(0, 0, BoxWidth, boxHeight);

        _message.Scale = scale;
        _message.X = args.Width / 2;
        _message.Y = args.Height / 2;

        _continueButton.Scale = scale;
        _continueButton.X = args.Width / 2;
        _continueButton.Y = args.Height - (int)(MenuBar.CenterY * scale.Y);

        base.OnResize(args);
    }
}
