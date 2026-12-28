using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using AlloyClient.Assets.Libraries;

namespace AlloyClient.Ui.MapEditor;

public enum FilterState {
    Any,
    Required,
    Excluded
}

/// <summary> Something that objects can have </summary>
public sealed class FilterOption(string value, string text, int count = 0) {
    public readonly string Value = value;
    public readonly string Text = text;
    public int Count { get; internal set; } = count; // how many objects have it
    public FilterState State { get; internal set; }
}

/// <param name="property"> The one of the xml that has the options as its value. Null when each option is a property </param>
public sealed class FilterSection(string title, string property, IEnumerable<FilterOption> options) {

    public readonly string Title = title;
    public readonly FilterOption[] Options = options.OrderBy(option => option.Text, StringComparer.OrdinalIgnoreCase).ToArray();
    public bool IsOpen;

    private readonly List<FilterOption> _active = [];

    public int ActiveCount => _active.Count;

    public void SetState(FilterOption option, FilterState state) {
        option.State = state;
        _active.Remove(option);
        if (state != FilterState.Any) {
            _active.Add(option);
        }
    }

    public void Reset() {
        _active.ForEach(option => option.State = FilterState.Any);
        _active.Clear();
    }

    /// <summary> An object only has one value, so any of the required ones is enough. It can have many properties, so it needs all of them </summary>
    public bool Matches(XElement xml) {
        if (property == null) {
            return _active.All(option => ElementFilter.HasProperty(xml, option.Value) == (option.State == FilterState.Required));
        }

        var value = xml.Element(property)?.Value.Trim();
        var isRequired = false;
        foreach (var option in _active) {
            if (option.Value == value) {
                return option.State == FilterState.Required;
            }

            isRequired |= option.State == FilterState.Required;
        }

        return !isRequired;
    }
}

/// <summary> Which elements are in the list. Everything except the name is only for objects </summary>
public sealed class ElementFilter {

    private static readonly HashSet<string> HiddenClasses = ["Projectile", "Equipment", "Dye", "Skin", "PetSkin", "PetAbility", "PetBehavior"]; // they're never on a map

    private static readonly string[] ValueProperties = ["Class", "Terrain", "Model", "Group"];

    private readonly record struct ObjectInfo(XElement Xml, int Kinds, FilterOption Origin);

    public string Name = "";

    private readonly Dictionary<ushort, ObjectInfo> _objects = [];
    private readonly int[] _kindCounts = new int[ObjectKinds.All.Length];
    private int _kinds; // the selected ones, 0 for all of them

    // Empty until it's loaded

    /// <summary> Where the objects are from. These are only selected or not, and any of the selected ones is enough </summary>
    public FilterSection[] Origins { get; private set; } = [];

    /// <summary> What's in their xml </summary>
    public FilterSection[] Details { get; private set; } = [];

    public bool IsLoaded => Details.Length > 0;

    private bool HasOrigin => Array.Exists(Origins, section => section.ActiveCount > 0);

    public bool HasActiveOptions => _kinds != 0 || HasOrigin || Array.Exists(Details, section => section.ActiveCount > 0);

    #region Options

    public bool IsKindSelected(int kind) => (_kinds & 1 << kind) != 0;

    /// <summary> How many there are in the selected origins </summary>
    public int GetKindCount(int kind) => _kindCounts[kind];

    public void ToggleKind(int kind) {
        _kinds ^= 1 << kind;
        UpdateCounts();
    }

    /// <summary> Goes to the next state of an option </summary>
    public void Toggle(FilterSection section, FilterOption option) {
        section.SetState(option, option.State switch {
            FilterState.Any => FilterState.Required,
            FilterState.Required when Details.Contains(section) => FilterState.Excluded,
            _ => FilterState.Any
        });
        UpdateCounts();
    }

    public void Reset() {
        _kinds = 0;
        foreach (var section in Origins.Concat(Details)) {
            section.Reset();
        }

        UpdateCounts();
    }

