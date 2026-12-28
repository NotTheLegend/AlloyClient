using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace AlloyClient.Ui.MapEditor;

public enum OriginGroup {
    Realm,
    Dungeon,
    Other
}

/// <summary> What an object is and where it's from, found out from its xml and the file it's in </summary>
public static class ObjectKinds {

    private static readonly string[] BossProperties = ["Quest", "HealthBarBoss", "EventChestBoss", "Oryx"];

    /// <summary> An object can be more than one of them, bosses are also enemies. The last one is for everything that isn't any of the others </summary>
    public static readonly (string Name, string Description, Func<XElement, bool> Matches)[] All = [
        ("Enemies", "Everything that fights, also bosses", IsEnemy),
        ("Bosses", "The ones with a quest marker or a boss health bar", xml => IsEnemy(xml) && BossProperties.Any(name => Has(xml, name))),
        ("Breakable", "Can be destroyed but doesn't fight", xml => Has(xml, "Enemy") && !IsEnemy(xml)),
        ("Walls", "Walls and fences, they connect or fill the whole tile", IsWall),
        ("Obstacles", "Can't be walked through, like trees and statues", xml => IsPlain(xml) && !Has(xml, "DrawOnGround") && Has(xml, "OccupySquare")),
        ("Decoration", "Can be walked through", xml => IsPlain(xml) && !Has(xml, "DrawOnGround") && !Has(xml, "OccupySquare")),
        ("Floor", "Flat on the ground, like rugs and stains", xml => IsPlain(xml) && Has(xml, "DrawOnGround")),
        ("Portals", "To other worlds", xml => GetClass(xml).Contains("Portal")),
        ("Containers", "Chests, bags and everything else that has items", xml => GetClass(xml).Contains("Container") || GetClass(xml).EndsWith("Chest")),
        ("Other", "Shops, signs, pets, decoys...", _ => false)
    ];

    // Files that aren't of a dungeon. New ones are expected to be
    private static readonly Dictionary<string, string> RealmFiles = new() {
        ["Shore"] = "Shore", ["Low"] = "Lowlands", ["Mid"] = "Midlands", ["High"] = "Highlands", ["Mountains"] = "Mountains", ["Heroes"] = "Quest heroes", ["Encounters"] = "Event bosses"
    };

    private static readonly Dictionary<string, string> OtherFiles = new() {
        ["Objects"] = "Common objects", ["StaticObjects"] = "Common objects", ["Allies"] = "Allies", ["Containers"] = "Containers", ["GraveStones"] = "Gravestones", ["NPCs"] = "NPCs",
        ["Permapets"] = "Pets", ["Pets"] = "Pets", ["Players"] = "Players", ["PlayersZombies"] = "Zombie players", ["Portals"] = "Portals", ["eventChestObjects"] = "Event chests"
    };

    private static readonly Dictionary<string, string> DungeonFiles = new() { // the ones with a strange name
        ["archbishopObjectsMen"] = "Archbishop", ["CaveOfAThousandTreasures"] = "Cave Of A Thousand Treasures", ["oryxSanctuaryUObjects"] = "Oryx Sanctuary"
    };

    private static readonly string[] OtherWords = ["Nexus", "Testing", "Tutorial"];

    private static string GetClass(XElement xml) => xml.Element("Class")?.Value.Trim() ?? "";

    private static bool Has(XElement xml, string name) => ElementFilter.HasProperty(xml, name);

    private static bool IsEnemy(XElement xml) => Has(xml, "Enemy") && GetClass(xml) == "Character";

    private static bool IsWall(XElement xml) => GetClass(xml).EndsWith("Wall");

    private static bool IsPlain(XElement xml) => GetClass(xml) is "GameObject" or "SpiderWeb" or "Stalagmite" && !Has(xml, "Enemy");

    /// <summary> One bit for each of <see cref="All"/> </summary>
    public static int GetKinds(XElement xml) {
        var kinds = 0;
        for (var i = 0; i < All.Length; i++) {
            if (All[i].Matches(xml)) {
                kinds |= 1 << i;
            }
        }

        return kinds == 0 ? 1 << All.Length - 1 : kinds;
    }

    /// <summary> More than one file can have the same name, some dungeons are in two of them </summary>
    public static (OriginGroup Group, string Name) GetOrigin(string file) {
        if (RealmFiles.TryGetValue(file, out var name)) {
            return (OriginGroup.Realm, name);
        }

        if (OtherFiles.TryGetValue(file, out name)) {
            return (OriginGroup.Other, name);
        }

        if (!DungeonFiles.TryGetValue(file, out name)) {
            name = SplitWords(file.Replace("EmbeddedData_", "").Replace("nexus", "Nexus").Replace("Objects", "").Replace("Object", ""), false);
        }

        return (OtherWords.Any(name.Contains) ? OriginGroup.Other : OriginGroup.Dungeon, name);
    }

    /// <summary> "NoMiniMap" is "No Mini Map" </summary>
    public static string SplitWords(string name, bool lowercase) {
        var text = new StringBuilder();
        for (var i = 0; i < name.Length; i++) {
            if (i == 0) {
                text.Append(char.ToUpperInvariant(name[i]));
            } else if (char.IsUpper(name[i]) && !char.IsUpper(name[i - 1])) {
                text.Append(' ').Append(lowercase ? char.ToLowerInvariant(name[i]) : name[i]);
            } else {
                text.Append(name[i]);
            }
        }

        return text.ToString();
    }
}
