using System.Linq;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Game.Components;
using AlloyClient.Networking;
using AlloyClient.Networking.Packets.Outgoing;
using AlloyClient.Ui.Components.Elements;
using OpenTK.Platform;

namespace AlloyClient.Ui.Components.Frames;

public sealed class CreateGuildFrame : Frame {

    private const int MaxNameLength = 20; // same as the server
    private const int RuleHeight = 22;

    /// <summary> The one that's open, null when there isn't any </summary>
    public static CreateGuildFrame Current { get; private set; }

    private readonly TextInputField _name;

    public CreateGuildFrame() : base("Create a new Guild", "Cancel", "Create") {
        _name = AddInputField("Guild Name", false);
        AddRule($"Maximum {MaxNameLength} characters");
        AddRule("No numbers or punctuation");
        AddRule("Racism or profanity gets your guild banned");

        LeftButton.AddEventListener(MouseEvent.LeftClick, CloseOverlay);
        RightButton.AddEventListener(MouseEvent.LeftClick, OnCreate);
    }

    private void AddRule(string text) => AddContent(new SimpleText(new TextConfig {
        Text = text, FontSize = 16, Color = Color.RGB(TextColor), GlowStyle = new GlowStyle(Color.Black, 3)
    }), RuleHeight);

    /// <summary> What the server answered </summary>
    public void OnResult(bool success, string error) {
        if (success) {
            CloseOverlay();
            return;
        }

        _name.SetError(error);
        SetEnabled(true);
    }

    public override void CloseOverlay() {
        if (Current != this) { // already closing
            return;
        }

        Current = null;
        MouseChildren = false;
        Stage.RemoveEventListener(KeyboardEvent.KeyDown, OnKeyDown);
        base.CloseOverlay();
        UserInput.SetManualFocus(true);
    }

    protected override void OnAddedToStage() {
        base.OnAddedToStage();
        Current = this;
        Stage.AddEventListener(KeyboardEvent.KeyDown, OnKeyDown);
    }

    protected override void OnRemovedFromStage() {
        Stage.RemoveEventListener(KeyboardEvent.KeyDown, OnKeyDown);
        if (Current == this) {
            Current = null;
        }
    }

    private void OnKeyDown(KeyboardEvent args) {
        if (args.Code == Scancode.Escape) {
            args.StopImmediatePropagation(); // it can also be the key for the options
            CloseOverlay();
        }
    }

    private void OnCreate() {
        var name = _name.Text.Trim();
        var error = GetError(name);
        _name.SetError(error);
        if (error != "") {
            return;
        }

        SetEnabled(false);
        var packet = CreateGuild.CreatePacket();
        packet.Name = name;
        Client.QueuePacket(packet);
    }

    private static string GetError(string name) {
        if (name == "") {
            return "Enter a name";
        }

        if (name.Length > MaxNameLength) {
            return $"Maximum {MaxNameLength} characters";
        }

        return name.All(i => char.IsLetter(i) || i == ' ') ? "" : "No numbers or punctuation";
    }
}
