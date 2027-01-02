using System.Globalization;
using Alloy.Engine.Graphics;
using Alloy.Engine.Graphics.Buffers;
using AlloyClient.Assets;
using AlloyClient.Game;
using AlloyClient.Rendering.VertexData;
using Alloy.Engine;
using Alloy.UiLib.Data;
using AlloyClient.AssetLibraries;

namespace AlloyClient.Rendering;

public static partial class Render {
    
    private const int BufferSize = 10000;
    private const int ShadowBufferSize = 4096;
    
    private static readonly (string, string)[] ShadowDefines = [("ShadowBuffer", $"{ShadowBufferSize}")];
    private static readonly (string, string)[] ObjectDefines = [
        ("SpritePaddingSize", (SpriteAtlasData.Padding * Camera.EntityScale / 8).ToString(CultureInfo.InvariantCulture))
    ];

    private static readonly EmbeddedShaders Shaders = EmbeddedShaders.Init<Main>();
    
    // Shaders
    private static Shader _shaderGround;
    private static Shader _shaderShadow;
    private static Shader _shaderModel;
    private static Shader _shaderConnected;
    private static Shader _shaderObject;
    private static Shader _shaderParticle;
    private static Shader _shaderScreen;
    private static Shader _shaderBackground;
    private static Shader _shaderOverlay;
    
    // Vertex Objects
    private static VertexArrayObject _defaultVao;
    private static VertexArrayObject _modelVao;
    private static VertexArrayObject _connectedVao;

    // Buffers
    private static IndexBuffer _modelIndexBuffer;
    private static VertexBuffer<VertexBase> _modelVertexBuffer;
    
    private static ShadowData[] _shadowData;
    private static UniformBuffer _shadowBuffer;
    
    private static VertexModel[] _modelData;
    private static VertexBuffer<VertexModel> _modelDataBuffer;
    
    private static VertexBuffer<VertexConnected> _connectedBuffer;
    private static int _connectedCount;
    
    private static EntityVertexData[] _entityData;
    private static StorageBuffer<EntityVertexData> _entityDataBuffer;
    
    public static void FirstTimeInit(Sampler atlas, Sampler fontAtlas, FontFamily font) {
        // Shaders
        _shaderGround = Shader.FromSource(Shaders["ground"]);
        _shaderGround.SetValue("GameTexture", atlas);

        _shaderShadow = Shader.FromSource(Shaders["shadow"], ShadowDefines);
        
        _shaderModel = Shader.FromSource(Shaders["model"]);
        _shaderModel.SetValue("GameTexture", atlas);
        
        _shaderConnected = Shader.FromSource(Shaders["connected"]);
        _shaderConnected.SetValue("GameTexture", atlas);
        
        _shaderObject = Shader.FromSource(Shaders["object"], ObjectDefines);
        _shaderObject.SetValue("GameTexture", atlas);
        
        _shaderObject.SetValue("PixelRange", font.PixelRange);
        _shaderObject.SetValue("EmSize", font.EmSize);
        var fontTextures = Main.FontAtlas.Textures;
        _shaderObject.SetValue("TextTextureSize", new Vector2(fontTextures.Width, fontTextures.Height));
        _shaderObject.SetValue("TextTexture", fontAtlas);

        _shaderParticle = Shader.FromSource(Shaders["particle"]);

        _shaderScreen = Shader.FromSource(Shaders["screen"]);
        _shaderBackground = Shader.FromSource(Shaders["background"]);

        _shaderOverlay = Shader.FromSource(Shaders["overlay"]);
        _shaderOverlay.SetValue("GameTexture", atlas);
        
        _defaultVao = new VertexArrayObject();
        
        _shadowData = new ShadowData[ShadowBufferSize];
        _shadowBuffer = new UniformBuffer(_shadowData.Length * sizeof(ShadowData));

        var indices = ModelLibrary.Indices;
        _modelIndexBuffer = new IndexBuffer(indices.Length);
        _modelIndexBuffer.SetData(indices);

        var vertices = ModelLibrary.Vertices;
        _modelVertexBuffer = new VertexBuffer<VertexBase>(VertexBase.VertexStride, vertices.Length);
        _modelVertexBuffer.SetData(vertices);

        _modelVao = new VertexArrayObject();
        
        _modelData = new VertexModel[BufferSize];
        _modelDataBuffer = new VertexBuffer<VertexModel>(VertexModel.VertexStride, BufferSize);
        _modelIndexBuffer.BindTo(_modelVao);
        _modelVertexBuffer.BindTo(_modelVao);
        _modelDataBuffer.BindTo(_modelVao, 1);
        
        _connectedVao = new VertexArrayObject();
        _connectedBuffer = new VertexBuffer<VertexConnected>(VertexConnected.VertexStride, BufferSize);
        _connectedBuffer.BindTo(_connectedVao);
        
        _entityData = new EntityVertexData[BufferSize];
        _entityDataBuffer = new StorageBuffer<EntityVertexData>(BufferSize);
        
        BuildParticleBuffers();
    }
    
    /// <param name="zoom"> What the camera was made with, null for the one from the settings </param>
    public static void SetShaderParams(GameTime gameTime, Camera camera, float? zoom = null) {
        _shaderGround.SetValue("FullMatrix", camera.Matrix);
        _shaderGround.SetValue("GameTime", (float)(gameTime.TotalMs / 1000.0f));
        _shaderGround.SetValue("WallShade", Settings.AmbientOcclusion ? 1f : 0f);
        
        _shaderShadow.SetValue("FullMatrix", camera.Matrix);
        _shaderShadow.SetValue("BillMatrix", camera.BillboardMatrix);
        
        _shaderModel.SetValue("FullMatrix", camera.Matrix);
        _shaderModel.SetValue("LightDirection", camera.LightDirection);
        
        _shaderConnected.SetValue("FullMatrix", camera.Matrix);
        _shaderConnected.SetValue("LightDirection", camera.LightDirection);
        
        _shaderObject.SetValue("FullMatrix", camera.Matrix);
        _shaderObject.SetValue("BillMatrix", camera.BillboardMatrix);
        _shaderObject.SetValue("LightDirection", camera.LightDirection);
        _shaderObject.SetValue("Zoom", zoom ?? Settings.CameraZoom);
        _shaderObject.SetValue("ScreenSize", (Vector2)Settings.ScreenSize);
        
        _shaderParticle.SetValue("FullMatrix", camera.Matrix);
        _shaderParticle.SetValue("BillMatrix", camera.BillboardMatrix);
    }
}