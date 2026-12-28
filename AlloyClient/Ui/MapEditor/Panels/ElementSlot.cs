using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Assets.Libraries;
using AlloyClient.Utils;

namespace AlloyClient.Ui.MapEditor.Panels;

/// <summary> One of the visible elements in the list, it shows another one after scrolling </summary>
public sealed class ElementSlot : Container {

    public const int Size = 38;

    private const int ImageSize = 32;
    private const int ImageMargin = (Size - ImageSize) / 2;

    private readonly ObjectRect _image = new(new ObjectRectConfig { X = ImageMargin, Y = ImageMargin, Width = ImageSize, Height = ImageSize, OutlineEnabled = false, GlowEnabled = false });
    private readonly ColorRect _color = new(new ColorRectConfig { X = ImageMargin, Y = ImageMargin, Width = ImageSize, Height = ImageSize });
    private readonly ObjectRect _selection = EditorStyle.CreateIcon(EditorStyle.ElementSelection, Size, Size);

    public DrawType Type { get; private set; }
    public ushort Element { get; private set; }

    public ElementSlot() {
        MouseChildren = false;
        AddChild(EditorStyle.CreateIcon(EditorStyle.ElementBackground, Size, Size));
        AddChild(_image);
        AddChild(_color);
        AddChild(_selection);
    }

    public void SetElement(DrawType type, ushort element) {
        Type = type;
        Element = element;

        var isRegion = type == DrawType.Regions;
        _color.Visible = isRegion;
        _image.Visible = !isRegion;
        if (isRegion) {
            _color.SetColor(RegionLibrary.TypeToRegion[(byte)element].Color);
        } else {
            _image.SetTexture(TextureHelper.Create(ElementTextures.GetTexture(type, element), TextureType.GameAtlas, false));
        }
    }

    public void SetSelected(bool isSelected) => _selection.Visible = isSelected;
}
