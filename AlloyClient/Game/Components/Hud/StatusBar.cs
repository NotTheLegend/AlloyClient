using AlloyClient.Ui;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Game.Components.Hud;

public class StatusBar : Sprite {
    private const double PulseTime = 400;

    private readonly int _width;
    private readonly int _height;

    private NineSliceRect _mainBar;
    private NineSliceRect _backgroundBar;
    private NineSliceRect _outlineBar;
    private SimpleText _label;
    private SimpleText _valueText;

    private readonly uint _color;
    private uint _pulseColor;
    private int _pulses;
    private double _pulseStart = -1; // not pulsing

    private bool _mouseOver;
    private BarState _state = new(-1, 0, 0, 0, 0, false);

    public StatusBar(int width, int height, uint color, uint backColor, uint outlineColor, string label) {
        _width = width;
        _height = height;
        _color = color;

        const int cutX = 4;
        const int cutY = 10;

        _backgroundBar = new NineSliceRect(new NineSliceConfig { SliceData = SliceLibrary.StatusBar, CutX = cutX, CutY = cutY, Width = _width, Height = _height });
        _backgroundBar.SetColor(Color.RGB(backColor));
        AddChild(_backgroundBar);

        _mainBar = new NineSliceRect(new NineSliceConfig { SliceData = SliceLibrary.StatusBar, CutX = cutX, CutY = cutY, Width = _width, Height = _height });
        _mainBar.SetColor(Color.RGB(color));
        AddChild(_mainBar);

        _label = new SimpleText(new TextConfig { Text = label, FontSize = 16, FontType = FontType.Bold, X = 4, Y = _height / 2, GlowStyle = new GlowStyle(Color.Black, 1), Anchor = UiAnchor.MiddleLeft });
        AddChild(_label);
        
        _valueText = new SimpleText(new TextConfig { Text = "", FontSize = 16, FontType = FontType.Bold, X = _width / 2, Y = _height / 2, GlowStyle = new GlowStyle(Color.Black, 1), Anchor = UiAnchor.Middle });
        AddChild(_valueText);

        MouseChildren = false;
        AddEventListener(MouseEvent.MouseOver, OnMouseOver);
        AddEventListener(MouseEvent.MouseOut, OnMouseOut);
    }
    
    public void Update(int val, int max, int boost = 0, int classMax = 0, int level = 0) {
        _valueText.Visible = _mouseOver || Settings.ToggleBarText;
        UpdatePulse();

        var state = new BarState(val, max, boost, classMax, level, Settings.ToggleLeftToMax);
        if (state == _state) {
            return;
        }

        _state = state;

        var text = $"{val}";
        var fill = 1f;

        if (max > 0) {
            val = Math.Clamp(val, 0, max);
            text = $"{val}/{max}";
            fill = val / (float)max;
        }

        var leftToMax = classMax - (max - boost);
        if (state.ShowLeftToMax && level >= Const.MaxLevel && leftToMax > 0) {
            text += $"|{Math.Ceiling(leftToMax / (float)Const.StatPotionGain)}";
        }

        _mainBar.Resize((int)(_width * fill), _height);
        _valueText.SetText(text + StatFormat.GetBoost(boost));
        _valueText.SetColor(StatFormat.GetColor(max, boost, classMax, 0xFFFFFF));
    }

    /// <summary> Changes between the color and white a few times, to point out that something is different </summary>
    public void Pulse(uint color, int times) {
        _pulseColor = color;
        _pulses = times;
        _pulseStart = Main.GetTime();
    }

    private void UpdatePulse() {
        if (_pulseStart < 0) {
            return;
        }

        var progress = (Main.GetTime() - _pulseStart) / PulseTime;
        if (progress >= _pulses) {
            _pulseStart = -1;
            _mainBar.SetColor(Color.RGB(_color));
            return;
        }

        _mainBar.SetColor(MixWithWhite(_pulseColor, (float)Math.Sin(progress % 1 * Math.PI)));
    }

    private static Color MixWithWhite(uint color, float amount) {
        return new Color(Mix((byte)(color >> 16)), Mix((byte)(color >> 8)), Mix((byte)color), byte.MaxValue);

        byte Mix(byte value) => (byte)(value + (byte.MaxValue - value) * amount);
    }

    public void UpdateLabel(string label) => _label.SetText(label);

    private void OnMouseOver() => _mouseOver = true;
    private void OnMouseOut() => _mouseOver = false;

    private record struct BarState(int Value, int Max, int Boost, int ClassMax, int Level, bool ShowLeftToMax);
}