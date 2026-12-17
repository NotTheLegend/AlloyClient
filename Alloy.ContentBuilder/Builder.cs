using System.Diagnostics;
using System.Xml.Linq;
using Alloy.Common;
using Alloy.ContentBuilder.Builders;

namespace Alloy.ContentBuilder;

public static class Builder {

    public static bool Verbose;

    public static void Run() {
        var timer = Stopwatch.StartNew();
        Console.WriteLine("===== Content Builder Starting =====\n");
        
        
        var content = Path.Combine(ContentPaths.Content, "Content.xml");

        if (!File.Exists(content)) {
            throw new Exception($"Missing file 'Content.xml' at {ContentPaths.Content}");
        }
        
        ParseBuilder(content);
        
        Console.WriteLine($"\n===== Content Builder Finished in {timer.Elapsed} =====");
    }

    private static void ParseBuilder(string content) {
        var data = File.ReadAllText(content);
        var fullXml = XElement.Parse(data);
        Verbose = fullXml.GetAttribute<bool>("Verbose");
        var builders = fullXml.Elements("Builder");

        foreach (var build in builders) {
            var t = build.GetAttribute<string>("type");
            Enum.TryParse(t, out Type type);

            if (type == Type.Error) {
                Console.WriteLine($"Unsupported builder '{type}' from '{t}'");
                continue;
            }

            foreach (var loc in build.Elements()) {
                switch (loc.Name.LocalName) {
                    case "File":
                        RunBuilder(type, new FileSettings(Path.Combine(ContentPaths.Content, loc.Value)));
                        break;
                    case "Folder":
                        var ext = loc.GetAttribute("ext", "*.*");
                        RunBuilder(type, new FolderSettings(Path.Combine(ContentPaths.Content, loc.Value), ext));
                        break;
                    default:
                        Console.WriteLine($"Unknown location type of '{loc.Name.LocalName}'. Must be 'File' or 'Folder' ");
                        break;
                }
            }
        }
    }

    private static void RunBuilder(Type type, FileSettings settings) {
        switch (type) {
            case Type.Copy:
                CopyBuilder.Process(settings);
                break;
            case Type.Font:
                FontBuilder.Process(settings);
                break;
            case Type.Fbx:
                FbxBuilder.Process(settings);
                break;
            case Type.Atlas:
                AtlasBuilder.Process(settings);
                break;
            default:
                Console.WriteLine($"Unsupported builder setting: 'File' for {type}");
                break;
        }
    }

    private static void RunBuilder(Type type, FolderSettings settings) {
        switch (type) {
            case Type.Copy:
                CopyBuilder.Process(settings);
                break;
            case Type.Fbx:
                FbxBuilder.Process(settings);
                break;
            default:
                Console.WriteLine($"Unsupported builder setting: 'Folder' for {type}");
                break;
        }
    }

    // mirrors the built content into the client's output
    public static void Copy(string from, string to) {
        var files = Directory.GetFiles(from, "*.*", SearchOption.AllDirectories);

        foreach (var file in files) {
            var newPath = file.Replace(from, to);
            Directory.CreateDirectory(Path.GetDirectoryName(newPath)!);
            File.Copy(file, newPath, true);
        }

        // mirror deletes too, so removed content doesn't linger in the client's folder
        foreach (var file in Directory.GetFiles(to, "*", SearchOption.AllDirectories)) {
            if (!File.Exists(file.Replace(to, from))) {
                File.Delete(file);
            }
        }
    }
}