using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AlloyClient.Logging;
using AlloyClient.Ui.MapEditor.Tools;
using Microsoft.Extensions.Logging;

namespace AlloyClient.Ui.MapEditor;

/// <summary> Everything the editor has open, and what can be done with it. Doesn't know how any of it looks </summary>
public sealed class Editor {

    public const int LongNotification = 2000;

    private const int ShortNotification = 1000;
    private const double AutosaveInterval = 30_000;

    private static readonly ILogger Logger = ILogger.CreateLogger(nameof(Editor));
    private static readonly string AutosaveDirectory = Path.Combine(AppContext.BaseDirectory, "autoSave");

    private sealed record PendingSave(Task Task, MapModel Map, string DoneMessage); // no message for autosaves

    public readonly List<MapModel> Maps = [];
    public MapModel Map { get; private set; } // null when nothing is open

    public readonly Brush Brush = new();
    public readonly SelectionDrag SelectionDrag = new();
    private readonly Clipboard _clipboard = new();

    private readonly Tool[] _tools;
    public Tool Tool { get; private set; }

    public Vector2i? HoveredTile; // always on the map
    public bool IsCtrlDown;

    public bool ShowGrid;
    public bool Autosave = true;
    public bool QualityTiles = true; // blends and edges
    public bool QualityObjects = true; // walls and models

    public event Action MapChanged; // to another one, or none
    public event Action ToolChanged;
    public event Action<string, int> Notified; // for how many ms
    public event Action<Vector2i> NameEditRequested;

    private readonly List<PendingSave> _saves = [];
    private double _nextAutosave;

    public Editor() {
        _tools = [
            new SelectTool(this), new PencilTool(this), new EraserTool(this), new PickerTool(this),
            new BucketTool(this), new LineTool(this), new ShapeTool(this), new EditTool(this)
        ];

        Tool = GetTool(ToolId.Select);
    }

    public Tool GetTool(ToolId id) => _tools[(int)id];

    public void SetTool(ToolId id) {
        if (Tool.Id != id) {
            Tool = GetTool(id);
            ToolChanged?.Invoke();
        }
    }

    public void Notify(string message, int duration = LongNotification) => Notified?.Invoke(message, duration);

    public void EditName(Vector2i tile) => NameEditRequested?.Invoke(tile);

    #region Maps

    public void Open(MapModel map) {
        Maps.Add(map);
        Show(map);
    }

    public void Show(MapModel map) {
        if (map != Map) {
            Map = map;
            HoveredTile = null;
            MapChanged?.Invoke();
        }
    }

    /// <summary> Doesn't ask whether it should be saved </summary>
    public void Close(MapModel map) {
        var index = Maps.IndexOf(map);
        Maps.RemoveAt(index);
        SelectionDrag.Forget(map);
        if (map == Map) {
            Show(Maps.Count == 0 ? null : Maps[Math.Min(index, Maps.Count - 1)]);
        }
    }

    public void Resize(int width, int height) {
        if (width == Map.Width && height == Map.Height) {
            return;
        }

        SelectionDrag.Forget(Map);
        Map.Resize(width, height);
        HoveredTile = null;
        MapChanged?.Invoke();
    }

    #endregion

    #region Files

    public void Load(string path) {
        var open = Maps.Find(map => map.Path == path);
        if (open != null) {
            Show(open);
            return;
        }

        try {
            var map = MapFile.Load(path, out var unknown);
            Open(map);
            if (unknown.Count > 0) {
                Logger.LogWarning("Unknown ids in {Path}: {Ids}", path, string.Join(", ", unknown));
                Notify($"Not on the map because they don't exist: {string.Join(", ", unknown.Take(3))}{(unknown.Count > 3 ? $" and {unknown.Count - 3} more" : "")}", LongNotification * 2);
            }
        } catch (Exception e) { // anything can be wrong with a file
            Logger.LogError(e, "Failed to load {Path}", path);
            Notify($"Couldn't load the map: {e.Message}", LongNotification * 2);
        }
    }

