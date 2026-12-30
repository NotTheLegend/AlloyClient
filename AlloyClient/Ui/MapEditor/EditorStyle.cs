using System.Collections.Generic;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Data;
using Alloy.UiLib.Extra;
using AlloyClient.Utils;

namespace AlloyClient.Ui.MapEditor;

/// <summary> Colors, images and texts that the whole editor uses </summary>
public static class EditorStyle {

    public const string Font = "aurusenthial";

    public const uint TitleColor = 0xB9A960; // also for whatever is selected
    public const uint TextColor = 0xB2B2B2;
    public const uint InputColor = 0x777777;
    public const uint ButtonColor = 0x888888;
    public const uint SearchColor = 0x414141;
    public const uint DangerColor = 0x874646;
    public const uint PanelColor = 0x565656;
    public const float PanelAlpha = 0.8f;

    // The images have the same names in the atlas
    public const string SelectorSelection = "MapEditor/SelectorSelection";
    public const string SettingsBackground = "MapEditor/SettingsBackground";
    public const string CheckboxTitleBackground = "MapEditor/CheckboxTitleBackground";
    public const string ButtonBackground = "MapEditor/ButtonBackground";
    public const string CheckboxBackground = "MapEditor/CheckboxBackground";
    public const string SwitchBackground = "MapEditor/SwitchBackground";
    public const string SearchBackground = "MapEditor/SearchBackground";
    public const string MapSlotBackground = "MapEditor/MapSlotBackground";
    public const string PanelBackground = "MapEditor/PanelBackground";
    public const string ElementsBackground = "MapEditor/ElementsBackground";
    public const string ScrollbarBackground = "MapEditor/ScrollbarBackground";
    public const string ToolbarBackground = "MapEditor/ToolbarBackground";
    public const string SelectorBackground = "MapEditor/SelectorBackground";
    public const string WindowBackground = "MapEditor/WindowBackground";

    public const string CloseIcon = "MapEditor/CloseIcon";
    public const string CrossIcon = "MapEditor/CrossIcon";
    public const string DisabledIcon = "MapEditor/DisabledIcon";
    public const string EnabledIcon = "MapEditor/EnabledIcon";
    public const string ScrollbarCursor = "MapEditor/ScrollbarCursor";
    public const string ElementBackground = "MapEditor/ElementBackground";
    public const string ElementSelection = "MapEditor/ElementSelection";

    // How much of each side isn't stretched
    private static readonly Dictionary<string, Vector2i> Cuts = new() {
        [SelectorSelection] = new Vector2i(6, 5),
        [SettingsBackground] = new Vector2i(10, 18),
        [CheckboxTitleBackground] = new Vector2i(6, 6),
        [ButtonBackground] = new Vector2i(5, 5),
        [CheckboxBackground] = new Vector2i(6, 6),
        [SwitchBackground] = new Vector2i(6, 5),
        [SearchBackground] = new Vector2i(8, 8),
        [MapSlotBackground] = new Vector2i(5, 5),
        [PanelBackground] = new Vector2i(2, 2),
        [ElementsBackground] = new Vector2i(10, 17),
        [ScrollbarBackground] = new Vector2i(1, 1),
        [ToolbarBackground] = new Vector2i(10, 12),
        [SelectorBackground] = new Vector2i(10, 18),
        [WindowBackground] = new Vector2i(6, 17)
    };

    public static readonly DropShadow Shadow = new(12, 0, 0.5f);
    public static readonly ColorTransform Hover = new((byte)40, (byte)40, (byte)40, (byte)0);

    private static readonly GlowStyle TextShadow = new(Color.RGB(0, 0.5f), 3);

    public static void LoadSlices(Action<string, int, int> create) {
        foreach (var (lookup, cut) in Cuts) {
            create(lookup, cut.X, cut.Y);
        }
    }

    public static NineSliceRect CreateSlice(string lookup, int width = 0, int height = 0, float alpha = 1f) => new(new NineSliceConfig {
        SliceData = lookup, CutX = Cuts[lookup].X, CutY = Cuts[lookup].Y, Width = width, Height = height, Alpha = alpha
    });

    public static SimpleText CreateText(string text, float size, uint color = TextColor, bool bold = false, int maxWidth = -1) => new(new TextConfig {
        Text = text, FontSize = size, Color = Color.RGB(color), FontType = bold ? FontType.Bold : FontType.Normal, Font = Font, GlowStyle = TextShadow, MaxWidth = maxWidth
    });

    public static ObjectRect CreateIcon(string lookup, int width, int height) => CreateIcon(TextureHelper.FromUiAtlas(lookup, padding: false), width, height);

    public static ObjectRect CreateIcon(TextureInfo texture, int width, int height) => new(new ObjectRectConfig {
        Texture = texture, Width = width, Height = height, OutlineEnabled = false, GlowEnabled = false
    });

    /// <summary> Makes the parts brighter while the mouse is over the target. Colors aren't inherited, so it needs all of them </summary>
    public static void AddHover(DisplayObject target, params DisplayObject[] parts) {
        target.AddEventListener(MouseEvent.MouseOver, () => SetColor(Hover));
        target.AddEventListener(MouseEvent.MouseOut, () => SetColor(ColorTransform.Default));
        return;

        void SetColor(ColorTransform color) {
            foreach (var part in parts) {
                part.ColorTransformation = color;
            }
        }
    }
}
