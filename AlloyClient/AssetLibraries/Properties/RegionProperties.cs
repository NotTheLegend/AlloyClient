using System.Xml.Linq;

namespace AlloyClient.AssetLibraries.Properties;

public sealed class RegionProperties(XElement xml) {
    public readonly byte Type = (byte)xml.GetAttribute<ushort>("type"); // bytes can't be read as hex
    public readonly string Id = xml.GetAttribute<string>("id");
    public readonly Color Color = Color.RGB(xml.GetValue<uint>("Color"));
}
