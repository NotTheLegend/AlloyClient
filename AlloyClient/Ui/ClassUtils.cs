using System.Linq;
using AlloyClient.Assets.Libraries;
using AlloyClient.Data;

namespace AlloyClient.Ui;

public static class ClassUtils {

    public const int StatCount = 8;

    public static int GetBestLevel(ushort classType) => GetStats(classType)?.BestLevel ?? 0;

    public static int GetBestFame(ushort classType) => GetStats(classType)?.BestFame ?? 0;

    public static int GetStarCount() => GlobalData.Get<AccountData>()?.Stats.ClassStats.Sum(stats => FameUtils.FameToStar(stats.BestFame)) ?? 0;

    public static int GetMaxedStats(SavedCharacter character) {
        var limits = ObjectLibrary.TypeToClassProps[character.ObjectType];
        bool[] isMaxed = [
            character.MaxHitPoints >= limits.MaxHp,
            character.MaxMagicPoints >= limits.MaxMp,
            character.Attack >= limits.MaxAttack,
            character.Defense >= limits.MaxDefense,
            character.Speed >= limits.MaxSpeed,
            character.Dexterity >= limits.MaxDexterity,
            character.Vitality >= limits.MaxVitality,
            character.Wisdom >= limits.MaxWisdom
        ];
        return isMaxed.Count(maxed => maxed);
    }

    public static bool IsUnlocked(ushort classType) => Settings.UnlockAllClasses
        || GetBestLevel(classType) > 0
        || GlobalData.TryGet<CharacterListData>(out var list) && list.UnlockedClasses.Contains(ObjectLibrary.TypeToObjectProps[classType].ObjectId)
        || ObjectLibrary.TypeToClassProps[classType].UnlockLevels.All(level => GetBestLevel(level.ClassType) >= level.Level);

    private static ClassStats GetStats(ushort classType) => GlobalData.Get<AccountData>()?.Stats.ClassStats.FirstOrDefault(stats => stats.ObjectType == classType);
}