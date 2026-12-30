using System.Linq;
using System.Xml.Linq;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Signals;
using AlloyClient.Assets.Libraries;
using AlloyClient.Data;
using AlloyClient.Networking;
using AlloyClient.Networking.Packets.Outgoing;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Ui.Components.Panels;
using AlloyClient.Utils;
using OpenTK.Platform;

namespace AlloyClient.Game.Components;

/// <summary> Everything our character has done, with a tab for the dungeons it has completed </summary>
public sealed class CharacterStatsView : Overlay {

    private const int ViewWidth = 440;
    private const int ViewHeight = 560;
    private const int Padding = 16;
    private const int IconSize = 56;
    private const int TabY = Padding + IconSize + 12;
    private const int TabWidth = (ViewWidth - Padding * 3) / 2;
    private const int ButtonHeight = 32;
    private const int ButtonWidth = 144;
    private const int ButtonY = ViewHeight - ButtonHeight - Padding;
    private const int ListY = TabY + ButtonHeight + 12;
    private const int ListWidth = ViewWidth - Padding * 2;
    private const int ScrollbarSpace = 22;
    private const int RowHeight = 26;
    private const uint TextColor = 0xB3B3B3;
    private const uint ValueColor = 0xFFFF8F;

    public static readonly SingleSignal<XElement> OnReceived = new();

    private readonly ScrollableContainerV _list;
    private readonly SimpleText _message;
    private readonly CutEdgeButton _statsTab;
    private readonly CutEdgeButton _dungeonsTab;
    private (string Name, string Value)[] _stats;
    private (string Name, string Value)[] _dungeons;
    private bool _isClosing;

    public CharacterStatsView() {
        AddChild(new CutEdgePanel(0x363636, 0x9B9B9B, 1, 6)).Resize(ViewWidth, ViewHeight);
        AddHeader();

        _statsTab = AddTab("Statistics", Padding, false);
        _dungeonsTab = AddTab("Dungeons", Padding * 2 + TabWidth, true);
        _list = AddChild(new ScrollableContainerV(new ScrollableContainerConfig { X = Padding, Y = ListY, Width = ListWidth, Height = ButtonY - ListY - 12 }));
        _message = AddChild(CreateText("Loading...", 22, TextColor, ViewWidth / 2, (ListY + ButtonY) / 2, UiAnchor.Middle));

        var button = AddChild(new CutEdgeButton("Continue", ButtonWidth, ButtonHeight));
        button.X = (ViewWidth - ButtonWidth) / 2;
        button.Y = ButtonY;
        button.AddEventListener(MouseEvent.LeftClick, CloseOverlay);
    }

    private static SimpleText CreateText(string text, int fontSize, uint color, int x, int y, UiAnchor anchor = default) => new(new TextConfig {
        Text = text, FontSize = fontSize, FontType = FontType.Bold, Color = Color.RGB(color), GlowStyle = new GlowStyle(Color.Black, 3), X = x, Y = y, Anchor = anchor
    });

    private void AddHeader() {
        var player = Map.LocalPlayer;
        if (player == null) {
            return;
        }

        var textures = player.TextureData;
        var icon = AddChild(new ObjectRect(new ObjectRectConfig { X = Padding, Y = Padding, Width = IconSize, Height = IconSize }));
        icon.SetTexture(TextureHelper.Create(textures.HasAnimationData ? textures.AnimatedTextures.FaceRight[0] : textures.Texture, TextureType.GameAtlas), textures.HasMaskData ? textures.MaskTextures.FaceRight[0] : new AtlasData());
        icon.SetDyes(player.DyeTextureR, player.DyeTextureG, player.DyeTextureB);

        const int textX = Padding * 2 + IconSize;
        AddChild(CreateText(player.Name, 25, 0xFFFFFF, textX, Padding));
        AddChild(CreateText($"Level {player.Level} {ObjectLibrary.TypeToObjectProps[player.Type].DisplayName}, {player.CurrentFame} fame", 17, TextColor, textX, Padding + 32));
    }

    private CutEdgeButton AddTab(string text, int x, bool isDungeons) {
        var tab = AddChild(new CutEdgeButton(text, TabWidth, ButtonHeight, 19));
        tab.X = x;
        tab.Y = TabY;
        tab.AddEventListener(MouseEvent.LeftClick, () => ShowTab(isDungeons));
        return tab;
    }

    private void SetStats(XElement xml) {
        _stats = FameData.GetStats(xml).Select(s => (s.Name, $"{s.Value}{s.Unit}")).ToArray();
        _dungeons = xml.Elements("Dungeon")
            .Select(d => (Name: d.GetAttribute("name", ""), Count: int.TryParse(d.Value, out var count) ? count : 0))
            .OrderByDescending(d => d.Count).ThenBy(d => d.Name)
            .Select(d => (d.Name, $"{d.Count}")).ToArray();
        ShowTab(false);
    }

    private void ShowTab(bool isDungeons) {
        _statsTab.SetState(isDungeons);
        _dungeonsTab.SetState(!isDungeons);
        if (_stats == null) { // still waiting for the server
            return;
        }

        var rows = isDungeons ? _dungeons : _stats;
        _message.SetText(rows.Length == 0 ? "No dungeons completed yet" : "");
        _list.Content.RemoveChildren();
        for (var i = 0; i < rows.Length; i++) {
            _list.Content.AddChild(CreateText(rows[i].Name, 17, TextColor, 0, i * RowHeight));
            _list.Content.AddChild(CreateText(rows[i].Value, 17, ValueColor, ListWidth - ScrollbarSpace, i * RowHeight, UiAnchor.TopRight));
        }

        _list.SetPosition(0);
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

    protected override void OnAddedToStage() {
        OnReceived.Set(SetStats);
        Stage.AddEventListener(KeyboardEvent.KeyDown, OnKeyDown);
        ShowTab(false);
        Client.QueuePacket(RequestCharStats.CreatePacket());
    }

    protected override void OnRemovedFromStage() {
        OnReceived.Remove();
        Stage.RemoveEventListener(KeyboardEvent.KeyDown, OnKeyDown);
    }

    protected override void OnResize(ResizeEvent args) {
        Scale = Stage.ScreenScale;
        X = (args.Width - (int)(ViewWidth * Scale.X)) / 2;
        Y = (args.Height - (int)(ViewHeight * Scale.Y)) / 2;
    }

    private void OnKeyDown(KeyboardEvent args) {
        if (args.Code == Scancode.Escape) {
            args.StopImmediatePropagation(); // it can also be the key for the options
            CloseOverlay();
        }
    }
}
