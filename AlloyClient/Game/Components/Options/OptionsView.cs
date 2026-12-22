using System.Collections.Generic;
using AlloyClient.Display;
using AlloyClient.Networking;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Panels;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Signals;
using AlloyClient.Game.Components.Options.Ui;
using OpenTK.Platform;

namespace AlloyClient.Game.Components.Options;

public sealed class OptionsView : Overlay {
    
    public const string ControlsTab = "Controls";
    public const string HotkeysTab = "Hot Keys";
    public const string ChatTab = "Chat";
    public const string GraphicsTab = "Graphics";
    public const string SoundTab = "Sound";
    public const string ExtraTab = "Extra";

    private static readonly string[] Tabs = [ControlsTab, HotkeysTab, ChatTab, GraphicsTab, SoundTab, ExtraTab];
    
    private readonly Dictionary<string, OptionTabView> _tabViews = [];

    public static readonly SingleSignal RefreshOptions = new ();//TODO: holds refs, redo

    private TextButton _selectedTab;

    public OptionsView() {
        RefreshOptions.Set(Refresh);

        // Invisible hit area so mouse input over empty space lands on this view (scroll bars listen here)
        AddChild(new ColorRect(new ColorRectConfig { Width = Settings.DefaultScreenWidth, Height = Settings.DefaultScreenHeight, Alpha = 0f }));

        var titleText = new SimpleText(new TextConfig {
            Text = "Options",
            FontSize = 57,
            FontType = FontType.Bold,
            X = Settings.DefaultScreenWidth / 2,
            Y = 10,
            GlowStyle = new GlowStyle(Color.Black, 2),
            Anchor = UiAnchor.TopMiddle
        });
        AddChild(titleText);

        var header = new ColorRect(new ColorRectConfig { X = 0, Y = 120, Width = Settings.DefaultScreenWidth, Height = 2, Color = Color.RGB(0x5E5E5E) });
        AddChild(header);

        var continueButton = new MenuBarButton(new TextButtonConfig {
            Text = "continue",
            FontSize = 57,
            OnClicked = OnContinue,
            X = Settings.DefaultScreenWidth / 2,
            Y = Settings.DefaultScreenHeight - 40,
            Anchor = UiAnchor.Middle
        }, true);
        AddChild(continueButton);

        var resetButton = new MenuBarButton(new TextButtonConfig {
            Text = "reset to defaults",
            FontSize = 35,
            OnClicked = OnResetToDefaults,
            Y = Settings.DefaultScreenHeight - 40,
            Anchor = UiAnchor.MiddleLeft
        });
        resetButton.X = 20;
        AddChild(resetButton);

        var homeButton = new MenuBarButton(new TextButtonConfig {
            Text = "home",
            FontSize = 35,
            OnClicked = OnHome,
            X = Settings.DefaultScreenWidth - 100,
            Y = Settings.DefaultScreenHeight - 40,
            Anchor = UiAnchor.MiddleRight
        });
        homeButton.X = Settings.DefaultScreenWidth - homeButton.Width - 20;
        AddChild(homeButton);

        AddTabs();
    }

    protected override void OnAddedToStage() => Stage.AddEventListener(KeyboardEvent.KeyDown, OnKeyDown);

    protected override void OnRemovedFromStage() => Stage.RemoveEventListener(KeyboardEvent.KeyDown, OnKeyDown);

    protected override void OnResize(ResizeEvent args) {
        Scale = Stage.ScreenScale;
    }

    private void OnKeyDown(KeyboardEvent args) {
        if (KeyCodeBox.IsListening || (args.Code != Scancode.Escape && !Settings.Options.Equals(args.Code))) {
            return;
        }

        args.StopImmediatePropagation(); // the same key opens the menu
        OnContinue();
    }

    private void AddTabs() {
        var first = true;
        var xOffset = 22;
        foreach (var tabName in Tabs) {
            var tab = new TextButton(new TextButtonConfig {
                Text = tabName,
                FontSize = 25,
                FontType = FontType.Bold,
                ActiveColor = 0xB3B3B3,
                HoverColor = 0xFFFFFF,
                InactiveColor = 0xFFC800,
                X = xOffset,
                Y = 84,
                Anchor = UiAnchor.None
            });
            tab.AddEventListener(MouseEvent.LeftClick, OnSelectTab);
            AddChild(tab);

            var view = new OptionTabView(tabName) {
                Visible = false,
                Y = 120
            };
            _tabViews[tabName] = view;
            AddChild(view);

            if (view.ScrollBar != null) {
                view.ScrollBar.Visible = false;
                view.ScrollBar.Y += view.Y;
                AddChild(view.ScrollBar);
            }

            if (first) {
                first = false;
                SelectTab(tab);
            }

            xOffset += 172;
        }
    }

    private void OnSelectTab(MouseEvent args) {
        SelectTab(args.CurrentTarget as TextButton);
    }

    private void SelectTab(TextButton tab) {
        if (_selectedTab != null) {
            _selectedTab.Activate();
            SetTabVisible(_tabViews[_selectedTab.Name], false);
        }

        _selectedTab = tab;
        _selectedTab!.Deactivate();
        SetTabVisible(_tabViews[_selectedTab.Name], true);
    }

    private static void SetTabVisible(OptionTabView view, bool visible) {
        view.Visible = visible;
        if (view.ScrollBar != null) {
            view.ScrollBar.Visible = visible;
        }
    }
    
    public void Refresh() {
        foreach (var tabView in _tabViews.Values) {
            tabView.Refresh();
        }
    }

    private void OnResetToDefaults() {
        Settings.ResetToDefault();
        Refresh();
    }

    private void OnContinue() {
        Stage.RemoveEventListener(KeyboardEvent.KeyDown, OnKeyDown);
        CloseOverlay();
        UserInput.SetManualFocus(true);
    }

    private void OnHome() {
        OnContinue();
        Client.Disconnect();
        Map.Reset();
    }
}