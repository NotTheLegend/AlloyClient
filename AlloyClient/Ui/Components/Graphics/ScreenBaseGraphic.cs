using Alloy.UiLib.Core;
using Alloy.UiLib.Data;
using Alloy.UiLib.Rendering;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Components.Graphics;

public sealed class ScreenGraphic : UiElement {
    
    private const int TexWidth = 1280;
    private const int TexHeight = 720;
    
    private readonly TextureInfo _texture;

    public ScreenGraphic(bool splash = false) {
        var info = TextureHelper.FromUiAtlas(splash ? "TitleScreen/TitleScreenGraphic" : "TitleScreen/TitleScreenBackground", 0, false);
        _texture = info;
        TextureId = info.TextureType;
        FillData(TexWidth, TexHeight);
    }

    protected override void OnResize(ResizeEvent args) {
        var x = (float)args.Width / TexWidth;
        var y = (float)args.Height / TexHeight;

        var scale = MathF.Max(x, y);

        var w = (int)(TexWidth * scale);
        var h = (int)(TexHeight * scale);

        X = (w - Stage.StageWidth) / -2;
        Y = (h - Stage.StageHeight) / -2;
        
        FillData(w, h);
    }

   private void FillData(int width, int height) {
       var data = GetGraphicsBuffer(6);
       
       data[0].SetPositionUv(new Vector2(0, 0), _texture.TopLeft);
       data[1].SetPositionUv(new Vector2(width, 0), _texture.TopRight);
       data[2].SetPositionUv(new Vector2(width, height), _texture.BottomRight);
       data[3].SetPositionUv(new Vector2(0, 0), _texture.TopLeft);
       data[4].SetPositionUv(new Vector2(width, height), _texture.BottomRight);
       data[5].SetPositionUv(new Vector2(0, height), _texture.BottomLeft);
       
       SetGraphicsBuffer();
    }
}