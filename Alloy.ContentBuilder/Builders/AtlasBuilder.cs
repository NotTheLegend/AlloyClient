using System.Diagnostics.CodeAnalysis;
using System.Xml.Linq;
using Alloy.Common;
using Alloy.Content;
using ReFuel.Stb;
using StbRectPackSharp;

namespace Alloy.ContentBuilder.Builders;

public static class AtlasBuilder {
    
    private const int AtlasWidth = (int) SpriteAtlasData.AtlasSize;
    private const int AtlasHeight = (int) SpriteAtlasData.AtlasSize;
    private const int Padding = (int) SpriteAtlasData.Padding;

    public static bool WriteLayerPngs; // set by the ATLAS_PNGS define in Program

    public static void Process(FileSettings settings) {
        var name = Path.GetFileName(settings.File);
        
        var mainXml = XElement.Parse(File.ReadAllText(settings.File!));
        var folder = Path.Combine(ContentPaths.Content, mainXml.GetAttribute("source", ""));

        var staticSheets = new List<StaticSheet>();
        var animatedSheets = new List<AnimatedSheet>();

        foreach (var xml in mainXml.Elements()) {
            switch (xml.Name.LocalName) {
                case "Image":
                    staticSheets.Add(StaticSheet.Parse(xml, folder));
                    break;
                case "Animated":
                    animatedSheets.Add(AnimatedSheet.Parse(xml, folder));
                    break;
                default:
                    Console.WriteLine($"Unknown atlas type of '{xml.Name.LocalName}'. Must be 'Image' or 'Animated'");
                    break;
            }
        }

        if (!NeedsBuild(settings.File, staticSheets, animatedSheets)) {
            Console.WriteLine($"Skipping: {name}");
            return;
        }
        
        var atlasName = name!.Split('.')[0];
        var atlas = BuildAtlas(staticSheets, animatedSheets, atlasName);
        
        Write(atlas, settings.File);
        if (WriteLayerPngs) {
            WritePngs(atlas, atlasName);
        }

        Console.WriteLine($"Building: {name}");
    }
    
    private static bool NeedsBuild(string mainFile, List<StaticSheet> sheets1, List<AnimatedSheet> sheets2) {
        var output = ContentPaths.ToOutput(mainFile, ".atlas");
        var needsBuild = false;
        ContentState.NeedsBuild(mainFile, output, ref needsBuild);

        foreach (var sheet in sheets1) {
            ContentState.NeedsBuild(sheet.File, output, ref needsBuild);
        }
        
        foreach (var sheet in sheets2) {
            ContentState.NeedsBuild(sheet.File, output, ref needsBuild);
        }
        
        return needsBuild;
    }
    
    [SuppressMessage("ReSharper.DPA", "DPA0001: Memory allocation issues")]
    private static unsafe Atlas BuildAtlas(List<StaticSheet> statics, List<AnimatedSheet> animated, string name) {
        var stbContext = new StbRectPack.stbrp_context(AtlasWidth);
        StbRectPack.stbrp_init_target(&stbContext, AtlasWidth, AtlasHeight, stbContext.all_nodes, AtlasWidth);

        var layers = new LayerState();
        var atlas = new Atlas(layers.Layers, new Dictionary<string, AtlasData[]>(), new Dictionary<string, AnimationAtlasData[]>(), new Dictionary<AtlasData, Color>());

        foreach (var sheet in statics) {
            try {
                ParseSheet(&stbContext, layers, sheet, atlas);
            } catch (Exception e) {
                Console.WriteLine($"Failed to add image <{sheet.Lookup}>: {e}");
                ContentState.Invalidate(sheet.File); // retry next build
            }
        }
        
        foreach (var sheet in animated) {
            try {
                ParseAnimated(&stbContext, layers, sheet, atlas);
            } catch (Exception e) {
                Console.WriteLine($"Failed to add image <{sheet.Lookup}>: {e}");
                ContentState.Invalidate(sheet.File); // retry next build
            }
        }
        
        stbContext.Dispose();
        
        if (!layers.CurrentUsed && layers.Layers.Count > 1) {
            layers.Layers.RemoveAt(layers.Layers.Count - 1);
        }

        Console.WriteLine($"  {name}: {layers.Layers.Count} layer(s) of {AtlasWidth}x{AtlasHeight}");
        return atlas;
    }
    
