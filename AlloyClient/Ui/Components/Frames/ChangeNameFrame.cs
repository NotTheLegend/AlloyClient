using System.Linq;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.AppEngine;
using AlloyClient.Game.Components;
using AlloyClient.Game.Objects;
using AlloyClient.Ui.Components.Elements;
using OpenTK.Platform;

namespace AlloyClient.Ui.Components.Frames;

public sealed class ChangeNameFrame : Frame {

    private const int RuleHeight = 22;

    private readonly TextInputField _name;
    private bool _isClosing;

    public ChangeNameFrame() : base("Change your name", "Cancel", "Change") {
        _name = AddInputField("New Name", false);
        AddRule($"Maximum {AppRequests.MaxUsernameLength} characters");
        AddRule("No numbers, spaces or punctuation");
        AddRule("You'll also have to log in with it");

        LeftButton.AddEventListener(MouseEvent.LeftClick, CloseOverlay);
        RightButton.AddEventListener(MouseEvent.LeftClick, OnChange);
    }

    private void AddRule(string text) => AddContent(new SimpleText(new TextConfig {
        Text = text, FontSize = 16, Color = Color.RGB(TextColor), GlowStyle = new GlowStyle(Color.Black, 3)
    }), RuleHeight);

    public override void CloseOverlay() {
        if (_isClosing || Stage == null) { // the answer can come after leaving
            return;
        }

        _isClosing = true;
        MouseChildren = false;
        Stage.RemoveEventListener(KeyboardEvent.KeyDown, OnKeyDown);
        base.CloseOverlay();
        UserInput.SetManualFocus(true);
    }

    protected override void OnAddedToStage() {
        base.OnAddedToStage();
        Stage.AddEventListener(KeyboardEvent.KeyDown, OnKeyDown);
    }

    protected override void OnRemovedFromStage() => Stage.RemoveEventListener(KeyboardEvent.KeyDown, OnKeyDown);

    private void OnKeyDown(KeyboardEvent args) {
        if (args.Code == Scancode.Escape) {
            args.StopImmediatePropagation(); // it can also be the key for the options
            CloseOverlay();
        }
    }

    private void OnChange() {
        var name = _name.Text.Trim();
        var error = GetError(name);
        _name.SetError(error);
        if (error != "") {
            return;
        }

        SendRequest(AppRequests.ChangeName(name), _name, () => {
            Player.AddServerLine($"Your name is now {name}. Use it the next time that you log in.");
            CloseOverlay();
        });
    }

    private static string GetError(string name) {
        if (name == "") {
            return "Enter a name";
        }

        if (name.Length > AppRequests.MaxUsernameLength) {
            return $"Maximum {AppRequests.MaxUsernameLength} characters";
        }

        return name.All(char.IsLetter) ? "" : "It can only have letters";
    }
}
