using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.AppEngine;
using AlloyClient.Networking;
using AlloyClient.Networking.Packets.Outgoing;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Ui.Components.Panels;
using AlloyClient.Ui.Screens.Components;
using OpenTK.Platform;

namespace AlloyClient.Game.Components;

public sealed class WardrobeView : Overlay {

    private const int ViewWidth = SkinList.PanelWidth;
    private const int ViewHeight = 620;
    private const int TitleHeight = 32;
    private const int ButtonWidth = 144;
    private const int ButtonHeight = 32;

    private readonly SkinList _skins = new();
    private readonly CutEdgeButton _selectButton;

    public WardrobeView() {
        AddChild(new CutEdgePanel(0x363636, 0xFFFFFF, 1, 5, new DropShadow(16))).Resize(ViewWidth, ViewHeight);
        AddChild(new SimpleText(new TextConfig {
            Text = "Select a Skin", Y = 5, FontSize = 22, FontType = FontType.Bold, Color = Color.RGB(0xB6B6B6), MaxWidth = ViewWidth, Layout = new TextLayout(TextAlign.Center)
        }));
        AddChild(new ColorRect(new ColorRectConfig { X = 1, Y = TitleHeight, Width = ViewWidth - 2, Height = 2, Color = Color.RGB(0x5B5B5B) }));

        AddButton("Cancel", ViewWidth / 4).AddEventListener(MouseEvent.LeftClick, CloseOverlay);
        _selectButton = AddButton("Select", ViewWidth * 3 / 4);
        _selectButton.AddEventListener(MouseEvent.LeftClick, OnSelect);

        _skins.Y = TitleHeight;
        _skins.AddEventListener(Event.Changed, () => _selectButton.SetState(_skins.CanUseSelected));
        _skins.SetClass(Map.LocalPlayer.Type, Map.LocalPlayer.Skin);
        AddChild(_skins);
        _skins.AddEventListener(AppRequests.GetCharList(), () => _skins.UpdateOwned()); // some can be unlocked while playing
    }

    public override void CloseOverlay() {
        Stage.RemoveEventListener(KeyboardEvent.KeyDown, OnKeyDown);
        MouseChildren = false;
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

    private CutEdgeButton AddButton(string text, int x) {
        var button = AddChild(new CutEdgeButton(text, ButtonWidth, ButtonHeight, 19));
        button.X = x - ButtonWidth / 2;
        button.Y = ViewHeight - ButtonHeight - 12;
        return button;
    }

    private void OnKeyDown(KeyboardEvent args) {
        if (args.Code == Scancode.Escape) {
            args.StopImmediatePropagation(); // it can also be the key for the options
            CloseOverlay();
        }
    }

    private void OnSelect() {
        var pkt = Reskin.CreatePacket();
        pkt.SkinId = _skins.SelectedSkin;
        Client.QueuePacket(pkt);
        CloseOverlay();
    }
}
