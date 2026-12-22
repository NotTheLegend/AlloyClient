
namespace AlloyClient.Game.Components.Hud;

public static class StatFormat {
    
    public static Color GetColor(int stat, int boost, int classMax, uint normal, bool redOnZero = false) {
        if (classMax > 0 && stat - boost >= classMax) return Color.RGB(0xFCDF00);
        if (boost < 0 || redOnZero && stat <= 0) return Color.RGB(0xFF3838);
        return Color.RGB(boost > 0 ? 0x5EB531 : normal);
    }

    public static string GetBoost(int boost) => boost == 0 ? "" : $" ({boost:+0;-0})";
}
