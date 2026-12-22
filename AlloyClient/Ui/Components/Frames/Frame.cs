using System.Collections.Generic;
using System.Threading.Tasks;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using AlloyClient.AppEngine;
using AlloyClient.Data;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Ui.Components.Panels;
using OpenTK.Platform;

namespace AlloyClient.Ui.Components.Frames;

public abstract class Frame : Overlay {

    private const int DefaultWidth = 384;
    private const int TitleHeight = 43;
    private const int FooterHeight = 72;
    private const int Cut = 5;
    private const int ContentX = 30;
    private const int LinkHeight = 27;

    private const uint TitleColor = 0x4D4D4D;
    private const uint BackgroundColor = 0x363636;
    private const uint OutlineColor = 0xFFFFFF;
    protected const uint TextColor = 0xB3B3B3;

    protected readonly TextButton LeftButton;
    protected readonly TextButton RightButton;

    private readonly Sprite _background = new();
    private readonly List<TextInputField> _inputFields = [];
    private readonly List<TextButton> _links = [];
    private readonly int _width;
    private int _contentY = TitleHeight + 18;
    
    protected Frame(string title, string leftButton, string rightButton, int width = DefaultWidth) {
        _width = width;
        Anchor = UiAnchor.Middle;
        AddChild(_background);

        AddChild(new SimpleText(new TextConfig {
            Text = title, FontSize = 16, Color = Color.RGB(TextColor), GlowStyle = new GlowStyle(Color.Black, 3), X = 15, Y = TitleHeight / 2, Anchor = UiAnchor.MiddleLeft
        }));

        LeftButton = CreateButton(leftButton, 24, FontType.Bold);
        LeftButton.X = 153;
        if (leftButton != "") {
            AddChild(LeftButton);
        }

        RightButton = CreateButton(rightButton, 24, FontType.Bold);
        RightButton.X = _width - 27 - RightButton.Width; // an anchor would put it off the left button's baseline
        AddChild(RightButton);
    }

    protected void AddContent(DisplayObject content, int height) {
        content.X = ContentX;
        content.Y = _contentY;
        AddChild(content);
        _contentY += height;
    }

    protected TextInputField AddInputField(string name, bool password) {
        var field = new TextInputField(name, password);
        _inputFields.Add(field);
        AddContent(field, TextInputField.FieldHeight);
        return field;
    }

    protected TextButton AddLink(string text) {
        var link = CreateButton(text, 16, FontType.Normal);
        _links.Add(link);
        AddContent(link, LinkHeight);
        return link;
    }

    private static TextButton CreateButton(string text, int fontSize, FontType fontType) => new(new TextButtonConfig {
        Text = text, FontSize = fontSize, FontType = fontType, InactiveColor = TextColor, GlowStyle = new GlowStyle(Color.Black, 3)
    });
    
    protected void SendRequest(Task<AppResponse> request, TextInputField errorField, Action onSuccess) {
        SetEnabled(false);
        AddEventListener((Task)request, state => { // as a plain task, or a request that throws never gets here
            var completed = state == TaskState.Completed;
            if (completed && request.Result.Success) {
                onSuccess();
                return;
            }

            GlobalData.Remove<AppRequestFailedFlag>(); // or the next try is aborted
            errorField.SetError(completed ? request.Result.Message : "Something went wrong, try again");
            SetEnabled(true);
        });
    }

    private void SetEnabled(bool enabled) {
        MouseChildren = enabled;
        LeftButton.SetState(enabled);
        RightButton.SetState(enabled);
        foreach (var link in _links) {
            link.SetState(enabled);
        }
    }

    protected override void OnAddedToStage() {
        var height = _contentY + FooterHeight;
        LeftButton.Y = RightButton.Y = height - 61;
        DrawBackground(height);

        if (_inputFields.Count > 0) {
            _inputFields[0].Focus();
            Stage.AddEventListener(KeyboardEvent.KeyDown, OnKeyDown);
        }
    }

    protected override void OnRemovedFromStage() => Stage.RemoveEventListener(KeyboardEvent.KeyDown, OnKeyDown);
    
    private void OnKeyDown(KeyboardEvent args) {
        if (args.Key != Key.Tab) {
            return;
        }

        var index = _inputFields.FindIndex(field => field.IsFocused); // -1 when none is
        if (args.Shift) {
            index = index <= 0 ? _inputFields.Count - 1 : index - 1;
        } else {
            index = (index + 1) % _inputFields.Count;
        }

        _inputFields[index].Focus();
    }

    protected override void OnResize(ResizeEvent args) {
        Scale = Stage.ScreenScale;
        X = args.Width / 2;
        Y = args.Height / 2;
    }

    private void DrawBackground(int height) {
        var g = _background.Graphics;
        g.Clear();
        g.SetOutline(1, OutlineColor);
        g.SetGlow(12, 0x000000, 0.5f);

        g.BeginFill(TitleColor);
        DrawCutRect(g, 0, 0, _width, height, Cut, Cut);
        g.EndFill();

        // over the title color, inside the outline
        g.BeginFill(BackgroundColor);
        g.EdgeStyle(Color.RGB(BackgroundColor), Color.Transparent);
        DrawCutRect(g, 1, TitleHeight, _width - 1, height - 1, 0, Cut - 0.6f);
        g.EndFill();
    }

    private static void DrawCutRect(VectorGraphics g, float left, float top, float right, float bottom, float topCut, float bottomCut) {
        g.MoveTo(left + topCut, top);
        g.LineTo(right - topCut, top);
        g.LineTo(right, top + topCut);
        g.LineTo(right, bottom - bottomCut);
        g.LineTo(right - bottomCut, bottom);
        g.LineTo(left + bottomCut, bottom);
        g.LineTo(left, bottom - bottomCut);
        g.LineTo(left, top + topCut);
    }
}