    private sealed class LayerState {
        public readonly List<byte[]> Layers = [new byte[AtlasWidth * AtlasHeight * 4]];
        public bool CurrentUsed;
        public int Current => Layers.Count - 1;
    }
    
    private static unsafe int[] PackRects(StbRectPack.stbrp_context* context, LayerState state, StbRectPack.stbrp_rect[] rects, string lookup) {
        var layerOf = new int[rects.Length];
        var pending = new List<int>();
        for (var i = 0; i < rects.Length; i++) {
            if (rects[i].w <= 0 || rects[i].h <= 0) {
                continue;
            }

            if (rects[i].w > AtlasWidth || rects[i].h > AtlasHeight) {
                throw new Exception($"Image <{lookup}> has a {rects[i].w}x{rects[i].h} (padded) cut, bigger than an atlas layer ({AtlasWidth}x{AtlasHeight})");
            }

            pending.Add(i);
        }

        while (pending.Count > 0) {
            var batch = new StbRectPack.stbrp_rect[pending.Count];
            for (var i = 0; i < batch.Length; i++) {
                batch[i] = rects[pending[i]];
                batch[i].id = i;
            }

            fixed (StbRectPack.stbrp_rect* batchPtr = batch) {
                StbRectPack.stbrp_pack_rects(context, batchPtr, batch.Length);
            }

            var next = new List<int>();
            foreach (var rect in batch) {
                var index = pending[rect.id];
                if (rect.was_packed == 0) {
                    next.Add(index);
                    continue;
                }

                rects[index].x = rect.x;
                rects[index].y = rect.y;
                layerOf[index] = state.Current;
                state.CurrentUsed = true;
            }

            if (next.Count == 0) {
                break;
            }
            
            StbRectPack.stbrp_init_target(context, AtlasWidth, AtlasHeight, context->all_nodes, AtlasWidth);
            state.Layers.Add(new byte[AtlasWidth * AtlasHeight * 4]);
            state.CurrentUsed = false;
            pending = next;
        }

        return layerOf;
    }

    private static void Write(Atlas atlas, string file) {
        var newFile = ContentPaths.ToOutput(file, ".atlas");
        Directory.CreateDirectory(Path.GetDirectoryName(newFile)!);

        using var stream = File.Create(newFile);
        using var writer = new BinaryWriter(stream);
        atlas.Write(writer);
    }

    // each layer as a png in the temp folder, to look at what got packed
    private static void WritePngs(Atlas atlas, string name) {
        foreach (var old in Directory.GetFiles(ContentPaths.Temp, $"{name}-layer*.png")) {
            File.Delete(old); // the atlas may have had more layers before
        }

        for (var i = 0; i < atlas.Layers.Count; i++) {
            using var stream = File.Create(Path.Combine(ContentPaths.Temp, $"{name}-layer{i}.png"));
            StbImage.WritePng(new ReadOnlySpan<byte>(atlas.Layers[i]), AtlasWidth, AtlasHeight, StbiImageFormat.Rgba, stream, false);
        }
    }

    private static bool CutHaveData(ReadOnlySpan<byte> pixels, int imageWidth, int startX, int startY, int width, int height) {
        for (var y = startY; y < startY + height; y++) {
            for (var x = startX; x < startX + width; x++) {
                if (pixels[(y * imageWidth + x) * 4 + 3] != 0) {
                    return true;
                }
            }
        }

        return false;
    }

    private static ReadOnlySpan<byte> PreMultiplyAlpha(ReadOnlySpan<byte> pixels) {
        var result = pixels.ToArray();
        for (var i = 0; i < result.Length; i += 4) {
            var alpha = result[i + 3];
            result[i] = (byte)(result[i] * alpha / 255);
            result[i + 1] = (byte)(result[i + 1] * alpha / 255);
            result[i + 2] = (byte)(result[i + 2] * alpha / 255);
        }
        return result;
    }

