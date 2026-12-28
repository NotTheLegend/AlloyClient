using System.Xml.Linq;

namespace AlloyClient.Assets.XmlStructs;

public sealed class RegionProperties(XElement e) {
    public readonly byte Type = (byte)e.GetAttribute<ushort>("type"); // bytes can't be read as hex
    public readonly string Id = e.GetAttribute<string>("id");
    public readonly Color Color = Color.RGB(e.GetValue<uint>("Color"));
}
