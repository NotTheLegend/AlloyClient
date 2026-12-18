using System.Collections.ObjectModel;
using System.Reflection;
using System.Security.Cryptography;
using Alloy.Common;
using Alloy.Content;

namespace Alloy.ContentBuilder;

// Tracks content hashes between builds, a file is only rebuilt if it or the builder changed or its output is missing
public static class ContentState {

    private const string FileName = "content.hash";
    private const string AssemblyKey = "Alloy.ContentBuilder";

    private static readonly Assembly[] BuilderAssemblies = [
        typeof(ContentState).Assembly, // Alloy.ContentBuilder
        typeof(SpriteAtlasData).Assembly, // Alloy.Content
        typeof(Color).Assembly // Alloy.Common
    ];
    
    private static ReadOnlyDictionary<string, string> _oldHashes = new(new Dictionary<string, string>());

    private static readonly Dictionary<string, string> CurrentHashes = [];

    private static readonly HashSet<string> CurrentContent = [];

    private static FileStream _hashFileStream;

    public static void Init() {
        Directory.CreateDirectory(ContentPaths.Bin);
        
        _hashFileStream = OpenHashFile(Path.Combine(ContentPaths.Bin, FileName));
        
        var currentBuilderHash = GetBuilderHash();
        CurrentHashes[AssemblyKey] = currentBuilderHash;
        
        using var reader = new StreamReader(_hashFileStream, leaveOpen: true);
        var hashes = reader.ReadToEnd()
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split(';'))
            .Where(kvp => kvp.Length == 2)
            .DistinctBy(kvp => kvp[0])
            .ToDictionary(kvp => kvp[0], kvp => kvp[1]);

        if (!hashes.TryGetValue(AssemblyKey, out var oldBuilderHash) || oldBuilderHash != currentBuilderHash) {
            hashes.Clear();
        }

        _oldHashes = new ReadOnlyDictionary<string, string>(hashes);
    }

    private static FileStream OpenHashFile(string path) {
        try {
            return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        } catch (IOException e) {
            throw new IOException($"Can't open '{path}', is another content build running?", e);
        }
    }
    
    public static void SaveHashes() {
        _hashFileStream.SetLength(0);

        using (var writer = new StreamWriter(_hashFileStream)) {
            foreach (var (key, hash) in CurrentHashes) {
                writer.WriteLine($"{key};{hash}");
            }
        }

        _hashFileStream = null;
    }
    
    // true if the files changed, are new, or the outputs is missing
    public static void NeedsBuild(string filePath, string outputPath, ref bool needsBuild) => needsBuild |= NeedsBuild(filePath, outputPath);

    // true if the file changed, is new, or its output is missing
    public static bool NeedsBuild(string filePath, string outputPath) {
        CurrentContent.Add(Path.GetFullPath(outputPath));
        
        var name = ContentPaths.ToKey(filePath);
        
        if (name == AssemblyKey || name.Contains(';')) { // has invalid name, skip hash
            Console.WriteLine($"Warning: '{name}' can't be cached (named '{AssemblyKey}' or has a ';'), it will rebuild every time");
            return true;
        }

        if (!File.Exists(filePath)) {
            Console.WriteLine($"Warning: '{name}' is missing, it will be retried next build");
            return true;
        }
        
        var data = File.ReadAllBytes(filePath);
        var md5 = MD5.HashData(data);
        var hash = Convert.ToBase64String(md5);

        CurrentHashes[name] = hash;

        return !_oldHashes.TryGetValue(name, out var oldHash) || oldHash != hash || !File.Exists(outputPath);
    }
    
    public static void RemoveStaleOutputs(string outputFolder) {
        if (!Directory.Exists(outputFolder)) {
            return;
        }

        foreach (var file in Directory.GetFiles(outputFolder, "*", SearchOption.AllDirectories)) {
            if (CurrentContent.Contains(Path.GetFullPath(file))) {
                continue;
            }

            File.Delete(file);
            Console.WriteLine($"Removed old output: {Path.GetFileName(file)}");
        }
    }
    
    public static void Invalidate(string filePath) => CurrentHashes.Remove(ContentPaths.ToKey(filePath));

    private static string GetBuilderHash() {
        using var md5 = IncrementalHash.CreateHash(HashAlgorithmName.MD5);
        foreach (var assembly in BuilderAssemblies) {
            md5.AppendData(File.ReadAllBytes(assembly.Location));
        }

        return Convert.ToBase64String(md5.GetHashAndReset());
    }
}