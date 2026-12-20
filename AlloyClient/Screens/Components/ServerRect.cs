using AlloyClient.Data;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Screens.Components;

public class ServerRect : Sprite {

    public const int RectWidth = 512;
    public const int RectHeight = 69;
    private const int FontSize = 24;
    private const int OutlineSize = 3;

    private const uint BackgroundColor = 0x5C5C5C;
    private const uint BackgroundHoverColor = 0x6B6B6B;
    private const uint SelectedColor = 0xFFFF8F;
    private const uint AvailableColor = 0x00FF00;
    private const uint CrowdedColor = 0xFC8642;
    private const uint FullColor = 0xFF0000;

    public readonly ushort Port; // 0 = best server

    private bool _selected;
    private bool _over;
    
    public ServerRect() : this("Best Server", 0) { }

    public ServerRect(ServerItem server) : this(server.Name, (ushort)server.Port) {
        var status = new SimpleText(new TextConfig {
            Text = $"{server.Players}/{server.MaxPlayers}",
            FontSize = FontSize,
            FontType = FontType.Bold,
            GlowStyle = new GlowStyle(Color.Black, 3),
            Color = Color.RGB(server.IsFull ? FullColor : server.IsCrowded ? CrowdedColor : AvailableColor),
            Anchor = UiAnchor.Middle,
            X = RectWidth * 3 / 4,
            Y = RectHeight / 2,
        });
        AddChild(status);
    }

    private ServerRect(string name, ushort port) {
        Port = port;

        Draw();

        var nameText = new SimpleText(new TextConfig {
            Text = name,
            FontSize = FontSize,
            FontType = FontType.Bold,
            GlowStyle = new GlowStyle(Color.Black, 3),
            Color = Color.RGB(0xFFFFFF),
            Anchor = UiAnchor.MiddleLeft,
            X = 24,
            Y = RectHeight / 2,
        });
        AddChild(nameText);

        MouseEnabled = true;
        MouseChildren = false;
        AddEventListener(MouseEvent.MouseOver, () => { _over = true; Draw(); });
        AddEventListener(MouseEvent.MouseOut, () => { _over = false; Draw(); });
    }

    public void SetSelected(bool selected) {
        _selected = selected;
        Draw();
    }
    
    private void Draw() {
        var fill = _over ? BackgroundHoverColor : BackgroundColor;
        var g = Graphics;
        g.Clear();
        g.SetOutline(OutlineSize, _selected ? SelectedColor : fill);
        g.BeginFill(fill);
        g.DrawRect(0, 0, RectWidth, RectHeight);
        g.EndFill();
    }
}
