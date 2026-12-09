using System.Numerics;
using System.Text.Json;
using System.Xml.Linq;
using Alloy.Common;
using Alloy.Common.Structs;
using StbImageSharp;

namespace Alloy.ContentBuilder;

public record struct FolderSettings(string Folder, string Ext);

public record struct FileSettings(string File);

public record ModelData(List<int> Indices, List<Vector3> Vertices, List<Vector3> Normals, List<Vector2> UV, bool HasUv) {
    
    public void Write(BinaryWriter writer) {
        var len = Indices.Count;
        writer.Write(len);
        for (var i = 0; i < len; i++) {
            writer.Write(Indices[i]);
        }

        len = Vertices.Count;
        writer.Write(len);
        for (var i = 0; i < len; i++) {
            writer.Write(Vertices[i].X);
            writer.Write(Vertices[i].Y);
            writer.Write(Vertices[i].Z);
            
            writer.Write(Normals[i].X);
            writer.Write(Normals[i].Y);
            writer.Write(Normals[i].Z);
            
            writer.Write(UV[i].X);
            writer.Write(UV[i].Y);
        }
        
        writer.Write(HasUv);
    }
}

public record FontData(byte[] Atlas, List<string> Types, string Json) {

    public void Write(BinaryWriter writer) {
        using var jdoc = JsonDocument.Parse(Json);
        var root = jdoc.RootElement;

        var atlas = root.GetProperty("atlas");
        var width = GetFloat(atlas, "width");
        var height = GetFloat(atlas, "height");

        var variants = root.GetProperty("variants");
        if (variants.GetArrayLength() != Types.Count) {
            throw new Exception($"Font atlas has {variants.GetArrayLength()} variants but {Types.Count} font types were given");
        }

        writer.Write(Atlas.Length);
        writer.Write(Atlas);

        writer.Write(GetFloat(atlas, "distanceRange"));
        writer.Write(GetFloat(atlas, "size"));

        writer.Write(Types.Count);
        var idx = 0;
        foreach (var variant in variants.EnumerateArray()) {
            writer.Write(Types[idx++]);

            var metrics = variant.GetProperty("metrics");
            writer.Write(GetFloat(metrics, "lineHeight"));
            writer.Write(GetFloat(metrics, "ascender") * -1);
            writer.Write(GetFloat(metrics, "descender") * -1);

            var glyphs = variant.GetProperty("glyphs");
            writer.Write(glyphs.GetArrayLength());
            foreach (var glyph in glyphs.EnumerateArray()) {
                writer.Write((ushort)glyph.GetProperty("unicode").GetInt32());
                writer.Write(GetFloat(glyph, "advance"));

                // Plane bounds (em units, y flipped), zero for glyphs without geometry such as space
                if (glyph.TryGetProperty("planeBounds", out var plane)) {
                    writer.Write(GetFloat(plane, "left"));
                    writer.Write(GetFloat(plane, "right"));
                    writer.Write(GetFloat(plane, "top") * -1);
                    writer.Write(GetFloat(plane, "bottom") * -1);
                } else {
                    WriteZeroBounds(writer);
                }

                // Atlas bounds normalized to uv
                if (glyph.TryGetProperty("atlasBounds", out var bounds)) {
                    writer.Write(GetFloat(bounds, "left") / width);
                    writer.Write(GetFloat(bounds, "right") / width);
                    writer.Write(GetFloat(bounds, "top") / height);
                    writer.Write(GetFloat(bounds, "bottom") / height);
                } else {
                    WriteZeroBounds(writer);
                }
            }

            var kernings = variant.GetProperty("kerning");
            writer.Write(kernings.GetArrayLength());
            foreach (var kern in kernings.EnumerateArray()) {
                writer.Write((ushort)kern.GetProperty("unicode1").GetInt32());
                writer.Write((ushort)kern.GetProperty("unicode2").GetInt32());
                writer.Write(GetFloat(kern, "advance"));
            }
        }
    }

    private static float GetFloat(JsonElement element, string name) => element.GetProperty(name).GetSingle();

    private static void WriteZeroBounds(BinaryWriter writer) {
        writer.Write(0f);
        writer.Write(0f);
        writer.Write(0f);
        writer.Write(0f);
    }
}

public record Paths(string Content, string Output);

public record StaticSheet(string File, string Lookup, int Width, int Height) {
    public static StaticSheet Parse(XElement xml, string path) {
        var file = Path.CombineAlt(path, xml.Value);
        var lookup = xml.GetAttribute("name", "ERROR");
        var w = xml.GetAttribute("w", -1);
        var h = xml.GetAttribute("h", -1);
        return new StaticSheet(file, lookup, w, h);
    }
}

public record AnimatedSheet(string File, string Lookup, int Width, int Height, Grouping Grouping) {
    public static AnimatedSheet Parse(XElement xml, string path) {
        var file = Path.CombineAlt(path, xml.Value);
        var lookup = xml.GetAttribute("name", "ERROR");
        var w = xml.GetAttribute("w", -1);
        var h = xml.GetAttribute("h", -1);
        Enum.TryParse(xml.GetAttribute("group", "Single"), out Grouping group) ;
        return new AnimatedSheet(file, lookup, w, h, group);
    }
}

public record struct Color(byte R, byte G, byte B, byte A);

public record Atlas(ImageResult Png, Dictionary<string, AtlasData[]> AtlasMapStatic, Dictionary<string, AnimationAtlasData[]> AtlasMapAnimation, Dictionary<string, Color[]> DominantColors) {

    public byte[] File;
    
    public void Write(BinaryWriter writer) {
        writer.Write(File.Length);
        writer.Write(File);

        writer.Write(AtlasMapStatic.Count);

        foreach (var (key, value) in AtlasMapStatic) {
            writer.Write(key);
            writer.Write(value.Length);
            foreach (var data in value) {
                data.Write(writer);
            }
        }

        writer.Write(AtlasMapAnimation.Count);

        foreach (var (key, value) in AtlasMapAnimation) {
            writer.Write(key);
            writer.Write(value.Length);

            foreach (var anim in value) {
                writer.Write(anim.FaceRight.Length);
                foreach (var data in anim.FaceRight) {
                    data.Write(writer);
                }

                writer.Write(anim.FaceDown.Length);
                foreach (var data in anim.FaceDown) {
                    data.Write(writer);
                }

                writer.Write(anim.FaceUp.Length);
                foreach (var data in anim.FaceUp) {
                    data.Write(writer);
                }
            }
        }

        writer.Write(DominantColors.Count);

        foreach (var (key, value) in DominantColors) {
            writer.Write(key);
            writer.Write(value.Length);

            foreach (var color in value) {
                writer.Write(color.R);
                writer.Write(color.G);
                writer.Write(color.B);
                writer.Write(color.A);
            }
        }
    }
}