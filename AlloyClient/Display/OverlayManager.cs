using AlloyClient.Ui.Components.Panels;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using AlloyClient.Ui.Components;

namespace AlloyClient.Display;

public sealed class OverlayManager : UiContainer {
    
    private static readonly ColorRect Overlay = new (new ColorRectConfig { Width = Settings.DefaultScreenWidth, Height = Settings.DefaultScreenHeight, Color = Color.RGB(0x2B2B2B), Alpha = 0f });

    private static OverlayManager Instance;

    private Overlay _current;

    public OverlayManager() {
        Instance = this;
    }

    public static void Set(Overlay sprite) => Instance.PrivateSet(sprite);
    
    public static void Clear() => Instance.PrivateClear();

    private void PrivateSet(Overlay sprite) {
        if (_current is null) {
            AddChild(Overlay);
            GTween.To(Overlay, TweenProperty.Alpha, 0.8f, 250);
            
            AddChild(_current = sprite);
            GTween.FromTo(_current, TweenProperty.Alpha, 0f, 1f, 250);
        } else {
            var previous = _current;
            _current = sprite;
            GTween.To(previous, TweenProperty.Alpha, 0f, 150, onDone: () => {
                RemoveChild(previous);
                if (_current != sprite) { // closed or replaced in the meantime
                    return;
                }

                AddChild(sprite);
                GTween.FromTo(sprite, TweenProperty.Alpha, 0f, 1f, 150);
            });
        }
    }

    private void PrivateClear() {
        if (_current is null) {
            return;
        }

        var closing = _current;
        _current = null;
        GTween.To(closing, TweenProperty.Alpha, 0f, 175, onDone: () => RemoveChild(closing));
        GTween.To(Overlay, TweenProperty.Alpha, 0f, 250, onDone: () => RemoveChild(Overlay));
    }

    protected override void OnResize(ResizeEvent args) => Overlay.Resize(args.Width, args.Height);
    
}