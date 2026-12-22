using Alloy.UiLib.Core;
using AlloyClient.AppEngine;
using AlloyClient.Display;
using AlloyClient.Ui.Components.Elements;

namespace AlloyClient.Ui.Components.Frames;

public class LoginFrame : Frame {

    public static readonly EventType<Event> LoginEvent = "loginSuccess";

    private readonly TextInputField _username;
    private readonly TextInputField _password;

    public LoginFrame() : base("Sign in", "Cancel", "Sign in") {
        _username = AddInputField("Username", false);
        _password = AddInputField("Password", true);
        AddLink("New user?  Click here to Register").AddEventListener(MouseEvent.LeftClick, () => OverlayManager.Set(new RegisterFrame(this)));

        LeftButton.AddEventListener(MouseEvent.LeftClick, CloseOverlay);
        RightButton.AddEventListener(MouseEvent.LeftClick, OnLogin);
    }

    private void OnLogin() {
        _username.SetError(_username.Text == "" ? "Invalid username" : "");
        _password.SetError(_password.Text == "" ? "Invalid password" : "");
        if (_username.HasError || _password.HasError) {
            return;
        }

        SendRequest(AppRequests.VerifyAsync(_username.Text, _password.Text, true), _password, () => {
            CloseOverlay();
            DispatchEvent(new Event(LoginEvent));
        });
    }
}