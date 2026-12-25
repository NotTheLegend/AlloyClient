using System.Globalization;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Screens.Components;

public sealed class NewsImage : Container {

    private const string DefaultIcon = "lofiInterface2:4";

    private readonly int _width;
    private readonly int _height;
    private readonly int _spriteSize;

    public NewsImage(string icon, int width, int height, int spriteSize) {
        _width = width;
        _height = height;
        _spriteSize = spriteSize;

        AddIcon(icon);
    }

    private void AddIcon(string icon) {
        var (sheet, index) = icon.ToLower() switch {
            "fame" => ("lofiObj3", 0xE0),
            "oryx" => ("lofiChar16x16", 0x54),
            _ => ParseIcon(icon)
        };

        if (Main.UiAtlas.HasAtlasData(sheet, index)) {
            AddPicture(TextureHelper.FromUiAtlas(sheet, index, false).AtlasPosition);
        } else if (Main.Atlas.HasAtlasData(sheet, index)) {
            AddChild(new ObjectRect(new ObjectRectConfig { Texture = TextureHelper.FromGameAtlas(sheet, index), X = _width / 2, Y = _height / 2, Width = _spriteSize, Height = _spriteSize, Anchor = UiAnchor.Middle }));
        } else {
            AddIcon(DefaultIcon);
        }
    }

    private void AddPicture(AtlasData picture) {
        var scale = MathF.Max(_width / picture.W, _height / picture.H);
        var width = _width / scale;
        var height = _height / scale;
        picture.U += (picture.W - width) / 2; // the sides that don't fit are cut off
        picture.V += (picture.H - height) / 2;
        picture.W = width;
        picture.H = height;
        AddChild(new ObjectRect(new ObjectRectConfig { Texture = TextureHelper.Create(picture, TextureType.UiAtlasLinear), Width = _width, Height = _height }));
    }

    private static (string Sheet, int Index) ParseIcon(string icon) {
        var parts = icon.Split(':');
        var index = 0;
        if (parts.Length > 1 && parts[1].StartsWith("0x")) {
            int.TryParse(parts[1][2..], NumberStyles.HexNumber, null, out index);
        } else if (parts.Length > 1) {
            int.TryParse(parts[1], out index);
        }

        return (parts[0], index);
    }
}