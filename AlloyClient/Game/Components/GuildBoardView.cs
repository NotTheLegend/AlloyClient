using System.Threading.Tasks;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.AppEngine;
using AlloyClient.Data;
using AlloyClient.Game.Objects.Enums;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Ui.Components.Panels;
using OpenTK.Platform;

namespace AlloyClient.Game.Components;

/// <summary> What the officers want the rest of the guild to know </summary>
public sealed class GuildBoardView : Overlay {

    private const int MaxLength = 4000; // same as the server
    private const int Margin = 10;
    private const int TextWidth = 533;
    private const int TextHeight = 533;
    private const int ScrollbarSpace = 22;
    private const int ViewWidth = TextWidth + ScrollbarSpace + Margin * 2;
    private const int ButtonWidth = 144;
    private const int ButtonHeight = 32;
    private const int ButtonY = TextHeight + Margin * 2;
    private const int ViewHeight = ButtonY + ButtonHeight + Margin;
    private const int FontSize = 21;
    private const uint TextColor = 0xB3B3B3;

    private readonly bool _canEdit = Map.LocalPlayer.GuildRank >= (int)GuildRank.Officer;
    private readonly ScrollableContainerV _content;
    private readonly CutEdgeButton _editButton;
    private readonly CutEdgeButton _closeButton;
    private readonly CutEdgeButton _cancelButton;
    private readonly CutEdgeButton _saveButton;

    private string _text = "";
    private TextArea _editor; // null while it's only being read
    private bool _isClosing;

    public GuildBoardView() {
        AddChild(new CutEdgePanel(0x333333, 0xFFFFFF, 2, 5, new DropShadow(16))).Resize(ViewWidth, ViewHeight);
        _content = AddChild(new ScrollableContainerV(new ScrollableContainerConfig { X = Margin, Y = Margin, Width = TextWidth + ScrollbarSpace, Height = TextHeight }));

        _editButton = AddButton("Edit", Margin, StartEditing);
        _cancelButton = AddButton("Cancel", Margin, () => ShowText(_text));
        _closeButton = AddButton("Close", ViewWidth - Margin - ButtonWidth, CloseOverlay);
        _saveButton = AddButton("Save", ViewWidth - Margin - ButtonWidth, Save);

        ShowMessage("Loading...");
        SendRequest(AppRequests.GetGuildBoard(), ShowMessage);
    }

    public override void CloseOverlay() {
        if (_isClosing) {
            return;
        }

        _isClosing = true;
        MouseChildren = false;
        Stage.RemoveEventListener(KeyboardEvent.KeyDown, OnKeyDown);
        base.CloseOverlay();
        UserInput.SetManualFocus(true);
    }

    protected override void OnAddedToStage() => Stage.AddEventListener(KeyboardEvent.KeyDown, OnKeyDown);

    protected override void OnRemovedFromStage() => Stage.RemoveEventListener(KeyboardEvent.KeyDown, OnKeyDown);

    protected override void OnResize(ResizeEvent args) {
        Scale = Stage.ScreenScale;
        X = (args.Width - (int)(ViewWidth * Scale.X)) / 2;
        Y = (args.Height - (int)(ViewHeight * Scale.Y)) / 2;
    }

    private void OnKeyDown(KeyboardEvent args) {
        if (args.Code != Scancode.Escape) {
            return;
        }

        args.StopImmediatePropagation(); // it can also be the key for the options
        if (_editor != null) {
            ShowText(_text);
        } else {
            CloseOverlay();
        }
    }

    private CutEdgeButton AddButton(string text, int x, Action onClick) {
        var button = AddChild(new CutEdgeButton(text, ButtonWidth, ButtonHeight, 19));
        button.X = x;
        button.Y = ButtonY;
        button.AddEventListener(MouseEvent.LeftClick, onClick);
        return button;
    }

    // Both requests answer with the text that the board has now
    private void SendRequest(Task<AppResponse> request, Action<string> onError) => AddEventListener((Task)request, state => {
        if (state == TaskState.Completed && request.Result.Success) {
            _text = request.Result.Message;
            ShowText(_text);
            return;
        }

        GlobalData.Remove<AppRequestFailedFlag>(); // or the next request is aborted
        onError(state == TaskState.Completed ? request.Result.Message : "Something went wrong, try again");
    });

    private void SetContent(DisplayObject content, bool isEditing, bool canEdit) {
        _content.Content.RemoveChildren();
        _content.Content.AddChild(content);
        _content.SetPosition(0);
        _editor = content as TextArea;
        _editButton.Visible = canEdit;
        _closeButton.Visible = !isEditing;
        _cancelButton.Visible = _saveButton.Visible = isEditing;
    }

    private static SimpleText CreateText(string text) => new(new TextConfig { Text = text, FontSize = FontSize, Color = Color.RGB(TextColor), MaxWidth = TextWidth });

    private void ShowMessage(string text) => SetContent(CreateText(text), false, false);

    private void ShowText(string text) => SetContent(CreateText(text), false, _canEdit);

    private void StartEditing() => Edit(_text);

    private void Edit(string text) {
        var editor = new TextArea(new TextAreaConfig {
            Text = text, Width = TextWidth, MinHeight = TextHeight, FontSize = FontSize, Color = Color.RGB(TextColor), MaxCharacters = MaxLength
        });
        SetContent(editor, true, false);
        editor.AddEventListener(Event.Changed, ScrollToCaret);
        if (Stage != null) {
            editor.Focus();
        }

        ScrollToCaret();
    }

    private void ScrollToCaret() => _content.ScrollTo(_editor.CaretTop, _editor.CaretBottom);

    private void Save() {
        var text = _editor.Text;
        ShowMessage("Saving...");
        SendRequest(AppRequests.SetGuildBoard(text), error => {
            Edit(text); // what was typed isn't lost
            Objects.Player.AddErrorLine(error);
        });
    }
}
