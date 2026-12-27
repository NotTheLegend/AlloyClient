using Alloy.UiLib.Core;
using Alloy.UiLib.Data;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Components.Buttons;

public struct MusicButtonConfig {
    
    public int X = 0;
    public int Y = 0;
    public int Width = 0;
    public int Height = 0;
    public float Alpha = 1.0f;
    public UiAnchor Anchor = UiAnchor.None;
    
    public MusicButtonConfig() { }
}

public class MusicButton : IconButton {

    private static readonly TextureInfo MusicOn = TextureHelper.FromGameAtlas("lofiInterfaceBig", 3, 3);
    private static readonly TextureInfo MusicOff = TextureHelper.FromGameAtlas("lofiInterfaceBig", 4, 3);

    private bool _isOn;

    public MusicButton(MusicButtonConfig config) : base(new IconButtonConfig { Texture = MusicOff, Width = config.Width, Height = config.Height, Alpha = config.Alpha, Anchor = config.Anchor, GameObjectShade = false, Tooltip = "Turn the music on or off" }) {
        X = config.X;
        Y = config.Y;
        Refresh();
        AddEventListener(Event.AddedToStage, () => AddEventListener(Event.EnterFrame, Refresh)); // it can be changed in the options too
        AddEventListener(Event.RemovedFromStage, () => RemoveEventListener(Event.EnterFrame, Refresh));
    }

    private void Refresh() {
        if (_isOn == Settings.PlayMusic) {
            return;
        }

        _isOn = Settings.PlayMusic;
        ChangeTexture(_isOn ? MusicOn : MusicOff);
    }

    protected override void OnLeftClick() {
        Settings.PlayMusic.Set(!Settings.PlayMusic);
        Audio.MusicChannel.SetVolume(Settings.GetMusicVolume());
    }
}