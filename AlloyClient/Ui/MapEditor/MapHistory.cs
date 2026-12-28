using System.Collections.Generic;
using AlloyClient.Ui.MapEditor.Actions;

namespace AlloyClient.Ui.MapEditor;

/// <summary> What can be undone in a map, and what was </summary>
public sealed class MapHistory(MapModel map) {

    private const int MaxActions = 1000;
    private const int MaxTiles = 50_000_000; // in all of them, it's about 100 MB

    private readonly List<MapAction> _done = [];
    private readonly Stack<MapAction> _undone = [];
    private long _tiles;

    /// <summary> Null when there's nothing to undo </summary>
    public MapAction Last => _done.Count == 0 ? null : _done[^1];

    public void Record(MapAction action) {
        _undone.Clear();
        _done.Add(action);
        _tiles += action.Size;

        var remove = 0;
        while (_done.Count - remove > 1 && (_done.Count - remove > MaxActions || _tiles > MaxTiles)) {
            _tiles -= _done[remove++].Size;
        }

        _done.RemoveRange(0, remove);
    }

    /// <summary> Doesn't do anything when nothing changed </summary>
    public void Record(MapEditAction action) {
        if (action.Size > 0) {
            Record((MapAction)action);
        }
    }

    public bool Undo() {
        if (_done.Count == 0) {
            return false;
        }

        var action = _done[^1];
        _done.RemoveAt(_done.Count - 1);
        _tiles -= action.Size;
        action.Undo(map);
        _undone.Push(action);
        return true;
    }

    public bool Redo() {
        if (!_undone.TryPop(out var action)) {
            return false;
        }

        action.Redo(map);
        _done.Add(action);
        _tiles += action.Size;
        return true;
    }

    public void Clear() {
        _done.Clear();
        _undone.Clear();
        _tiles = 0;
    }
}
