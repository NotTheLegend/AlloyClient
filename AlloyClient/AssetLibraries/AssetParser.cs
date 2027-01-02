using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Xml.Linq;
using AlloyClient.AssetLibraries;
using AlloyClient.AssetLibraries.Properties;
using AlloyClient.Logging;
using Microsoft.Extensions.Logging;

namespace AlloyClient.Assets;

public static class AssetParser {

    private static readonly ILogger Logger = ILogger.CreateLogger(nameof(AssetParser));
    
    public static async Task LoadAssetsAsync() {
        using var _ = TimedScope.EnterScope(Logger, "Loaded assets in {0}");
        await Task.Run(ParseXmls);
    }

    // Grounds and objects can be in any of the files, the server reads them all too
    private static void ParseXmls() {
        var xmlFiles = Directory.GetFiles("Content/Xmls", "*.xml");
        Parallel.ForEach(xmlFiles, xmlFile => {
            var root = XElement.Parse(File.ReadAllText(xmlFile));
            Parallel.ForEach(root.Elements("Ground"), ParseGround);

            foreach (var region in root.Elements("Region")) {
                var props = new RegionProperties(region);
                lock (RegionLibrary.TypeToRegion)
                    RegionLibrary.TypeToRegion.TryAdd(props.Type, props);
            }

            foreach (var set in root.Elements("EquipmentSet")) {
                lock (EquipmentSetLibrary.Sets)
                    EquipmentSetLibrary.Sets.Add(new EquipmentSetProperties(set));
            }

            var objectContainer = root.Elements("Object");
            Parallel.ForEach(objectContainer, gameObject => {
                var props = new ObjectProperties(gameObject);
                lock (ObjectLibrary.TypeToObjectProps)
                    ObjectLibrary.TypeToObjectProps.TryAdd(props.ObjectType, props);
                
                lock (ObjectLibrary.TypeToTextureData)
                    ObjectLibrary.TypeToTextureData.TryAdd(props.ObjectType, new TextureData(gameObject));
                
                lock (ObjectLibrary.IdToObjectType)
                    ObjectLibrary.IdToObjectType.TryAdd(props.ObjectId, props.ObjectType);

                if (props.Group == "Hexable") {
                    lock (ObjectLibrary.HexableTypes)
                        ObjectLibrary.HexableTypes.Add(props.ObjectType);
                }

                if (props.Class == "Player") {
                    lock (ObjectLibrary.TypeToClassProps)
                        ObjectLibrary.TypeToClassProps.TryAdd(props.ObjectType, props.PlayerProperties);
                }

                if (props.Skin) {
                    lock (ObjectLibrary.TypeToSkins)
                        ObjectLibrary.TypeToSkins.Add(new Tuple<ushort, ushort>(props.PlayerClassType, props.ObjectType));
                }

                if (gameObject.HasElement("Item")) {
                    lock (ObjectLibrary.TypeToItem) {

                        if (props.Class == "Dye") {
                            var dye = new DyeProperties(props.ObjectType, gameObject);
                            ItemLibrary.TypeToDye.TryAdd(props.ObjectType, dye);
                            ItemLibrary.IdToDyeTexture.TryAdd(dye.TextureId, dye);
                        }
                        
                        ObjectLibrary.TypeToItem.TryAdd(props.ObjectType, new ItemDesc(props.ObjectType, gameObject));
                        
                        
                        
                    }
                }
            });
        });
    }

    private static void ParseGround(XElement ground) {
        var props = new GroundProperties(ground);
        lock (GroundLibrary.TypeToGroundProps)
            GroundLibrary.TypeToGroundProps.TryAdd(props.ObjectType, props);

        lock (GroundLibrary.TypeToTextureData)
            GroundLibrary.TypeToTextureData.TryAdd(props.ObjectType, new TextureData(ground));

        lock (GroundLibrary.IdToTileType)
            GroundLibrary.IdToTileType.TryAdd(props.ObjectId, props.ObjectType);
    }
}

public sealed class TextureData {
    private static readonly ILogger Logger = ILogger.CreateLogger(nameof(TextureData));

    public bool HasAnimationData = false;
    public bool HasMaskData = false;
    
    public AtlasData Texture;
    public AtlasData Mask; // Where the color of dyes and cloths goes
    public TextureData TopTexture;
    public AnimationAtlasData AnimatedTextures;
    public AnimationAtlasData MaskTextures;
    public TextureData[] RandomTextures;
    public Dictionary<int, TextureData> AltTextures;
    public AnimationProperties[] FrameAnimations; // null when it has none
    public readonly EffectProperties Effect; // same
    public AtlasData? EditorTexture;
    public Color DominantColor = Color.Transparent;

