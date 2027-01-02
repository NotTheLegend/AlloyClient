using System.Xml.Linq;

namespace AlloyClient.AssetLibraries.Properties;

public struct DyeProperties {

    public readonly uint Type;
    public readonly int TextureId;
    public readonly AtlasData Texture;
    
    
    
    public DyeProperties(uint type, XElement xml) {
        Type = type;
        
        if (xml.HasElement("Tex1")) {
            TextureId = xml.GetValue("Tex1", 0);
            Texture = GetDyeTexture(TextureId);
        } else if (xml.HasElement("Tex2")) {
            TextureId = xml.GetValue("Tex2", 0);
            Texture = GetDyeTexture(TextureId);
        } else if (xml.HasElement("Tex3")) {
            TextureId = xml.GetValue("Tex3", 0);
            Texture = GetDyeTexture(TextureId);
        } else {
            // invalid dye xml
        }
    }
    
    private static AtlasData GetDyeTexture(int id) {
        var value = id & 0xFFFFFF;
        return (id >>> 24) switch {
            1 => AtlasData.FromColor(Color.RGB((uint)value)),
            4 => GetTextile("textile4x4", value),
            5 => GetTextile("textile5x5", value),
            9 => GetTextile("textile9x9", value),
            10 => GetTextile("textile10x10", value),
            _ => new AtlasData()
        };
    }
    
    private static AtlasData GetTextile(string sheet, int index) {
        var uv = Main.Atlas.GetAtlasData(sheet, index);
        
        if (uv.HasArea) {
            uv.RemovePadding();
        }
        
        return uv;
    }
}