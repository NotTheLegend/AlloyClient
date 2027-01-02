using System.Diagnostics.CodeAnalysis;
using System.IO;
using AlloyClient.Assets;
using Alloy.Engine.Graphics;
using AlloyClient.Display;
using AlloyClient.Game.Components;
using AlloyClient.Rendering;
using AlloyClient.Ui;
using Alloy.UiLib;
using Alloy.UiLib.Data;
using Alloy.UiLib.Extra;
using Alloy.UiLib.Signals;
using Alloy.ContentReader;
using Alloy.Engine;
using Alloy.UiLib.Core;
using AlloyClient.AssetLibraries;
using AlloyClient.Game;
using AlloyClient.Logging;
using AlloyClient.Ui.MapEditor;
using AlloyClient.Ui.Screens;
using Microsoft.Extensions.Logging;
using OpenTK.Graphics.OpenGL;
using OpenTK.Platform;
using FontAtlas = Alloy.ContentReader.FontAtlas;

namespace AlloyClient;

public sealed class Main() : GameWindow(new Version(4, 6), ILogger.Factory) {

    public static readonly Signal OnQuit = new ();
    public static readonly Signal<ScreenType> OnScreenChange = new();
    public static readonly Signal OnFullscreenToggle = new();
    public static readonly Signal OnCursorChange = new();
    
    private static readonly ILogger Logger = ILogger.CreateLogger(nameof(Main));
    
    public static SpriteAtlas Atlas { get; private set; }
    public static SpriteAtlas UiAtlas { get; private set; }
    public static FontAtlas FontAtlas { get; private set; }
    
    // TODO: Would like to remove these two time
    public static double GetTime() => GameTime.TotalMs;
    
    public static GameTime GameTime { get; private set; }

    public static WindowHandle WindowHandle { get; private set; } // for dialogs of the system

    protected override void Initialize() {
        WindowHandle = Window;

        #region Set Initial Window State
        if (Settings.LastWindowMode.Value is WindowMode.Minimized or WindowMode.Hidden) {
            Settings.LastWindowMode.Set(WindowMode.Normal);
        }

        if (Settings.LastWindowMode == WindowMode.Normal) {
            FitWindowToDisplay();
        }
        
        Toolkit.Window.SetPosition(Window, new Vector2i(Settings.LastWindowPositionX, Settings.LastWindowPositionY));
        Toolkit.Window.SetSize(Window, new Vector2i(Settings.LastWindowWidth, Settings.LastWindowHeight));
        Toolkit.Window.SetMode(Window, Settings.LastWindowMode);
        Toolkit.Window.SetMinClientSize(Window, 800, 600); // <-- Must be set after window state is loaded from settings
        #endregion
        Toolkit.Window.SetTitle(Window, "RealmTk");
            
        // Initial GL state
        Toolkit.Window.GetClientSize(Window, out var size);
        GL.Viewport(0, 0, size.X, size.Y);
        GL.ClearColor(0f, 0f, 0f, 1.0f);
        GL.Disable(EnableCap.StencilTest);
        GL.CullFace(TriangleFace.Front);
        GL.Enable(EnableCap.Blend);
        GL.BlendFuncSeparate(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha, BlendingFactor.One, BlendingFactor.OneMinusSrcAlpha); // keeps the window opaque, on Wayland its alpha is what shows through
        GL.Disable(EnableCap.FramebufferSrgb);
        
        var settings = new UiSettings {
            DefaultScreen = new Vector2i(Settings.DefaultScreenWidth, Settings.DefaultScreenHeight),
            Screen = Settings.ScreenSize
        };
        
        // Initializers
        Audio.Init(ILogger.Factory, Path.CombineAlt(AppDomain.CurrentDomain.BaseDirectory, @"Content\Sound"));
        ContentLoader.Init(Path.CombineAlt(AppDomain.CurrentDomain.BaseDirectory, "Content"));
        UiRender.ConfigureAndLoad(ILogger.Factory, settings, out var stage);
        DisplayManager.Init(stage);
        
        // Audio Setup
        Audio.Start();
        Audio.SetMasterVolume(Settings.GetMasterVolume());
        Audio.MusicChannel.SetVolume(Settings.GetMusicVolume());
        Audio.SfxChannel.SetVolume(Settings.GetSfxVolume());
        Audio.WeaponChannel.SetVolume(Settings.GetWeaponVolume());
        
        // Signals
        OnQuit.Add(Exit);
        OnScreenChange.Add(SetGraphicOptions);
        OnFullscreenToggle.Add(ToggleFullscreen);
        OnCursorChange.Add(ApplyCursor);
    }
    
    private void FitWindowToDisplay() {
        Box2i displayArea;
        try {
            displayArea = Toolkit.Display.GetWorkArea(Toolkit.Window.GetDisplay(Window));
        } catch (PalException e) { // OpenTK can't find the monitor on some PCs, the game still works without it
            Logger.Log(LogLevel.Warning, $"Failed to get the size of the monitor: {e.Message}");
            return;
        }

        Settings.LastWindowWidth.Set(Math.Max(Math.Min(Settings.LastWindowWidth, displayArea.Width), 800));
        Settings.LastWindowHeight.Set(Math.Max(Math.Min(Settings.LastWindowHeight, displayArea.Height), 600));
        Settings.LastWindowPositionX.Set(Math.Min(Math.Max(Settings.LastWindowPositionX, displayArea.Min.X), displayArea.Max.X - Settings.LastWindowWidth));
        Settings.LastWindowPositionY.Set(Math.Min(Math.Max(Settings.LastWindowPositionY, displayArea.Min.Y), displayArea.Max.Y - Settings.LastWindowHeight));
    }

