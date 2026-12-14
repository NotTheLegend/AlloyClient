namespace Alloy.Content;

public readonly record struct Kerning(char First, char Second, float Advance);

public sealed record FontVariantData(int Type, float LineHeight, float Ascender, float Descender, FontGlyph[] Glyphs, Kerning[] Kernings);

public sealed record FontFamilyData(string Name, float PixelRange, float EmSize, FontVariantData[] Variants);

public sealed record FontAtlasData(FontFamilyData[] Families) {
    
    public const int AtlasSize = 2048;
    public const int Padding = 1;

    public void Write(BinaryWriter writer, TextureLayers sheets) {
        sheets.Write(writer);

        writer.Write(Families.Length);
        foreach (var family in Families) {
            writer.Write(family.Name);
            writer.Write(family.PixelRange);
            writer.Write(family.EmSize);

            writer.Write(family.Variants.Length);
            foreach (var variant in family.Variants) {
                writer.Write(variant.Type);
                writer.Write(variant.LineHeight);
                writer.Write(variant.Ascender);
                writer.Write(variant.Descender);

                writer.Write(variant.Glyphs.Length);
                foreach (var glyph in variant.Glyphs) {
                    writer.Write((ushort) glyph.Character);
                    writer.Write(glyph.Advance);
                    writer.Write(glyph.Position);
                    writer.Write(glyph.TextureIndex);
                    writer.Write(glyph.UV);
                }

                writer.Write(variant.Kernings.Length);
                foreach (var kern in variant.Kernings) {
                    writer.Write((ushort) kern.First);
                    writer.Write((ushort) kern.Second);
                    writer.Write(kern.Advance);
                }
            }
        }
    }

    public static FontAtlasData Read(BinaryReader reader, IFontLoader loader) {
        TextureLayers.Read(reader, loader);

        var families = new FontFamilyData[reader.ReadInt32()];
        for (var f = 0; f < families.Length; f++) {
            var name = reader.ReadString();
            var pixelRange = reader.ReadSingle();
            var emSize = reader.ReadSingle();

            var variants = new FontVariantData[reader.ReadInt32()];
            for (var v = 0; v < variants.Length; v++) {
                var type = reader.ReadInt32();
                if (!loader.IsValidEnum(type)) {
                    throw new InvalidDataException($"Font family '{name}' has a variant with unknown FontType {type}");
                }

                var lineHeight = reader.ReadSingle();
                var ascender = reader.ReadSingle();
                var descender = reader.ReadSingle();

                var glyphs = new FontGlyph[reader.ReadInt32()];
                for (var i = 0; i < glyphs.Length; i++) {
                    var c = (char) reader.ReadUInt16();
                    var advance = reader.ReadSingle();
                    var position = reader.ReadGlyphData();
                    var page = reader.ReadInt32();
                    var uv = reader.ReadGlyphData();
                    glyphs[i] = new FontGlyph(c, advance, position, page, uv);
                }

                var kernings = new Kerning[reader.ReadInt32()];
                for (var i = 0; i < kernings.Length; i++) {
                    kernings[i] = new Kerning((char) reader.ReadUInt16(), (char) reader.ReadUInt16(), reader.ReadSingle());
                }

                variants[v] = new FontVariantData(type, lineHeight, ascender, descender, glyphs, kernings);
            }

            families[f] = new FontFamilyData(name, pixelRange, emSize, variants);
        }

        return new FontAtlasData(families);
    }
}
