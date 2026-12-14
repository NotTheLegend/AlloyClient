using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Xml.Linq;
using Alloy.Common;
using Alloy.ContentReader;
using ReFuel.Stb;
using StbRectPackSharp;

namespace Alloy.ContentBuilder.Builders;

public static class FontBuilder {
    
    [DoesNotReturn]
    private static void ThrowException(string error) => throw new Exception($"MSDF Importer - {error}");
    
    // needs to be in sync with FontType enum from UiLib. Matched ignoring case, the spelling here is what gets written
    private static readonly HashSet<string> FontTypes = new(["Normal", "Bold", "Italic", "BoldItalic"], StringComparer.OrdinalIgnoreCase);

    private record FontFamily(string Group, List<(string, string)> FontPaths, int OutlineSize, string CharacterSet) {
        public static FontFamily Parse(XElement xml, string readFolder) {
            var group = xml.GetAttribute<string>("group");
            var seen = new HashSet<string>();
            var fontPaths = xml.Elements("FontPath").Select(i => {
                var given = i.GetAttribute("type", "Normal");
                if (!FontTypes.TryGetValue(given, out var type)) {
                    ThrowException($"Font family '{group}' has FontPath '{i.Value}' with invalid type '{given}', must be one of: {string.Join(", ", FontTypes)}");
                }

                if (!seen.Add(type)) {
                    ThrowException($"Font family '{group}' has more than one {type} FontPath ('{i.Value}')");
                }

                return (type, Path.CombineAlt(readFolder, i.Value));
            }).ToList();

            if (fontPaths.All(i => i.type != "Normal")) {
                ThrowException($"Font family '{group}' has no Normal FontPath, every family needs one");
            }

            var outlineSize = xml.GetValue("MaxOutlineSize", 16);
            var charSet = "";
            foreach (var elem in xml.Elements("CharRange")) {
                var start = elem.GetAttribute<uint>("start");
                var end = elem.GetAttribute<uint>("end");
                if (end < start) {
                    ThrowException($"End character {(char) end} was lower value than start character {(char) start}");
                }

                charSet += $"[0x{start:x4}, 0x{end:x4}],";
            }

            return new FontFamily(group, fontPaths, outlineSize, charSet);
        }
    }
    
    private static string _workPath;
    private static string _genPath;

    public static void Process(FileSettings settings, Paths paths) {
        Init();
        
        var name = Path.GetFileName(settings.File);
        var mainXml = XElement.Parse(File.ReadAllText(settings.File!));
        var readFolder = Path.CombineAlt(paths.Content, mainXml.GetAttribute("source", ""));
        var fonts = new List<FontFamily>();

        foreach (var xml in mainXml.Elements("Family")) {
            fonts.Add(FontFamily.Parse(xml, readFolder));
        }

        var isSame = CheckHash(settings.File, fonts, paths);

        if (isSame) {
            Console.WriteLine($"Skipping: {name}");
            return;
        }
        
        GenerateFonts(fonts);
        var atlas = GenerateAtlas(fonts);
        
        Write(atlas, fonts, settings.File, paths);

        Console.WriteLine($"Building: {name}");
    }
    
    private static void Init() {
        _workPath = Path.CombineAlt(AppDomain.CurrentDomain.BaseDirectory, "temp");
        _genPath = Path.CombineAlt(AppDomain.CurrentDomain.BaseDirectory, "msdf-atlas-gen-w64.exe");

        if (!File.Exists(_genPath)) {
            throw new Exception($"Missing atlas gen at {_genPath}");
        }
        
        if (!Directory.Exists(_workPath)) {
            Directory.CreateDirectory(_workPath);
        }
    }
    
    private static bool CheckHash(string mainFile, List<FontFamily> fonts, Paths paths) {
        var allSame = HashManager.CheckFileHash(mainFile, paths);

        foreach (var font in fonts) {
            foreach (var (type, fontPath) in font.FontPaths) {
                allSame = allSame && HashManager.CheckFileHash(fontPath, paths);
            }
        }
        
        return allSame;
    }
    
    private static void Write(AtlasResult atlas, List<FontFamily> fonts, string file, Paths paths) {
        var newFile = Path.ChangeExtension(file.Replace(paths.Content, paths.Output), ".msdf");
        Directory.CreateDirectory(Path.GetDirectoryName(newFile)!);

        using var stream = File.Create(newFile);
        using var writer = new BinaryWriter(stream);

        writer.Write(FontAtlas.AtlasSize);
        writer.Write(atlas.Sheets.Count);
        var png = new StbImageWriteSharp.ImageWriter();
        using var pngStream = new MemoryStream();
        foreach (var sheet in atlas.Sheets) {
            pngStream.SetLength(0);
            png.WritePng(sheet, FontAtlas.AtlasSize, FontAtlas.AtlasSize, StbImageWriteSharp.ColorComponents.RedGreenBlueAlpha, pngStream);
            writer.Write((int) pngStream.Length);
            writer.Write(pngStream.GetBuffer(), 0, (int) pngStream.Length);
        }

        writer.Write(fonts.Count);
        foreach (var font in fonts) {
            WriteFamily(writer, font, atlas.Placements[font.Group]);
        }
    }