    /// <param name="path"> The extension says which format it's going to be </param>
    public void Save(MapModel map, string path) {
        var isJson = !path.EndsWith("." + MapFile.WMapExtension, StringComparison.OrdinalIgnoreCase);
        var format = isJson ? "JSON" : "WMap";
        Notify($"Serializing map to {format}...", int.MaxValue);
        Write(map, path, isJson, $"Map saved in {format} format!");
        map.IsUnsaved = false;
        map.Path = path;
        map.Name = Path.GetFileNameWithoutExtension(path);
    }

    private void Write(MapModel map, string path, bool isJson, string doneMessage) {
        var tiles = map.Tiles.Copy(); // big ones take a while, they're written on another thread
        var task = Task.Run(() => {
            var data = isJson ? MapFile.WriteJson(tiles) : MapFile.WriteWMap(tiles);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            File.WriteAllBytes(path, data);
        });

        _saves.Add(new PendingSave(task, map, doneMessage));
    }

    private void OnSaved(PendingSave save) {
        if (save.Task.IsFaulted) {
            var error = save.Task.Exception!.InnerException!;
            Logger.LogError(error, "Failed to save {Name}", save.Map.Name);
            Notify($"Couldn't save the map: {error.Message}", LongNotification * 2);
            save.Map.IsUnsaved = true;
        } else if (save.DoneMessage != null) {
            Notify(save.DoneMessage);
        }
    }

    public void Update(double time) {
        for (var i = _saves.Count - 1; i >= 0; i--) {
            if (_saves[i].Task.IsCompleted) {
                OnSaved(_saves[i]);
                _saves.RemoveAt(i);
            }
        }

        if (time < _nextAutosave) {
            return;
        }

        _nextAutosave = time + AutosaveInterval;
        if (Autosave) {
            AutosaveAll();
        }
    }

    /// <summary> For when the editor closes. Nothing is lost if it's still writing something </summary>
    public void FinishSaves() {
        if (Autosave) {
            AutosaveAll();
        }

        foreach (var save in _saves) {
            ((IAsyncResult)save.Task).AsyncWaitHandle.WaitOne(); // doesn't throw
        }

        Update(0);
    }

    private void AutosaveAll() {
        foreach (var map in Maps) {
            if (map.IsAutosavePending) {
                map.IsAutosavePending = false;
                Write(map, Path.Combine(AutosaveDirectory, $"{GetFileName(map.Name)}.{MapFile.WMapExtension}"), false, null);
            }
        }
    }

    public static string GetFileName(string name) => string.Join('_', name.Split(Path.GetInvalidFileNameChars()));

    #endregion

    #region Editing

    public void Undo() {
        if (Map?.History.Undo() == true) {
            Notify("Undone", ShortNotification);
        }
    }

    public void Redo() {
        if (Map?.History.Redo() == true) {
            Notify("Redone", ShortNotification);
        }
    }

    public void Copy() {
        if (Map != null && _clipboard.Copy(Map)) {
            Notify("Copy");
        }
    }

    public void Paste() {
        if (Map != null && HoveredTile is { } tile && _clipboard.Paste(Map, tile)) {
            Notify("Paste");
        }
    }

    public void EraseSelection() {
        if (Map != null) {
            EraserTool.EraseSelection(Map, Brush.DrawType);
        }
    }

    public void ClearSelection() {
        if (Map?.Selection is { } selection) {
            Map.History.Record(new Actions.MapSelectAction(selection, null));
            Map.Selection = null;
        }
    }

    public void SetName(Vector2i tile, string name) {
        var index = Map.GetIndex(tile);
        var edit = new Actions.MapEditAction();
        edit.Set(Map, index, Map[index] with { Config = ObjectConfig.WithName(Map[index].Config, name) });
        Map.History.Record(edit);
    }

    #endregion
}
