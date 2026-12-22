using AlloyClient.Ui.Components.Panels;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Ui.Components;
using AlloyClient.Utils;

namespace AlloyClient.Display;

public sealed class OverlayManager : UiContainer {
    
    private static readonly ColorRect Overlay = new (new ColorRectConfig { Width = Settings.DefaultScreenWidth, Height = Settings.DefaultScreenHeight, Color = Color.RGB(0x2B2B2B), Alpha = 0.8f });

    private static OverlayManager Instance;

    private Overlay _current;

    public OverlayManager() {
        Instance = this;
        AddEventListener(Event.AddedToStage, OnStageEnter);
        AddEventListener(Event.RemovedFromStage, OnStageExit);
    }

    public static void Set(Overlay sprite) => Instance.PrivateSet(sprite);
    
    public static void Clear() => Instance.PrivateClear();

    private void PrivateSet(Overlay sprite) {
        if (_current is null) {
            AddChild(Overlay);
            Overlay.AddAlphaTween(0f, 0.8f, 250);
            
            AddChild(_current = sprite);
            _current.AddAlphaTween(0f, 1f, 250);
        } else {
            var previous = _current;
            _current = sprite;
            previous.AddAlphaTween(1f, 0f, 150, onFinish: () => {
                RemoveChild(previous);
                if (_current != sprite) { // closed or replaced in the meantime
                    return;
                }

                AddChild(sprite);
                sprite.AddAlphaTween(0f, 1f, 150);
            });
        }
    }

    private void PrivateClear() {
        if (_current is null) {
            return;
        }

        var closing = _current;
        _current = null;
        closing.AddAlphaTween(1f, 0f, 175, onFinish: () => RemoveChild(closing));
        Overlay.AddAlphaTween(0.8f, 0f, 250, onFinish: () => {
            if (_current is null) {
                RemoveChild(Overlay);
            }
        });
    }

    private void OnStageEnter() {
        Stage.AddEventListener(ResizeEvent.Resize, OnResize);
        OnResize(new ResizeEvent(Stage.StageWidth, Stage.StageHeight));
    }

    private void OnStageExit() {
        Stage.RemoveEventListener(ResizeEvent.Resize, OnResize);
    }

    private void OnResize(ResizeEvent args) => Overlay.Resize(args.Width, args.Height);
    
}