    private static unsafe void ParseSheet(StbRectPack.stbrp_context* contextPtr, LayerState layers, StaticSheet sheet, Atlas atlas) {
        using var image = StbImage.Load(File.ReadAllBytes(sheet.File), StbiImageFormat.Rgba);
        var pixels = image.AsSpan<byte>();
        if (sheet.PreMultAlpha) {
            pixels = PreMultiplyAlpha(pixels);
        }

        var cutWidth = sheet.Width;
        var cutHeight = sheet.Height;
        
        if (cutWidth == -1) {
            cutWidth = image.Width;
        }

        if (cutHeight == -1) {
            cutHeight = image.Height;
        }

        if (image.Width % cutWidth != 0) {
            throw new Exception($"Skipping image <{sheet.Lookup}>, width <{image.Width}> not a multiple of cutWidth <{cutWidth}>");
        }

        if (image.Height % cutHeight != 0) {
            throw new Exception($"Skipping image <{sheet.Lookup}>, height <{image.Height}> not a multiple of cutHeight <{cutHeight}>");
        }

        var cutSize = cutWidth * cutHeight;
        var len = image.Width * image.Height / cutSize;
        var rectList = new StbRectPack.stbrp_rect[len];
        var adList = new AtlasData[len];
        for (var i = 0; i < len; i++) {
            var curSrcX = i * cutWidth % image.Width;
            var curSrcY = i * cutWidth / image.Width * cutHeight;

            if (CutHaveData(pixels, image.Width, curSrcX, curSrcY, cutWidth, cutHeight)) {
                rectList[i].w = cutWidth + Padding * 2;
                rectList[i].h = cutHeight + Padding * 2;
            } else {
                rectList[i].w = 0;
                rectList[i].h = 0;
            }
        }

        var layerOf = PackRects(contextPtr, layers, rectList, sheet.Lookup);

        for (var i = 0; i < len; i++) {
            var rect = rectList[i];
            adList[i] = AtlasData.FromRaw(rect.x, rect.y, rect.w, rect.h, layerOf[i]);
        }

        atlas.AtlasMapStatic[sheet.Lookup] = adList;

        for (var i = 0; i < len; i++) {
            var rect = rectList[i];

            if (rect.w == 0 || rect.h == 0) {
                continue;
            }

            var layer = layers.Layers[layerOf[i]];
            var curAtlasX = rect.x + Padding;
            var curAtlasY = rect.y + Padding;
            var curSrcX = i * cutWidth % image.Width;
            var curSrcY = i * cutWidth / image.Width * cutHeight;

            for (var j = 0; j < cutSize; j++) {
                var rowCount = j / cutWidth;
                var rowIdx = j % cutWidth;
                var atlasIdx = ((curAtlasY + rowCount) * AtlasWidth + curAtlasX + rowIdx) * 4;
                var srcIdx = ((curSrcY + rowCount) * image.Width + curSrcX + rowIdx) * 4;
                pixels.Slice(srcIdx, 4).CopyTo(layer.AsSpan(atlasIdx));
            }

            AddDominantColor(atlas, adList[i], layer, curAtlasX, curAtlasY, cutWidth, cutHeight);
        }
    }

    // Most common opaque color of a packed texture, read back from its atlas layer
    private static void AddDominantColor(Atlas atlas, AtlasData data, byte[] layer, int x, int y, int width, int height) {
        var counts = new Dictionary<Color, int>();
        var max = 0;
        var dominant = Color.Transparent;

        for (var py = y; py < y + height; py++) {
            for (var px = x; px < x + width; px++) {
                var idx = (py * AtlasWidth + px) * 4;
                if (layer[idx + 3] == 0) {
                    continue;
                }

                var color = new Color(layer[idx], layer[idx + 1], layer[idx + 2], (byte) 255);
                var count = counts[color] = counts.GetValueOrDefault(color) + 1;
                if (count > max) {
                    max = count;
                    dominant = color;
                }
            }
        }

        atlas.DominantColors[data] = dominant;
    }

