using System.Linq;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using AlloyClient.AppEngine;
using AlloyClient.Display;
using AlloyClient.Screens;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Ui.Screens;

namespace AlloyClient.Ui.Components.Frames;

public class RegisterFrame : Frame {

    private readonly TextInputField _username;
    private readonly TextInputField _password;
    private readonly TextInputField _retypedPassword;

    public RegisterFrame(LoginFrame login) : base("Register in order to save your progress", "Cancel", "Register") {
        _username = AddInputField("Username", false);
        _password = AddInputField("Password", true);
        _retypedPassword = AddInputField("Retype Password", true);
        AddLink("Already registered?  Click here to sign in").AddEventListener(MouseEvent.LeftClick, () => OverlayManager.Set(login));

        LeftButton.AddEventListener(MouseEvent.LeftClick, CloseOverlay);
        RightButton.AddEventListener(MouseEvent.LeftClick, OnRegister);
    }

    private void OnRegister() {
        var name = _username.Text;
        var validName = name.Length is > 0 and <= AppRequests.MaxUsernameLength && name.All(char.IsLetter);
        _username.SetError(validName ? "" : $"Use 1-{AppRequests.MaxUsernameLength} letters, no numbers or spaces");
        _password.SetError(_password.Text.Length < AppRequests.MinPasswordLength ? $"Use at least {AppRequests.MinPasswordLength} characters" : "");
        _retypedPassword.SetError(_password.Text != _retypedPassword.Text ? "Password does not match" : "");
        if (_username.HasError || _password.HasError || _retypedPassword.HasError) {
            return;
        }

        SendRequest(AppRequests.Register(name, _password.Text), _username, () => {
            CloseOverlay();
            ScreenManager.FadeToScreen(new TitleScreen(), Easing.SineInOut, 500);
        });
    }
}