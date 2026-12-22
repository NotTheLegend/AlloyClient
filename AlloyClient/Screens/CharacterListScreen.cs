using System.Collections.Generic;
using AlloyClient.AppEngine;
using AlloyClient.Data;
using AlloyClient.Display;
using AlloyClient.Game;
using AlloyClient.Screens.Components;
using AlloyClient.Screens.Components.CharacterList;
using AlloyClient.Screens.Components.Containers;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Scrollbars;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using Alloy.UiLib.Utils;
using AlloyClient.Ui.Components.Dialogs;
using AlloyClient.Ui.Components.Graphics;
using AlloyClient.Ui.Screens;
using AlloyClient.Utils;

namespace AlloyClient.Screens;

public class CharacterListScreen : ScreenBase {
    private const int PlayFontSize = 55;
    private const int FontSize = 35;

    private readonly Container _container;
    private readonly Container _currencyBar;
    private readonly Container _scrollContainer;

    private readonly Container _characterListContainer;
    private readonly Container _graveyardContainer;
    
    private readonly TextButton _charactersButton;
    private readonly TextButton _graveyardButton;
    private readonly TextButton _nameText;
    private readonly ColorRect _lineDivider;

    private readonly List<CharacterRect> _characterListRects = [];
    private CharacterRect _newCharacterRect;
    
    private List<CharacterRect> _graveyardCharacterRects = [];
    
    private OldVerticalScrollBar _scrollBar;

    private int _selectedCharacterId = -1;
    private int _screenWidth = Settings.DefaultScreenWidth;


    private Container _mainBar;
    private Container _backBar;
    
    

