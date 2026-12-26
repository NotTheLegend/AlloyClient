using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Elements;

namespace AlloyClient.Ui.Components.Dialogs;

public sealed record DialogOption(string Text, Action Callback = null);

public enum DialogState {
    Active = 0,
    Closed = 1,
    Finished = 2
}

public class Dialog : UiElement {

    private const int BoxWidth = 400;
    private const int ButtonWidth = 160;

    public DialogState State = DialogState.Active;

    public Dialog(string title, string message, DialogOption confirm, DialogOption cancel = null) {
        Anchor = UiAnchor.Middle;
        IsModal = true;
        var background = AddChild(new CutEdgePanel(0x363636, 0xFFFFFF, 1, 5, 12));

        var titleText = AddText(title, 9, 24, FontType.Bold, 0x57AD62);
        var messageText = AddText(message, Math.Max(51, titleText.Y + titleText.Height + 14), 19, FontType.Normal, 0xB3B3B3);

        var buttonY = messageText.Y + messageText.Height + 18;
        if (cancel == null) {
            AddButton(confirm, BoxWidth / 2, buttonY);
        } else {
            AddButton(cancel, BoxWidth / 4, buttonY);
            AddButton(confirm, BoxWidth * 3 / 4, buttonY);
        }

        AddEventListener(Event.Cancel, () => Choose(cancel ?? confirm));
        background.Resize(BoxWidth, buttonY + CutEdgeButton.ButtonHeight + 11);
    }

    private SimpleText AddText(string text, int y, int fontSize, FontType fontType, uint color) => AddChild(new SimpleText(new TextConfig {
        Text = text, X = 27, Y = y, FontSize = fontSize, FontType = fontType, Color = Color.RGB(color), GlowStyle = new GlowStyle(Color.Black, 3), MaxWidth = BoxWidth - 54, Layout = new TextLayout(TextAlign.Center)
    }));

    private void AddButton(DialogOption option, int x, int y) {
        var button = AddChild(new CutEdgeButton(option.Text, ButtonWidth));
        button.X = x - ButtonWidth / 2;
        button.Y = y;
        button.AddEventListener(MouseEvent.LeftClick, () => Choose(option));
    }

    private void Choose(DialogOption option) {
        if (State != DialogState.Active) {
            return;
        }

        State = DialogState.Closed;
        option.Callback?.Invoke();
    }

    protected override void OnResize(ResizeEvent args) {
        Scale = Stage.ScreenScale;
        X = args.Width / 2;
        Y = args.Height / 2;
    }
}