    private static unsafe void ParseAnimated(StbRectPack.stbrp_context* contextPtr, LayerState layers, AnimatedSheet sheet, Atlas atlas) {
        using var image = StbImage.Load(File.ReadAllBytes(sheet.File), StbiImageFormat.Rgba);
        var pixels = image.AsSpan<byte>();
        var cutWidth = sheet.Width;
        var cutHeight = sheet.Height;
        
        if (cutWidth == -1) {
            cutWidth = image.Width;
        }

        if (cutHeight == -1) {
            cutHeight = image.Height;
        }
        
        if (image.Width % cutWidth != 0) {
            throw new Exception($"Skipping image <{sheet.Lookup}>, width <{image.Width}> not a multiple of cutWidth <{cutWidth}>");
        }

        if (image.Height % cutHeight != 0) {
            throw new Exception($"Skipping image <{sheet.Lookup}>, height <{image.Height}> not a multiple of cutHeight <{cutHeight}>");
        }

        var framesPerRow = image.Width / cutWidth - 1;
        var rowsPerSheet = image.Height / cutHeight;
        
        var group = (int) sheet.Grouping;
        var usedRows = rowsPerSheet / group * group;
        if (usedRows != rowsPerSheet) {
            Console.WriteLine($"Image <{sheet.Lookup}> has {rowsPerSheet} rows, not a multiple of {group}, skipping the last {rowsPerSheet - usedRows} row(s)");
            rowsPerSheet = usedRows;
        }
        
        var len = framesPerRow * rowsPerSheet;
        var rectList = new StbRectPack.stbrp_rect[len];
        for (var r = 0; r < rowsPerSheet; r++) {
            for (var f = 0; f < framesPerRow; f++) {
                var srcX = f * cutWidth;
                var srcY = r * cutHeight;
                var idx = f + framesPerRow * r;
                var frameWidth = f == framesPerRow - 1 ? cutWidth * 2 : cutWidth;

                rectList[idx].w = 0;
                rectList[idx].h = 0;

                if (CutHaveData(pixels, image.Width, srcX, srcY, frameWidth, cutHeight)) {
                    rectList[idx].w = frameWidth + Padding * 2;
                    rectList[idx].h = cutHeight + Padding * 2;
                }
            }
        }

        var layerOf = PackRects(contextPtr, layers, rectList, sheet.Lookup);

        for (var i = 0; i < len; i++) {
            var rect = rectList[i];
            if (rect.w == 0 || rect.h == 0) {
                continue;
            }

            var layer = layers.Layers[layerOf[i]];
            var atlasX = rect.x + Padding;
            var atlasY = rect.y + Padding;
            var recW = rect.w - Padding * 2;
            var recH = rect.h - Padding * 2;
            var count = recW * recH;

            var frameIdx = i % framesPerRow;
            var rowIdx = i / framesPerRow;
            var imgX = frameIdx * cutWidth;
            var imgY = rowIdx * cutHeight;

            for (var p = 0; p < count; p++) {
                var px = p % recW;
                var py = p / recW;
                var imgIdx = ((imgY + py) * image.Width + imgX + px) * 4;
                var atlasIdx = ((atlasY + py) * AtlasWidth + atlasX + px) * 4;
                pixels.Slice(imgIdx, 4).CopyTo(layer.AsSpan(atlasIdx));
            }

            AddDominantColor(atlas, AtlasData.FromRaw(rect.x, rect.y, rect.w, rect.h, layerOf[i]), layer, atlasX, atlasY, recW, recH);
        }

        var data = new AnimationAtlasData[rowsPerSheet / group];
        for (var i = 0; i < rectList.Length;) {
            var animData = new AnimationAtlasData();
            var idx = i / framesPerRow / group;
            for (var g = 0; g < group; g++) {
                var frames = new AtlasData[framesPerRow];

                for (var j = 0; j < framesPerRow; j++) {
                    var rect = rectList[i];
                    frames[j] = AtlasData.FromRaw(rect.x, rect.y, rect.w, rect.h, layerOf[i]);
                    if (j == 2 && (rect.w == 0 || rect.h == 0)) {
                        frames[j] = frames[0];
                    }
                    i++;
                }

                if (sheet.Grouping == Grouping.Single) {
                    animData.FaceRight = frames;
                    animData.FaceDown = frames;
                    animData.FaceUp = frames;
                    continue;
                }

                switch (g) {
                    case 0:
                        animData.FaceRight = frames;
                        break;
                    case 1:
                        animData.FaceDown = frames;
                        break;
                    case 2:
                        animData.FaceUp = frames;
                        break;
                }
            }

            data[idx] = animData;
        }

        atlas.AtlasMapAnimation[sheet.Lookup] = data;
    }
}