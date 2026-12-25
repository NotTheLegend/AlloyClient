using System.Linq;
using System.Xml.Linq;

namespace AlloyClient.Data;

// the names are what the server expects, in lower case
public enum LegendsTimespan {
    Week = 0,
    Month = 1,
    All = 2
}

public sealed class LegendsData {

    private const int MaxLegends = 20;

    public readonly Legend[] Legends = [];

    public readonly string Error = "";

    public LegendsData(XElement xml) {
        Legends = xml.Elements("FameListElem").Select(l => new Legend(l)).OrderByDescending(l => l.TotalFame).Take(MaxLegends).ToArray();
    }

    public LegendsData(string error) {
        Error = error;
    }
}

public sealed class Legend(XElement xml) {

    public readonly int AccountId = xml.GetAttribute("accountId", -1);

    public readonly int CharId = xml.GetAttribute("charId", -1);

    public readonly string Name = xml.GetValue("Name", "");

    public readonly int TotalFame = xml.GetValue("TotalFame", 0);

    public readonly SavedCharacter Character = new(xml);
}
