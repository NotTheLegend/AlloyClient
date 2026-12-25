using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace AlloyClient.Data;

public enum NewsType {
    Large = 0,
    Small = 1,
    Text = 2
}

public sealed class NewsData : IGlobalData {

    public readonly NewsItem[] NewsList;

    public readonly NewsItem[] Deaths; // the server sends them with the news

    public NewsData(IEnumerable<XElement> xmls) {
        var items = xmls.ToLookup(n => n.GetValue("Link", "").StartsWith(NewsItem.DeathLink));
        NewsList = items[false].Select((n, i) => new NewsItem(n, i == 0 ? NewsType.Large : NewsType.Text)).ToArray();
        Deaths = items[true].Select(n => new NewsItem(n, NewsType.Text)).ToArray();
    }
}

public sealed class NewsItem(XElement xml, NewsType defaultType) {

    public const string DeathLink = "fame:"; // and the character id

    public readonly NewsType Type = Enum.TryParse<NewsType>(xml.GetValue("Type", ""), true, out var type) && Enum.IsDefined(type) ? type : defaultType;

    // "sheet:index" from the game or ui atlas, or one of the names in NewsImage
    public readonly string Icon = xml.GetValue("Icon", "");

    public readonly string Title = xml.GetValue("Title", "");

    public readonly string TagLine = xml.GetValue("TagLine", "");

    public readonly string Link = xml.GetValue("Link", "");

    public readonly int Date = xml.GetValue("Date", 0);

    public bool IsDeath => Link.StartsWith(DeathLink);

    public int DeadCharId => int.TryParse(Link[DeathLink.Length..], out var id) ? id : -1;
}