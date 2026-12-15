namespace Alloy.Content;

public static class Extensions {

    extension(BinaryWriter writer) {
        public void Write(AtlasData data) {
            writer.Write(data.U);
            writer.Write(data.V);
            writer.Write(data.W);
            writer.Write(data.H);
            writer.Write(data.Index);
        }
        
        public void Write(GlyphData glyph) {
            writer.Write(glyph.X0);
            writer.Write(glyph.X1);
            writer.Write(glyph.Y0);
            writer.Write(glyph.Y1);
        }
    }
    
    extension(BinaryReader reader) {
        public AtlasData ReadAtlasData() => new() {
            U = reader.ReadSingle(),
            V = reader.ReadSingle(),
            W = reader.ReadSingle(),
            H = reader.ReadSingle(),
            Index = reader.ReadInt32()
        };
        
        public GlyphData ReadGlyphData() => new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
    }
}