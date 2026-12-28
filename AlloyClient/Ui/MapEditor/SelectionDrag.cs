using AlloyClient.Ui.MapEditor.Actions;

namespace AlloyClient.Ui.MapEditor;

/// <summary> Moves the tiles that are selected. What they cover on their way comes back when they're moved again, as long as nothing else changed in the meantime </summary>
public sealed class SelectionDrag {

    private MapModel _map;
    private TileRect _area; // where the tiles are now
    private int[] _tiles; // the ids of them
    private int[] _covered; // what's under them

    private MapEditAction _edit; // everything that changed since the start
    private TileRect _start;
    private bool _isDragging;
    private MapAction _last; // what the previous drag recorded

    private void Start(MapModel map, TileRect area) {
        _isDragging = true;
        _start = area;
        _edit = new MapEditAction();

        if (_map == map && _last != null && _last == map.History.Last && _area == area) {
            return; // still the same tiles
        }

        _map = map;
        _area = area;
        _tiles = new int[area.Width * area.Height];
        _covered = new int[_tiles.Length];
        Read(_tiles);
        Array.Fill(_covered, TilePalette.EmptyId);
    }

    /// <summary> Stops at the borders of the map </summary>
    public void Move(MapModel map, Vector2i offset) {
        if (map.Selection is not { } selection) {
            return;
        }

        if (!_isDragging) {
            Start(map, selection);
        }

        offset.X = Math.Clamp(offset.X, -_area.X, map.Width - _area.Right);
        offset.Y = Math.Clamp(offset.Y, -_area.Y, map.Height - _area.Bottom);
        if (offset == Vector2i.Zero) {
            return;
        }

        Put(_covered);
        _area = _area.Move(offset);
        Read(_covered);
        Put(_tiles);
        map.Selection = _area;
    }

    private void Read(int[] ids) {
        for (var i = 0; i < ids.Length; i++) {
            ids[i] = _map.Tiles.GetId(_area.X + i % _area.Width, _area.Y + i / _area.Width);
        }
    }

    private void Put(int[] ids) {
        for (var i = 0; i < ids.Length; i++) {
            _edit.SetId(_map, _area.X + i % _area.Width, _area.Y + i / _area.Width, ids[i]);
        }
    }

    public void Stop() {
        if (!_isDragging) {
            return;
        }

        _isDragging = false;
        if (_area != _start) { // otherwise everything is back where it was
            _map.History.Record(_last = new MapActionSet(_edit, new MapSelectAction(_start, _area)));
        }

        _edit = null;
    }

    /// <summary> Doesn't keep anything of a map that was closed </summary>
    public void Forget(MapModel map) {
        if (_map == map) {
            _map = null;
            _tiles = _covered = null;
            _edit = null;
            _last = null;
            _isDragging = false;
        }
    }
}