    public CharacterListScreen() {
        _container = new Container();
        AddChild(_container);

        #region Title Buttons

        _mainBar = new Container();
        _container.AddChild(_mainBar);

        var playButton = new MenuBarButton("play",  PlayFontSize, () => {
            var data = GlobalData.Get<CharacterListData>();
            var charList = data.Characters;
            if (charList == null || charList.Length <= 0)
            {
                ShowCharacterCreate();
                return;
            }
            GlobalData.SelectedCharacterId = _selectedCharacterId;
            ScreenManager.FadeToScreen(new GameScreen(), Easing.SineInOut, 1000);
        }, true);
        playButton.Anchor = UiAnchor.Middle;
        playButton.X = Settings.DefaultScreenWidth / 2;
        playButton.Y = Settings.DefaultScreenHeight - 50;
        _mainBar.AddChild(playButton);

        var classesButton = new MenuBarButton("classes", FontSize, ShowCharacterCreate);
        classesButton.Anchor = UiAnchor.MiddleLeft;
        classesButton.X = playButton.X + playButton.Width / 2 + 50;
        classesButton.Y = Settings.DefaultScreenHeight - 50;
        _mainBar.AddChild(classesButton);

        var backButton = new MenuBarButton("back", FontSize, () => {
            ScreenManager.FadeToScreen(new TitleScreen(), Easing.SineInOut, 1000);
        });
        backButton.Anchor = UiAnchor.MiddleRight;
        backButton.X = playButton.X - playButton.Width / 2 - 50;
        backButton.Y = Settings.DefaultScreenHeight - 50;
        _mainBar.AddChild(backButton);

        #endregion

        #region Class Creation Popup

        #endregion

        #region Decoration

        _lineDivider = new ColorRect(new ColorRectConfig {
            Y = 100,
            Width = Settings.DefaultScreenWidth,
            Height = 5,
            Color = Color.RGB(0x2B2B2B),
        });
        _container.AddChild(_lineDivider);

        #endregion

        #region Name and Currency

        var account = GlobalData.Get<AccountData>();

        //TODO: swap to simple text
        _nameText = new TextButton(new TextButtonConfig() {
            Text = account.Name,
            FontSize = 32,
            FontType = FontType.Bold,
            X = Settings.DefaultScreenWidth / 2,
            Y = 50,
            ActiveColor = 0xB3B3B3,
            InactiveColor = 0xB3B3B3,
            Anchor = UiAnchor.Middle,
        });
        _container.AddChild(_nameText);

        _currencyBar = new Container();
        _container.AddChild(_currencyBar);

        var goldIcon = new ObjectRect(new ObjectRectConfig {
            Texture = TextureHelper.FromGameAtlas("lofiObj3", 0xE1),
            X = Settings.DefaultScreenWidth - 15,
            Y = 88,
            Width = 16,
            Height = 16,
            Anchor = UiAnchor.BottomRight,
        });
        _currencyBar.AddChild(goldIcon);

        var goldText = new SimpleText(new TextConfig {
            Text = account.Stats.Credits.ToString(),
            FontSize = 24,
            FontType = FontType.Normal,
            X = goldIcon.X - goldIcon.Width - 5,
            Y = 93,
            Color = Color.RGB(0xFFFFFF),
            Anchor = UiAnchor.BottomRight,
        });
        _currencyBar.AddChild(goldText);

        var fameIcon = new ObjectRect(new ObjectRectConfig {
            Texture = TextureHelper.FromGameAtlas("lofiObj3", 0xE0),
            X = goldText.X - goldText.Width - 10,
            Y = 88,
            Width = 16,
            Height = 16,
            Anchor = UiAnchor.BottomRight,
        });
        _currencyBar.AddChild(fameIcon);

        var fameText = new SimpleText(new TextConfig {
            Text = account.Stats.Fame.ToString(),
            FontSize = 24,
            FontType = FontType.Normal,
            X = fameIcon.X - fameIcon.Width - 5,
            Y = 93,
            Color = Color.RGB(0xFFFFFF),
            Anchor = UiAnchor.BottomRight,
        });
        _currencyBar.AddChild(fameText);

        #endregion

        #region Containers

        var containerY = _lineDivider.Y + _lineDivider.Height;
        var containerHeight = Settings.DefaultScreenHeight - containerY - 80;
        _scrollContainer = new Container(new ContainerConfig {
            Y = _lineDivider.Y + _lineDivider.Height
        });
        _scrollContainer.Scissor = new ScissorRect(0, 0, Settings.DefaultScreenWidth, containerHeight);
        _container.AddChild(_scrollContainer);

        _characterListContainer = new Container();
        _scrollContainer.AddChild(_characterListContainer);

        _graveyardContainer = new Container();
        _scrollContainer.AddChild(_graveyardContainer);

        _graveyardContainer.Visible = false;

        #endregion

        #region Tab Buttons

        _charactersButton = new TextButton(new TextButtonConfig {
            Text = "Characters",
            FontSize = 24,
            OnClicked = () => {
                _characterListContainer.Visible = true;
                _graveyardContainer.Visible = false;

                if (_graveyardButton == null || _charactersButton == null) {
                    return;
                }

                _graveyardButton.Alpha = 0.6f;
                _charactersButton.Alpha = 1f;
            },
            X = 15
        });
        _charactersButton.Y = _lineDivider.Y - _charactersButton.Height / 2 - 15;
        _container.AddChild(_charactersButton);

        _graveyardButton = new TextButton(new TextButtonConfig {
            Text = "Graveyard",
            FontSize = 24,
            OnClicked = () => {
                _graveyardContainer.Visible = true;
                _characterListContainer.Visible = false;

                if (_graveyardButton == null || _charactersButton == null) {
                    return;
                }

                _charactersButton.Alpha = 0.6f;
                _graveyardButton.Alpha = 1f;
            },
            X = _charactersButton.X + _charactersButton.Width + 25
        });
        _graveyardButton.Alpha = 0.6f;
        _graveyardButton.Y = _lineDivider.Y - _graveyardButton.Height / 2 - 15;
        _container.AddChild(_graveyardButton);

        #endregion

        MouseEnabled = true;

        AddEventListener(AppRequests.GetCharList(), () => {
            LoadCharacterList();
            LoadGraveyardList();
        });
        
        CheckForAppFailure();
    }

