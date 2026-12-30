using Alloy.UiLib.Core;

namespace AlloyClient.Game.Components.Hud.Panels;

/// <summary> Something that another player wants from us. Shown instead of the other panels until it's answered, or for a while </summary>
public sealed class RequestPanel : Panel {

    private const double Lifetime = 20_000;
    private const int ButtonWidth = 90;

    public bool IsOver { get; private set; }

    private readonly double _startedAt = Main.GameTime.TotalMs;

    public RequestPanel(string text, Action onAccept) {
        AddChild(CreateText(text, 4, Color.White));

        var reject = AddChild(CreateButton("Reject", ButtonWidth, InteractPanel.PanelWidth / 4));
        reject.AddEventListener(MouseEvent.LeftClick, () => IsOver = true);

        var accept = AddChild(CreateButton("Accept", ButtonWidth, InteractPanel.PanelWidth * 3 / 4));
        accept.AddEventListener(MouseEvent.LeftClick, () => {
            if (!IsOver) {
                IsOver = true;
                onAccept();
            }
        });
    }

    public override void Update() => IsOver |= Main.GameTime.TotalMs - _startedAt > Lifetime;
}
