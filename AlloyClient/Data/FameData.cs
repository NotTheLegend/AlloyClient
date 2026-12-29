using System.Linq;
using System.Xml.Linq;

namespace AlloyClient.Data;

public sealed class FameData {
    
    private static readonly (string Name, Func<XElement, int> GetValue, string Unit)[] StatTypes = [
        ("Minutes Active", xml => xml.GetValue("MinutesActive", 0), ""),
        ("Shots", xml => xml.GetValue("Shots", 0), ""),
        ("Accuracy", xml => (int)(100.0 * xml.GetValue("ShotsThatDamage", 0) / Math.Max(1, xml.GetValue("Shots", 0))), "%"),
        ("Abilities Used", xml => xml.GetValue("AbilitiesUsed", 0), ""),
        ("Tiles Seen", xml => xml.GetValue("TilesUncovered", 0), ""),
        ("Monster Kills", xml => xml.GetValue("MonsterKills", 0), ""),
        ("God Kills", xml => xml.GetValue("GodKills", 0), ""),
        ("Oryx Kills", xml => xml.GetValue("OryxKills", 0), ""),
        ("Cube Kills", xml => xml.GetValue("CubeKills", 0), ""),
        ("Cyan Bags", xml => xml.GetValue("CyanBags", 0), ""),
        ("Blue Bags", xml => xml.GetValue("BlueBags", 0), ""),
        ("White Bags", xml => xml.GetValue("WhiteBags", 0), ""),
        ("Damage Taken", xml => xml.GetValue("DamageTaken", 0), ""),
        ("Damage Dealt", xml => xml.GetValue("DamageDealt", 0), ""),
        ("Teleports", xml => xml.GetValue("Teleports", 0), ""),
        ("Potions Drank", xml => xml.GetValue("PotionsDrank", 0), ""),
        ("Quests Completed", xml => xml.GetValue("QuestsCompleted", 0), ""),
        ("Dungeons Completed", CountDungeons, ""),
        ("Escapes", xml => xml.GetValue("Escapes", 0), ""),
        ("Near Death Escapes", xml => xml.GetValue("NearDeathEscapes", 0), ""),
        ("Party Member Level Ups", xml => xml.GetValue("LevelUpAssists", 0), "")
    ];

    public readonly SavedCharacter Character;

    public readonly string Name = "";

    public readonly string Killer = "";

    public readonly DateTime DeathDate;

    public readonly int BaseFame;

    public readonly int TotalFame;

    public readonly (string Name, int Value, string Unit)[] Stats = []; // without the ones that are 0

    public readonly FameBonus[] Bonuses = [];

    public readonly string Error = "";

    public FameData(XElement xml) {
        var character = xml.Element("Char");
        Character = new SavedCharacter(character);
        Name = character.Element("Account").GetValue("Name", "");
        Killer = xml.GetValue("KilledBy", "");
        DeathDate = DateTimeOffset.FromUnixTimeSeconds(xml.GetValue("KilledOn", xml.GetValue("CreatedOn", 0))).LocalDateTime;
        BaseFame = xml.GetValue("BaseFame", 0);
        TotalFame = xml.GetValue("TotalFame", 0);
        Stats = GetStats(xml).Where(s => s.Value != 0).ToArray();
        Bonuses = xml.Elements("Bonus").Select(b => new FameBonus(b)).ToArray();
    }

    public FameData(string error) {
        Error = error;
    }

    /// <param name="xml"> The element that has one for each stat </param>
    public static (string Name, int Value, string Unit)[] GetStats(XElement xml) => StatTypes.Select(s => (s.Name, s.GetValue(xml), s.Unit)).ToArray();

    // One element for every dungeon, like SnakePitsCompleted
    private static int CountDungeons(XElement xml) => xml.Elements().Select(e => e.Name.LocalName).Where(n => n.EndsWith("Completed") && n != "QuestsCompleted").Sum(n => xml.GetValue(n, 0));
}

public sealed class FameBonus(XElement xml) {

    public readonly string Name = xml.GetAttribute("id", "");

    public readonly string Description = xml.GetAttribute("desc", "");

    public readonly int Fame = int.TryParse(xml.Value, out var fame) ? fame : 0;
}
