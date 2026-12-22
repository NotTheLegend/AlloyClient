using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using AlloyClient.Data;
using AlloyClient.Display;
using AlloyClient.Screens;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Frames;

namespace AlloyClient.Ui.Screens.Components;

public class AccountOverlay : Sprite {
    
    private const int Spacing = 2;
    
    private readonly bool _isTitle;
    private bool _canManage;
    
    private readonly Container _container = new();

    public AccountOverlay(bool title) {
        _isTitle = title;
        
        AddChild(_container);
        Create();
    }

    public void EnableManagement(bool enabled) {
        _canManage = enabled;
        Create();
    }

    private void Create() {
        if (GlobalData.Contains<LoginData>()) {
            CreateLogout();
        } else {
            CreateLogin();
        }
    }
    
    private void OnLogin() {
        GTween.Add(Tween.New(_container, Easing.SineInOut, 150, 0f, EaseType.Alpha, onFinish: () => {
            CreateLogout();
            GTween.Add(Tween.New(_container, Easing.SineInOut, 150, 1f, EaseType.Alpha));
        }));
    }

    private void CreateLogin() {
        _container.RemoveChildren();

        AddText("new account -", 0xB3B3B3);
        AddButton("register", () => OverlayManager.Set(new RegisterFrame(CreateLoginFrame())));
        AddText("-", 0xB3B3B3);
        AddButton("login", OpenLogin);
    }

    private void CreateLogout() {
        _container.RemoveChildren();

        var account = GlobalData.Get<AccountData>();
        if (account == null) { // We're not properly logged in
            CreateLogin();
            return;
        }
        
        AddText($"logged in as {account.Name} -", 0xFFFFFF);
        if (_canManage) {
            AddButton("manage", () => OpenDetails(account));
            AddText("-", 0xFFFFFF);
        }
        AddButton("logout", OnLogout);
    }

    private void AddText(string text, uint color) => AddNext(new SimpleText(new TextConfig { Text = text, FontSize = 24, Color = Color.RGB(color) }));

    private void AddButton(string text, Action onClicked) => AddNext(new TextButton(new TextButtonConfig { Text = text, FontSize = 24, OnClicked = onClicked }));

    private void AddNext(DisplayObject child) {
        child.X = _container.NumChildren == 0 ? 0 : _container.Width + Spacing;
        _container.AddChild(child);
    }

    public void OpenLogin() => OverlayManager.Set(CreateLoginFrame());

    private LoginFrame CreateLoginFrame() {
        var login = new LoginFrame();
        login.AddEventListener(LoginFrame.LoginEvent, OnLogin);
        return login;
    }

    private void OpenDetails(AccountData account) {
        var details = new AccountDetailsFrame(account);
        details.AddEventListener(AccountDetailsFrame.LogoutEvent, () => {
            OnLogout();
            OpenLogin();
        });
        OverlayManager.Set(details);
    }
    
    private void OnLogout() {
        GlobalData.Logout();

        if (_isTitle) {
            GTween.Add(Tween.New(_container, Easing.SineInOut, 150, 0f, EaseType.Alpha, onFinish: () => {
                CreateLogin();
                GTween.Add(Tween.New(_container, Easing.SineInOut, 150, 1f, EaseType.Alpha));
            }));
        } else {
            ScreenManager.FadeToScreen(new TitleScreen(), Easing.SineInOut, 500);
        }
    }
    
}