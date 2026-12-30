using System.Linq;
using System.Xml.Linq;
using AlloyClient.Game.Objects.Enums;

namespace AlloyClient.Data;

public sealed class GuildData {

    public readonly string Name = "";

    public readonly int Fame;

    public readonly GuildMember[] Members = [];

    public readonly string Error = "";

    public GuildData(XElement xml) {
        Name = xml.GetAttribute("name", "");
        Fame = xml.GetValue("CurrentFame", 0);
        Members = xml.Elements("Member").Select(m => new GuildMember(m)).ToArray();
    }

    public GuildData(string error) {
        Error = error;
    }
}

public sealed class GuildMember(XElement xml) {

    public readonly string Name = xml.GetValue("Name", "");

    public readonly int Fame = xml.GetValue("Fame", 0);

    public GuildRank Rank = (GuildRank)xml.GetValue("Rank", 0);
}