    private static void WriteFamily(BinaryWriter writer, FontFamily font, Dictionary<(int Variant, int Glyph), GlyphPlacement> placements) {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.CombineAlt(_workPath, $"{font.Group}-layout.json")));
        var root = doc.RootElement;
        var info = root.GetProperty("atlas");
        var variants = Variants(root);
        if (variants.Count != font.FontPaths.Count) {
            ThrowException($"Font group {font.Group}: atlas has {variants.Count} variants but {font.FontPaths.Count} fonts were given");
        }

        writer.Write(font.Group);
        writer.Write(GetFloat(info, "distanceRange"));
        writer.Write(GetFloat(info, "size"));

        writer.Write(variants.Count);
        for (var v = 0; v < variants.Count; v++) {
            var variant = variants[v];
            writer.Write(font.FontPaths[v].Item1);

            var metrics = variant.GetProperty("metrics");
            writer.Write(GetFloat(metrics, "lineHeight"));
            writer.Write(GetFloat(metrics, "ascender") * -1);
            writer.Write(GetFloat(metrics, "descender") * -1);

            var glyphs = variant.GetProperty("glyphs");
            writer.Write(glyphs.GetArrayLength());
            var g = 0;
            foreach (var glyph in glyphs.EnumerateArray()) {
                writer.Write((ushort) glyph.GetProperty("unicode").GetInt32());
                writer.Write(GetFloat(glyph, "advance"));

                // Plane bounds (em units, y flipped), zero for glyphs without geometry such as space
                if (glyph.TryGetProperty("planeBounds", out var plane)) {
                    writer.Write(GetFloat(plane, "left"));
                    writer.Write(GetFloat(plane, "right"));
                    writer.Write(GetFloat(plane, "top") * -1);
                    writer.Write(GetFloat(plane, "bottom") * -1);
                } else {
                    WriteZeros(writer, 4);
                }
                
                if (placements.TryGetValue((v, g), out var placed)) {
                    writer.Write(placed.Page);
                    writer.Write(placed.U0);
                    writer.Write(placed.U1);
                    writer.Write(placed.V0);
                    writer.Write(placed.V1);
                } else {
                    writer.Write(0);
                    WriteZeros(writer, 4);
                }

                g++;
            }

            if (variant.TryGetProperty("kerning", out var kernings)) {
                writer.Write(kernings.GetArrayLength());
                foreach (var kern in kernings.EnumerateArray()) {
                    writer.Write((ushort) kern.GetProperty("unicode1").GetInt32());
                    writer.Write((ushort) kern.GetProperty("unicode2").GetInt32());
                    writer.Write(GetFloat(kern, "advance"));
                }
            } else {
                writer.Write(0);
            }
        }
    }

    private static float GetFloat(JsonElement element, string name) => element.GetProperty(name).GetSingle();

    private static void WriteZeros(BinaryWriter writer, int count) {
        for (var i = 0; i < count; i++) {
            writer.Write(0f);
        }
    }

    private static void GenerateFonts(List<FontFamily> fonts) {
        foreach (var font in fonts) {
            var charsetPath = Path.CombineAlt(_workPath, $"{font.Group}-charset.txt");
            var jsonPath = Path.CombineAlt(_workPath, $"{font.Group}-layout.json");
            var atlasPath = Path.CombineAlt(_workPath, $"{font.Group}-atlas.png");
            
            File.WriteAllText(charsetPath, font.CharacterSet);
            
            var args = "";
            foreach (var (type, fontPath) in font.FontPaths) {
                if (args.Length > 0)
                    args += " -and ";
                args += $"-font \"{fontPath}\"";
            }
            
            args += $" -type mtsdf -charset \"{charsetPath}\" -imageout \"{atlasPath}\" -size 64 -pxrange {font.OutlineSize} -json \"{jsonPath}\" -yorigin top";
            
            ProcessStartInfo startInfo;
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) {
                startInfo = new ProcessStartInfo("wine") {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    Arguments = _genPath + " " + args
                };
            } else {
                startInfo = new ProcessStartInfo(_genPath) {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    Arguments = args
                };
            }

            var process = System.Diagnostics.Process.Start(startInfo);
            if (process == null) {
                throw new InvalidOperationException("Could not start msdf-atlas-gen.exe");
            }

            process.WaitForExit();
            if (process.ExitCode != 0) {
                ThrowException($"msdf-atlas-gen failed for font group {font.Group} (exit code {process.ExitCode})");
            }
        }
    }
    
    private readonly record struct GlyphCut(int Variant, int Glyph, int X, int Y, int W, int H, float Left, float Top, float Right, float Bottom);
    
    private record AtlasResult(List<byte[]> Sheets, Dictionary<string, Dictionary<(int Variant, int Glyph), GlyphPlacement>> Placements);
    
    private static unsafe AtlasResult GenerateAtlas(List<FontFamily> fonts) {
        var size = FontAtlas.AtlasSize;
        var padding = FontAtlas.Padding;
        var stbContext = new StbRectPack.stbrp_context(size);
        StbRectPack.stbrp_init_target(&stbContext, size, size, stbContext.all_nodes, size);

        var sheets = new List<byte[]>();
        var placements = new Dictionary<string, Dictionary<(int, int), GlyphPlacement>>();
        
        var textureIndex = 0;
        var currentSheet = new byte[size * size * 4];
        var sheetUsed = false;

        foreach (var font in fonts) {
            using var png = StbImage.Load(File.ReadAllBytes(Path.CombineAlt(_workPath, $"{font.Group}-atlas.png")), StbiImageFormat.Rgba);
            var source = png.AsSpan<byte>();
            var pending = BuildCuts(font.Group);
            var familyPlacements = new Dictionary<(int, int), GlyphPlacement>(pending.Count);
            placements[font.Group] = familyPlacements;

            while (pending.Count > 0) {
                var rects = new StbRectPack.stbrp_rect[pending.Count];
                for (var i = 0; i < rects.Length; i++) {
                    rects[i].id = i;
                    rects[i].w = pending[i].W + padding * 2;
                    rects[i].h = pending[i].H + padding * 2;
                }
                
                fixed (StbRectPack.stbrp_rect* rectsPtr = rects) {
                    StbRectPack.stbrp_pack_rects(&stbContext, rectsPtr, rects.Length);
                }

                var next = new List<GlyphCut>();
                foreach (var rect in rects) {
                    var cut = pending[rect.id];
                    if (rect.was_packed == 0) {
                        next.Add(cut);
                        continue;
                    }

                    var dstX = rect.x + padding;
                    var dstY = rect.y + padding;
                    for (var row = 0; row < cut.H; row++) {
                        source.Slice(((cut.Y + row) * png.Width + cut.X) * 4, cut.W * 4).CopyTo(currentSheet.AsSpan(((dstY + row) * size + dstX) * 4));
                    }

                    // Same offset inside the cell as in the family's atlas, normalized to the sheet
                    familyPlacements[(cut.Variant, cut.Glyph)] = new GlyphPlacement(textureIndex,
                        (dstX + cut.Left - cut.X) / size, (dstX + cut.Right - cut.X) / size,
                        (dstY + cut.Top - cut.Y) / size, (dstY + cut.Bottom - cut.Y) / size);
                    sheetUsed = true;
                }

                if (next.Count == 0) {
                    break;
                }

                // Sheet full
                if (!sheetUsed) {
                    ThrowException($"Font group {font.Group}: glyphs don't fit on an empty {size} sheet");
                }

                StbRectPack.stbrp_init_target(&stbContext, size, size, stbContext.all_nodes, size);
                sheets.Add(currentSheet);
                currentSheet = new byte[size * size * 4];
                sheetUsed = false;
                textureIndex++;
                pending = next;
            }
        }

        if (sheetUsed) {
            sheets.Add(currentSheet);
        }

        stbContext.Dispose();
        return new AtlasResult(sheets, placements);
    }
    
    private static List<JsonElement> Variants(JsonElement root) => root.TryGetProperty("variants", out var variants) ? [.. variants.EnumerateArray()] : [root];
    
    private static List<GlyphCut> BuildCuts(string group) {
        var jsonPath = Path.CombineAlt(_workPath, $"{group}-layout.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(jsonPath));

        var cuts = new List<GlyphCut>();
        var variant = 0;
        foreach (var v in Variants(doc.RootElement)) {
            var glyph = 0;
            foreach (var g in v.GetProperty("glyphs").EnumerateArray()) {
                if (g.TryGetProperty("atlasBounds", out var b)) {
                    var left = b.GetProperty("left").GetSingle();
                    var top = b.GetProperty("top").GetSingle();
                    var right = b.GetProperty("right").GetSingle();
                    var bottom = b.GetProperty("bottom").GetSingle();
                    var x = (int) MathF.Floor(left);
                    var y = (int) MathF.Floor(top);
                    var w = (int) MathF.Ceiling(right) - x;
                    var h = (int) MathF.Ceiling(bottom) - y;
                    if (w + FontAtlas.Padding * 2 > FontAtlas.AtlasSize || h + FontAtlas.Padding * 2 > FontAtlas.AtlasSize) {
                        ThrowException($"Font group {group}: glyph {g.GetProperty("unicode").GetInt32()} ({w}x{h}) is bigger than a {FontAtlas.AtlasSize} sheet");
                    }

                    cuts.Add(new GlyphCut(variant, glyph, x, y, w, h, left, top, right, bottom));
                }

                glyph++;
            }

            variant++;
        }

        return cuts;
    }
}
