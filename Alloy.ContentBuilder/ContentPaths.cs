namespace Alloy.ContentBuilder;

// Fixed paths for the whole run, set once at startup
public static class ContentPaths {

    public static string Content { get; private set; } // content source, <project>/Content
    public static string Bin { get; private set; } // <project>/Content/bin, holds the hash file
    public static string Output { get; private set; } // built content, <project>/Content/bin/Content
    public static string Client { get; private set; } // client build output, <target>/Content
    public static string Temp { get; private set; } // builder's own work files (msdf gen output, atlas pngs), <builder bin>/temp

    public static void Init(string project, string target, string folder) {
        Content = Path.Combine(project, folder);
        Bin = Path.Combine(Content, "bin");
        Output = Path.Combine(Bin, folder);
        Client = Path.Combine(target, folder);
        Temp = Path.Combine(AppContext.BaseDirectory, "temp");

        Directory.CreateDirectory(Temp);
    }

    // content file -> where it's built to
    public static string ToOutput(string file) => file.Replace(Content, Output);

    public static string ToOutput(string file, string ext) => Path.ChangeExtension(ToOutput(file), ext);

    // relative to the content folder with / separators, so the hash key is the same on every OS
    public static string ToKey(string file) => Path.GetRelativePath(Content, file).Replace('\\', '/');
}
