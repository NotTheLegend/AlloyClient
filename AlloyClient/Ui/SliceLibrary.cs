using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Data;
using AlloyClient.Ui.MapEditor;
using AlloyClient.Utils;

namespace AlloyClient.Ui;

public static class SliceLibrary {
    
    //todo probably turn this into an xml file instead
    
    public const string StatusBar = "bar2";
    public const string ScrollBarBg = "ScrollBar/ScrollBarBackground";
    public const string ScrollBar = "ScrollBar/ScrollBarHandle";

    public const string TooltipBackgroundLarge = "tooltipBackgroundLarge";
    public const string TooltipBackgroundMedium = "tooltipBackgroundMedium";
    public const string TooltipBackgroundSmall = "tooltipBackgroundSmall";

    public static void Load() {
        CreateSlice(TextInput.BoxLookup, 2, 2, "textBox", false);
        CreateSlice(StatusBar, 7, 7, "bar2");
        
        CreateSlice(ScrollBarBg, 4, 4, "ScrollBar/ScrollBarBackground");
        CreateSlice(ScrollBar, 7, 7, "ScrollBar/ScrollBarHandle", false);

        CreateSlice(TooltipBackgroundLarge, 30, 30, "tooltipBackgroundLarge");
        CreateSlice(TooltipBackgroundMedium, 20, 20, "tooltipBackgroundMedium");
        CreateSlice(TooltipBackgroundSmall, 10, 10, "tooltipBackgroundSmall");

        EditorStyle.LoadSlices(CreateSlice);
    }
    
    private static void CreateSlice(string lookup, int x, int y) => CreateSlice(lookup, x, y, lookup, false);

    private static void CreateSlice(string lookup, int x, int y, string atlasLookup, bool padding = true, int lookupIndex = 0) {
        if (SliceLookup.CheckLookup(lookup)) throw new Exception($"Already contains data for lookup: {lookup}");
        
        var uv = Main.UiAtlas.GetAtlasData(atlasLookup, lookupIndex);
        if (!padding) {
            uv.RemovePadding();
        }
        var cuts = new Vector2(x / SpriteAtlasData.AtlasSize, y / SpriteAtlasData.AtlasSize);
        SliceLookup.CreateSlice(lookup, cuts, uv);
    }
    
}