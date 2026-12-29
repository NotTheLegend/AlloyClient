using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Display;
using AlloyClient.Ui.Components.Tooltips;

namespace AlloyClient.Game.Components.Hud;

public class CharacterBars : Sprite {

    private const uint BoostColor = 0x90DC1B;
    private const int BoostPulses = 3;

    public int height = 20;
    public int offset = 8;

    private readonly StatusBar _expBar;
    private readonly StatusBar _fameBar;
    private readonly StatusBar _hpBar;
    private readonly StatusBar _mpBar;

    private readonly SimpleText _xpBoostText;
    private BoostTooltip _xpBoostTooltip;
    private int _xpBoostTime;

    private int _lastPlayerLevel = -1;

    public CharacterBars() {
        _expBar = new StatusBar(210, height, 5931045, 5526612, 0xFFFFFF, "Lvl X");
        _fameBar = new StatusBar(210, height, 14835456, 5526612, 0xFFFFFF, "Fame");
        _hpBar = new StatusBar(210, height, 14693428, 5526612, 0xFFFFFF, "HP");
        _mpBar = new StatusBar(210, height, 6325472, 5526612, 0xFFFFFF, "MP");
        _xpBoostText = _expBar.AddChild(new SimpleText(new TextConfig {
            Text = "x2", FontSize = 16, FontType = FontType.Bold, X = 206, Y = height / 2, Color = Color.RGB(BoostColor), GlowStyle = new GlowStyle(Color.Black, 1), Anchor = UiAnchor.MiddleRight
        }));
        _xpBoostText.Visible = false;
        _expBar.AddEventListener(MouseEvent.MouseOver, ShowBoostTooltip);
        _expBar.AddEventListener(MouseEvent.MouseOut, HideBoostTooltip);
        AddEventListener(Event.RemovedFromStage, HideBoostTooltip);
        _fameBar.Visible = false;
        AddChild(_hpBar);
        AddChild(_mpBar);
        AddChild(_fameBar);
        AddChild(_expBar);
        SetPositions();
    }

    private void SetPositions() {
        _fameBar.Y = height  * 0 + offset * 0; 
        _expBar.Y = height  * 0 + offset * 0; 
        _hpBar.Y = height * 1 + offset * 1; 
        _mpBar.Y = height * 2 + offset * 2;
    }

    public void Update() {
        var player = Map.LocalPlayer;
        var classStats = player.Properties.PlayerProperties;

        _fameBar.Visible = player.Level >= Const.MaxLevel;
        _expBar.Visible = !_fameBar.Visible;

        if (_expBar.Visible) {
            if (player.Level != _lastPlayerLevel) {
                _lastPlayerLevel = player.Level;
                _expBar.UpdateLabel($"Lvl {player.Level}");
            }
            
            _expBar.Update(player.Experience, player.NextLevelExp);
        }

        UpdateXpBoost(_expBar.Visible ? player.XpBoostTime : 0);

        if(_fameBar.Visible) {
            _fameBar.Update(player.CurrentFame, player.FameGoal);
        }

        _hpBar.Update(player.Hp, player.MaxHp, player.MaxHpBoost, classStats.MaxHp, player.Level);
        _mpBar.Update(player.Mp, player.MaxMp, player.MaxMpBoost, classStats.MaxMp, player.Level);
    }

    private void UpdateXpBoost(int time) {
        if (time == _xpBoostTime) {
            return;
        }

        if (_xpBoostTime == 0) {
            _expBar.Pulse(BoostColor, BoostPulses);
        }

        _xpBoostTime = time;
        _xpBoostText.Visible = time != 0;
        if (time > 0) {
            _xpBoostTooltip?.Update(time);
        } else {
            HideBoostTooltip();
        }
    }

    // There's no time to show when it's permanent
    private void ShowBoostTooltip() {
        HideBoostTooltip();
        if (_xpBoostTime <= 0) {
            return;
        }

        _xpBoostTooltip = new BoostTooltip("XP Boost", "Twice as much XP");
        _xpBoostTooltip.Update(_xpBoostTime);
        TooltipManager.AddTooltip(_xpBoostTooltip);
    }

    private void HideBoostTooltip() {
        if (_xpBoostTooltip == null) {
            return;
        }

        TooltipManager.RemoveTooltip(_xpBoostTooltip);
        _xpBoostTooltip = null;
    }
}