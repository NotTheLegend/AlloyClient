using System.Collections.Generic;
using Alloy.UiLib.BuiltIn;
using AlloyClient.Ui.Components.Dialogs;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using AlloyClient.Ui.Components;
using AlloyClient.Utils;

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
            _background.AddAlphaTween(0f, 0.6f, 250);
        }
        
        _current = dialog;
        _current.Alpha = 0f;
        AddChild(_current);
        GTween.Add(Tween.New(_current, Easing.SineInOut, 250, 1f, EaseType.Alpha));
        return true;
    }

    private void OnClosed() {
        _current.State = DialogState.Finished;
        if (Dialogs.Count == 0) {
            _background.AddAlphaTween(0.6f, 0f, 250, onFinish: () => _background.Visible = false);
        }

        GTween.Add(Tween.New(_current, Easing.SineInOut, 250, 0f, EaseType.Alpha, onFinish: () => {
            RemoveChild(_current);
            _current = null;
        }));
    }

}