    public TextureData EdgeTexture;
    public TextureData CornerTexture;
    public TextureData InnerCornerTexture;

    public TextureData(XElement xml) {
        if (xml.GetElement("Texture", out var elem)) {
            Texture = Main.Atlas.GetAtlasData(elem.GetValue<string>("File"), (int) elem.GetValue<uint>("Index"));
            DominantColor = Main.Atlas.GetDominantColor(Texture);
        }

        if (xml.GetElement("Mask", out elem)) {
            Mask = Main.Atlas.GetAtlasData(elem.GetValue<string>("File"), (int) elem.GetValue<uint>("Index"));
        }

        if (xml.GetElement("Top", out elem)) {
            TopTexture = new TextureData(elem);
        }

        if (xml.GetElement("AnimatedTexture", out elem)) {
            var (file, index) = (elem.GetValue<string>("File"), elem.GetValue<int>("Index"));
            AnimatedTextures = Main.Atlas.GetAnimationAtlasData(file, index);
            HasAnimationData = true;

            if (AnimatedTextures.FaceRight is { Length: > 0 } frames) {
                DominantColor = Main.Atlas.GetDominantColor(frames[0]);
            }

            if (Main.Atlas.HasAnimationAtlasData($"{file}Mask")) {
                MaskTextures = Main.Atlas.GetAnimationAtlasData($"{file}Mask", index);
                HasMaskData = true;
            }
            
        }

        if (xml.GetElements("RandomTexture", out var elems)) {
            RandomTextures = new TextureData[elems.Length];
            for (var i = 0; i < elems.Length; i++) {
                RandomTextures[i] = new TextureData(elems[i]);
            }

            if (DominantColor == Color.Transparent) {
                DominantColor = RandomTextures[0].DominantColor;
            }
        }

        if (xml.GetElements("AltTexture", out elems)) {
            AltTextures = [];
            foreach (var e in elems) {
                var id = e.GetAttribute("id", 0);
                if (AltTextures.ContainsKey(id)) {
                    Logger.Log(LogLevel.Warning, $"[Dupe AltTextureId] object: {xml.GetAttribute("id", "")} has dupe id: {id}");
                }

                AltTextures[id] = new TextureData(e);
            }
        }

        if (xml.GetElements("Animation", out elems)) {
            FrameAnimations = Array.ConvertAll(elems, e => new AnimationProperties(e));
        }

        if (xml.GetElement("Effect", out elem)) {
            Effect = new EffectProperties(elem);
        }

        if (xml.GetElement("EditorTexture", out elem)) {
            EditorTexture = Main.Atlas.GetAtlasData(elem.GetValue<string>("File"), elem.GetValue<int>("Index"));
        }

        if (xml.GetElement("Edge", out elem)) {
            EdgeTexture = new TextureData(elem);
        }
        
        if (xml.GetElement("Corner", out elem)) {
            CornerTexture = new TextureData(elem);
        }
        
        if (xml.GetElement("InnerCorner", out elem)) {
            InnerCornerTexture = new TextureData(elem);
        }
    }

    public AtlasData GetTexture(out Color color, bool random = false, int id = 0) {
        if (RandomTextures == null) {
            color = DominantColor;
            return Texture;
        }

        if (random) {
            id = Random.Shared.Next(0, RandomTextures.Length);
        }

        return RandomTextures[id].GetTexture(out color, false, id);
    }

    public AtlasData GetTexture(bool random = false, int id = 0) {
        if (AnimatedTextures.FaceRight is { Length: > 0 } frames) {
            return frames[0];
        }

        if (RandomTextures == null) {
            return Texture;
        }

        if (random) {
            id = Random.Shared.Next(0, RandomTextures.Length);
        }

        return RandomTextures[id].GetTexture(false, id);
    }

    public AtlasData GetTopTexture() {
        if (TopTexture == null) {
            return new AtlasData();
        }

        return TopTexture.GetTexture();
    }

    public bool GetAltTexture(int id, out TextureData data) {
        if (AltTextures == null || !AltTextures.ContainsKey(id)) {
            Logger.Log(LogLevel.Warning, $"[Missing AltTextureId] object: {id}");
            data = null;
            return false;
        }

        AltTextures.TryGetValue(id, out data);
        return true;
    }
}