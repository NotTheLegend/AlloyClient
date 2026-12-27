using System.Collections.Generic;
using Alloy.UiLib.BuiltIn;
using AlloyClient.Ui.Components.Dialogs;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using AlloyClient.Ui.Components;

namespace AlloyClient.Display;

public sealed class DialogManager : UiContainer {

    private static readonly Queue<Dialog> Dialogs = [];
    private static Dialog _current;

    private readonly ColorRect _background = new(new ColorRectConfig { Color = Color.RGB(0x151515) });

    public DialogManager() {
        _background.Visible = false;
        AddChild(_background);
        AddEventListener(Event.EnterFrame, OnFrameEnter);
    }

    protected override void OnResize(ResizeEvent args) => _background.Resize(args.Width, args.Height);

    public static void Enqueue(Dialog dialog) => Dialogs.Enqueue(dialog);

    private void OnFrameEnter() {
        if (_current == null && !TryStart()) return;
        if (_current!.State == DialogState.Closed) OnClosed();
    }

    private bool TryStart() {
        if (!Dialogs.TryDequeue(out var dialog)) return false;

        if (!_background.Visible) {
            _background.Visible = true;
            GTween.FromTo(_background, TweenProperty.Alpha, 0f, 0.6f, 250);
        }
        
        _current = dialog;
        AddChild(_current);
        GTween.FromTo(_current, TweenProperty.Alpha, 0f, 1f, 250);
        return true;
    }

    private void OnClosed() {
        _current.State = DialogState.Finished;
        if (Dialogs.Count == 0) {
            GTween.To(_background, TweenProperty.Alpha, 0f, 250, onDone: () => _background.Visible = false);
        }

        GTween.To(_current, TweenProperty.Alpha, 0f, 250, onDone: () => {
            RemoveChild(_current);
            _current = null;
        });
    }

}