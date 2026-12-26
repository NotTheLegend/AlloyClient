using Alloy.UiLib.Core;
using AlloyClient.AppEngine;
using AlloyClient.Display;
using AlloyClient.Ui.Components.Elements;

namespace AlloyClient.Ui.Components.Frames;

public class ChangePasswordFrame : Frame {

    private readonly AccountDetailsFrame _details;
    private readonly TextInputField _password;
    private readonly TextInputField _newPassword;
    private readonly TextInputField _retypedPassword;

    public ChangePasswordFrame(AccountDetailsFrame details) : base("Change your password", "Cancel", "Submit") {
        _details = details;
        _password = AddInputField("Password", true);
        _newPassword = AddInputField("New Password", true);
        _retypedPassword = AddInputField("Retype New Password", true);

        LeftButton.AddEventListener(MouseEvent.LeftClick, Return);
        RightButton.AddEventListener(MouseEvent.LeftClick, OnSubmit);
    }

    protected override void OnCancel() => Return();

    private void Return() => OverlayManager.Set(_details);

    private void OnSubmit() {
        _password.SetError(_password.Text == "" ? "Incorrect password" : "");
        _newPassword.SetError(_newPassword.Text.Length < AppRequests.MinPasswordLength ? $"Use at least {AppRequests.MinPasswordLength} characters" : "");
        _retypedPassword.SetError(_newPassword.Text != _retypedPassword.Text ? "Password does not match" : "");
        if (_password.HasError || _newPassword.HasError || _retypedPassword.HasError) {
            return;
        }

        SendRequest(AppRequests.ChangePassword(_password.Text, _newPassword.Text), _password, Return);
    }
}