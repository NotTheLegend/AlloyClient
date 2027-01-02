using System.Xml.Linq;

namespace AlloyClient.AssetLibraries.Properties;

public class WhileMovingProperties {
    public readonly float Z;
    public readonly bool Flying;

    public WhileMovingProperties(XElement xml) {
        Z = xml.GetValue("Z", 0f);
        Flying = xml.HasElement("Flying");
    }
}