    protected override void OnResize(ResizeEvent args) {
        _screenWidth = (int) (args.Width / Stage.ScreenScale.X);
        var screenHeight = (int) (args.Height / Stage.ScreenScale.Y);

        _container.Scale = Stage.ScreenScale;
        _mainBar.X = (_screenWidth - Settings.DefaultScreenWidth) / 2;
        _mainBar.Y = screenHeight - Settings.DefaultScreenHeight;
        _currencyBar.X = _screenWidth - Settings.DefaultScreenWidth;
        _nameText.X = _screenWidth / 2;
        _lineDivider.Resize(_screenWidth, _lineDivider.Height);
        _scrollContainer.Scissor = _scrollContainer.Scissor with { Width = _screenWidth };

        if (_scrollBar != null) {
            _scrollBar.X = _screenWidth - 10;
        }

        base.OnResize(args);
    }

    private void LoadCharacterList() {
        var charModel = GlobalData.Get<CharacterListData>();
        if (charModel == null) {
            return;
        }
        
        var characters = charModel.Characters;
        const int baseX = 5;
        const int baseY = 12;
        if (characters != null) {
            foreach (var character in characters) {
                if (_selectedCharacterId == -1) {
                    _selectedCharacterId = character.Id;
                }
                
                var charRect = new CharacterRect(this) {
                    X = baseX,
                    Y = baseY
                };

                charRect.Initialize(CharacterRectType.Character, character);
                charRect.Scissor = new ScissorRect(0, 0, charRect.Width, charRect.Height);
                _characterListContainer.AddChild(charRect);
                
                _characterListRects.Add(charRect);
            }
        }
        
        _characterListRects.Sort((a, b) => {
            var aSortValue = a.ComputeSortValue();
            var bSortValue = b.ComputeSortValue();
            return bSortValue.CompareTo(aSortValue);
        });

        for (var i = 1; i < _characterListRects.Count; i++) {
            var characterRect = _characterListRects[i];
            var row = i / 6;
            var col = i % 6;
            characterRect.X = baseX + col * 210;
            characterRect.Y = baseY + row * 210;
        }

        var remainingSlots = charModel.MaxNumChars - _characterListRects.Count;
        _newCharacterRect = new CharacterRect(this) {
            X = baseX + _characterListRects.Count % 6 * 210,
            Y = baseY + _characterListRects.Count / 6 * 210
        };
        _newCharacterRect.Initialize(CharacterRectType.NewCharacter, remainingSlots: remainingSlots);
        _characterListContainer.AddChild(_newCharacterRect);
        
        var totalContentHeight = _newCharacterRect.Y + 210;
        var visibleContentHeight = Settings.DefaultScreenHeight - 180;
        _scrollBar = new OldVerticalScrollBar(new VerticalScrollBarConfig {
            X = _screenWidth - 10,
            Width = 10,
            Height = visibleContentHeight, // _scrollContainer.Height is its content height, not the visible area
            TotalContentHeight = totalContentHeight,
            VisibleContentHeight = visibleContentHeight,
            OnValueChanged = value => {
                _characterListContainer.Y = -value;
            }
        });
        _scrollContainer.AddChild(_scrollBar);
    }

    private void LoadGraveyardList() {
        // TODO: Implement graveyard
        
        // _scrollBar = new VerticalScrollBar(Settings.DefaultScreenWidth - 10, 0, 10, Settings.DefaultScreenHeight - 180, 0, 100, 0, 0, value => {
        //     _graveyardContainer.Y = value;
        // });
    }

    public void ShowCharacterCreate() {
        OverlayManager.Set(new ClassContainer());
    }
    
    public void HideCharacterCreate() {
    }
    
    private void CheckForAppFailure() {
        if (!GlobalData.TryRemove<AppRequestFailedFlag>(out var data)) {
            return;
        }

        AddChild(new ScreenDarkenOverlay());
        
        DialogManager.Enqueue(new RetryLoadDialog(data.Message));
    }
}