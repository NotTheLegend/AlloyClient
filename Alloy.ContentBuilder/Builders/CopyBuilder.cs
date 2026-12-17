namespace Alloy.ContentBuilder.Builders;

public static class CopyBuilder {

    public static void Process(FolderSettings settings) {
        var files = Directory.GetFiles(settings.Folder, settings.Ext, SearchOption.AllDirectories);

        var count = 0;

        if (Builder.Verbose) {
            Console.WriteLine();
        }

        foreach (var file in files) {
            var name = Path.GetFileName(file);

            if (!ContentState.NeedsBuild(file, ContentPaths.ToOutput(file))) {
                if (Builder.Verbose) Console.WriteLine($"Skipping file: {name}");
                continue;
            }

            if (Builder.Verbose) {
                Console.WriteLine($"Copying file: {name}");
            }

            Write(file);
            
            count++;
        }
        
        Console.WriteLine($"Updated {count}/{files.Length} from {settings.Folder}");
    }
    
    public static void Process(FileSettings settings) {
        var name = Path.GetFileName(settings.File);
        var file = settings.File;
        
        if (!ContentState.NeedsBuild(settings.File, ContentPaths.ToOutput(file))) {
            Console.WriteLine($"Skipping file: {name}");
            return;
        }
        
        Write(file);

        Console.WriteLine($"Copying file: {name}");
    }

    private static void Write(string file) {
        var newPath = ContentPaths.ToOutput(file);

        Directory.CreateDirectory(Path.GetDirectoryName(newPath)!);
        
        File.Copy(file, newPath, true);
    }
    
}