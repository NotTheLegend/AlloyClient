using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Assets.Libraries;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Screens.Components;

public sealed class ClassSprite : ObjectRect {

    private const int WalkFrameTime = 250;

    private AtlasData[] _frames;

    public ClassSprite(ushort type, int x, int y, int size) : base(new ObjectRectConfig { X = x, Y = y, Width = size, Height = size }) {
        SetType(type);
        AddEventListener(Event.RemovedFromStage, Stand);
    }

    public void SetType(ushort type) {
        _frames = ObjectLibrary.TypeToTextureData[type].AnimatedTextures.FaceDown;
        SetFrame(0);
    }

    public void Walk() => AddEventListener(Event.EnterFrame, UpdateFrame);

    public void Stand() {
        RemoveEventListener(Event.EnterFrame, UpdateFrame);
        SetFrame(0);
    }

    private void UpdateFrame() => SetFrame(1 + (int)(Stage.GameTime.TotalMs / WalkFrameTime) % 2);

    private void SetFrame(int frame) => SetTexture(TextureHelper.Create(_frames[frame], TextureType.GameAtlas));
}