    [SuppressMessage("ReSharper.DPA", "DPA0003: Excessive memory allocations in LOH")]
    protected override void LoadContent() {
        // Load content/textures
        Atlas = ContentLoader.LoadAtlas("Game.atlas");
        UiAtlas = ContentLoader.LoadAtlas("Ui.atlas");
        FontAtlas = ContentLoader.LoadFontAtlas("Fonts.msdf");
        MinimapTexture.Init(out var mapTexture);
        var font = FontAtlas.GetFont("Myriad");
        
        // Set atlas loggers
        Atlas.RegisterLogger(ILogger.CreateLogger("GameAtlas"));
        UiAtlas.RegisterLogger(ILogger.CreateLogger("UiAtlas"));
        
        // Init content that depends on any atlas
        ModelLibrary.Load();
        SliceLibrary.Load();
        ConditionEffects.Init();
        CustomCursor.Load();
        ApplyCursor();
        
        // Set texture units
        var gameAtlasSampler = new Sampler(Atlas.Textures, TextureFilter.Nearest, 0);
        var uiAtlasSampler = new Sampler(UiAtlas.Textures, TextureFilter.Nearest, 1);
        var uiAtlasLinear = new Sampler(UiAtlas.Textures, TextureFilter.Linear, 2);
        var mapTextureSampler = new Sampler(mapTexture, 3);
        var fontSampler = new Sampler(FontAtlas.Textures, TextureFilter.Linear, 4);
        
        // Every family's glyphs are on the font atlas' texture (bound above), register the families the UI can use
        UiRender.RegisterFont(font, "myriad");
        UiRender.RegisterFont(FontAtlas.GetFont("AurusenthialClassic"), EditorStyle.Font);
        
        // Render setup
        Render.FirstTimeInit(gameAtlasSampler, fontSampler, font);
        UiRender.RegisterTexture(TextureType.Text, fontSampler);
        UiRender.RegisterTexture(TextureType.GameAtlas, gameAtlasSampler);
        UiRender.RegisterTexture(TextureType.UiAtlas, uiAtlasSampler);
        UiRender.RegisterTexture(TextureType.UiAtlasLinear, uiAtlasLinear);
        UiRender.RegisterTexture(TextureType.Minimap, mapTextureSampler);
        
        Audio.PlayMusic();
        
        //ScreenManager.FadeToScreen(new LoadingScreen(), Easing.SineInOut, 1000);
        //ScreenManager.SetScreen(new TestScreen());
        ScreenManager.SetScreen(new LoadingScreen());
    }

    protected override void Update(GameTime gameTime) => DisplayManager.Update(GameTime = gameTime);

    protected override void Draw(GameTime gameTime) => DisplayManager.Draw(gameTime);
    
    protected override void Stop() => Audio.Stop();

    protected override void HandleEvents(EventArgs args) {
        switch (args) {
            case CloseEventArgs:
                Exit();
                break;
            case WindowResizeEventArgs e:
                GL.Viewport(0, 0, e.NewClientSize.X, e.NewClientSize.Y);
                var mode = Toolkit.Window.GetMode(Window);
                if (mode != WindowMode.Hidden) {
                    Settings.LastWindowMode.Set(mode);
                }
                Settings.ScreenSize = e.NewClientSize;
                break;
            case WindowMoveEventArgs e:
                Settings.LastWindowPositionX.Set(e.WindowPosition.X);
                Settings.LastWindowPositionY.Set(e.WindowPosition.Y);
                break;
            case FocusEventArgs e:
                UserInput.SetWindowFocus(e.GotFocus);
                break;
        }
    }
    
    private void ApplyCursor() => CustomCursor.Apply(Window);

    private void SetGraphicOptions(ScreenType mode) {
        switch (mode) {
            case ScreenType.Menu:
                TargetFrameTime = 1000d / 60;
                break;
            case ScreenType.Game when Settings.VSync:
                Toolkit.OpenGL.SetSwapInterval(1);
                TargetFrameTime = 0; // the monitor controls the speed here, so it shouldn't need to be slowed
                break;
            case ScreenType.Game when Settings.FpsCap > 0:
                Toolkit.OpenGL.SetSwapInterval(0);
                TargetFrameTime = 1000d / Settings.FpsCap.Value;
                break;
            case ScreenType.Game:
                TargetFrameTime = 0;
                Toolkit.OpenGL.SetSwapInterval(0);
                break;
            default: throw new ArgumentOutOfRangeException(nameof(mode), mode, null);
        }
    }

    private void ToggleFullscreen() {
        if (Settings.FullscreenState.Value) {
            var mode = Settings.FullscreenMode.Value switch {
                FullscreenType.Exclusive => WindowMode.ExclusiveFullscreen,
                FullscreenType.Borderless => WindowMode.WindowedFullscreen,
                _ => throw new ArgumentOutOfRangeException()
            };
                
            Toolkit.Window.SetMode(Window, mode);
        } else {
            Toolkit.Window.SetMode(Window, WindowMode.Maximized);
        }
    }
}