    /// <summary> The kinds only count what's from the selected origins, and the other way around. So it's always known what a click would show </summary>
    private void UpdateCounts() {
        Array.Clear(_kindCounts);
        foreach (var option in Origins.SelectMany(section => section.Options)) {
            option.Count = 0;
        }

        var hasOrigin = HasOrigin;
        foreach (var info in _objects.Values) {
            if (_kinds == 0 || (info.Kinds & _kinds) != 0) {
                info.Origin.Count++;
            }

            if (hasOrigin && info.Origin.State != FilterState.Required) {
                continue;
            }

            for (var kind = 0; kind < _kindCounts.Length; kind++) {
                _kindCounts[kind] += info.Kinds >> kind & 1;
            }
        }
    }

    #endregion

    #region Loading

    /// <summary> Finds everything that the objects have. The library has to be loaded </summary>
    public void Load() {
        LoadObjects();
        LoadDetails();
        UpdateCounts();
    }

    private void LoadObjects() {
        var origins = new Dictionary<(OriginGroup Group, string Name), FilterOption>();
        foreach (var element in ElementTextures.GetAll(DrawType.Objects)) {
            if (!CanBeOnMap(element) || EditorLibrary.GetXml(DrawType.Objects, element) is not { } xml) {
                continue;
            }

            var key = ObjectKinds.GetOrigin(EditorLibrary.GetFile(DrawType.Objects, element));
            if (!origins.TryGetValue(key, out var origin)) {
                origin = origins[key] = new FilterOption(key.Name, key.Name);
            }

            _objects[element] = new ObjectInfo(xml, ObjectKinds.GetKinds(xml), origin);
        }

        Origins = [CreateSection("Realm", OriginGroup.Realm, true), CreateSection("Dungeons", OriginGroup.Dungeon, true), CreateSection("Other", OriginGroup.Other, false)];
        return;

        FilterSection CreateSection(string title, OriginGroup group, bool isOpen) => new(title, null, origins.Where(pair => pair.Key.Group == group).Select(pair => pair.Value)) { IsOpen = isOpen };
    }

    private void LoadDetails() {
        var counts = new Dictionary<string, int>();
        var flags = new HashSet<string>(); // the ones that don't need a value
        foreach (var info in _objects.Values) {
            foreach (var name in info.Xml.Elements().Select(child => child.Name.LocalName).Distinct()) {
                if (ValueProperties.Contains(name) || !HasProperty(info.Xml, name)) {
                    continue;
                }

                counts[name] = counts.GetValueOrDefault(name) + 1;
                var property = info.Xml.Element(name)!;
                if (!property.HasElements && (string.IsNullOrWhiteSpace(property.Value) || bool.TryParse(property.Value, out _))) {
                    flags.Add(name);
                }
            }
        }

        var properties = counts.ToLookup(pair => flags.Contains(pair.Key), pair => new FilterOption(pair.Key, ObjectKinds.SplitWords(pair.Key, true), pair.Value));
        Details = [
            ..ValueProperties.Select(CreateValueSection),
            new FilterSection("Properties", null, properties[true]) { IsOpen = true }, // after the closed ones, so all of the titles can be seen
            new FilterSection("Has any value for", null, properties[false])
        ];
    }

    private FilterSection CreateValueSection(string property) => new(property, property, _objects.Values
        .Select(info => info.Xml.Element(property)?.Value.Trim())
        .Where(value => !string.IsNullOrEmpty(value))
        .GroupBy(value => value)
        .Select(group => new FilterOption(group.Key, group.Key, group.Count())));

    #endregion

    internal static bool HasProperty(XElement xml, string name) => xml.Element(name) is { } property && (!bool.TryParse(property.Value, out var value) || value);

    private static bool CanBeOnMap(ushort objectType) => !HiddenClasses.Contains(ObjectLibrary.TypeToObjectProps[objectType].Class);

    public bool Matches(DrawType type, ushort element) {
        if (type == DrawType.Objects && !CanBeOnMap(element)) {
            return false;
        }

        if (Name != "" && !ElementTextures.GetName(type, element).Contains(Name, StringComparison.OrdinalIgnoreCase)) {
            return false;
        }

        return type != DrawType.Objects || !HasActiveOptions || _objects.TryGetValue(element, out var info) && Matches(info);
    }

    private bool Matches(in ObjectInfo info) {
        if (_kinds != 0 && (info.Kinds & _kinds) == 0 || HasOrigin && info.Origin.State != FilterState.Required) {
            return false;
        }

        foreach (var section in Details) {
            if (!section.Matches(info.Xml)) {
                return false;
            }
        }

        return true;
    }
}
