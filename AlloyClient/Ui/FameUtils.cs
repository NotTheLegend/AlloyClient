using System.Linq;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Extra;
using AlloyClient.Assets.Libraries;
using AlloyClient.Logging;
using AlloyClient.Ui.Components.Elements;
using Microsoft.Extensions.Logging;

namespace AlloyClient.Ui;

public static class FameUtils {

    private const int DefaultStarSize = 16;

    private static readonly ILogger Logger = ILogger.CreateLogger(nameof(FameUtils));

    public static readonly int[] StarFameRequirements = [20, 150, 400, 800, 2000];
    
    public static readonly ColorTransform[] StarTierColors = [Transforms.LightBlue, Transforms.DarkBlue, Transforms.Red, Transforms.Orange, Transforms.Yellow, Transforms.Default];
    
    /// <summary> Same as <see cref="StarTierColors"/>, for what isn't part of the UI </summary>
    public static readonly uint[] StarTierRgb = [0x8A98DE, 0x314DDB, 0xC1272D, 0xF7931E, 0xFFFF00, 0xFFFFFF];

    public static readonly string[] StarSymbolNames;
    
    public static readonly int ClassCount;

    public static readonly int MaxStars;

    static FameUtils() {
        ClassCount = ObjectLibrary.TypeToClassProps.Count;
        MaxStars = ClassCount * StarFameRequirements.Length;
        
        if (StarTierColors.Length != StarFameRequirements.Length + 1) {
            Logger.LogWarning("StarTierColors has {Colors} entries, expected {Expected} (StarFameRequirements + 1)", StarTierColors.Length, StarFameRequirements.Length + 1);
        }

        StarSymbolNames = new string[StarTierColors.Length];
        for (var tier = 0; tier < StarSymbolNames.Length; tier++) {
            StarSymbolNames[tier] = $"fame_star{tier}";
        }
        
        for (var tier = 0; tier < StarTierColors.Length; tier++) {
            var color = StarTierColors[tier];
            RichText.RegisterSymbol(StarSymbolNames[tier], () => new FameStar(DefaultStarSize, color));
        }
    }

    public static int FameToStar(int fame) {
        var star = 0;
        while (star < StarFameRequirements.Length && fame >= StarFameRequirements[star]) {
            star++;
        }
        return star;
    }

    public static int NextStarFame(int bestFame, int currentFame) {
        var fame = Math.Max(bestFame, currentFame);
        return StarFameRequirements.FirstOrDefault(s => s > fame, -1);
    }

    public static int StarsToTier(int numStars) {
        for (var tier = 0; tier < StarTierColors.Length - 1; tier++) {
            if (numStars < ClassCount * (tier + 1)) {
                return tier;
            }
        }

        return StarTierColors.Length - 1;
    }

    public static ColorTransform StarsToColor(int numStars) => StarTierColors[StarsToTier(numStars)];
    
    public static string StarsToSymbol(int numStars) => StarSymbolNames[StarsToTier(numStars)];
    
}