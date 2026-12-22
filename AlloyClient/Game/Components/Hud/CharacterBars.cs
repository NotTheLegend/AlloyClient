using Alloy.UiLib.Core;

namespace AlloyClient.Game.Components.Hud;

public class CharacterBars : Sprite {

    public int height = 20;
    public int offset = 8;

    private readonly StatusBar _expBar;
    private readonly StatusBar _fameBar;
    private readonly StatusBar _hpBar;
    private readonly StatusBar _mpBar;

    private int _lastPlayerLevel = -1;

    public CharacterBars() {
        _expBar = new StatusBar(210, height, 5931045, 5526612, 0xFFFFFF, "Lvl X");
        _fameBar = new StatusBar(210, height, 14835456, 5526612, 0xFFFFFF, "Fame");
        _hpBar = new StatusBar(210, height, 14693428, 5526612, 0xFFFFFF, "HP");
        _mpBar = new StatusBar(210, height, 6325472, 5526612, 0xFFFFFF, "MP");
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

        if(_fameBar.Visible) {
            _fameBar.Update(player.CurrentFame, player.FameGoal);
        }

        _hpBar.Update(player.Hp, player.MaxHp, player.MaxHpBoost, classStats.MaxHp, player.Level);
        _mpBar.Update(player.Mp, player.MaxMp, player.MaxMpBoost, classStats.MaxMp, player.Level);
    }
}