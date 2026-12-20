using System.Xml.Linq;

namespace AlloyClient.Assets.XmlStructs;

public class WhileMovingProperties {
    public readonly float Z;
    public readonly bool Flying;

    public WhileMovingProperties(XElement e) {
        Z = e.GetValue("Z", 0f);
        Flying = e.HasElement("Flying");
    }
}
