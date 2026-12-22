using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Data;
using AlloyClient.Display;

namespace AlloyClient.Ui.Components.Frames;

public class AccountDetailsFrame : Frame {

    public static readonly EventType<Event> LogoutEvent = "logout";

    public AccountDetailsFrame(AccountData account) : base("Current account", "", "Continue") {
        AddContent(new SimpleText(new TextConfig {
            Text = "Currently logged in as:", FontSize = 24, FontType = FontType.Bold, Color = Color.RGB(TextColor), GlowStyle = new GlowStyle(Color.Black, 3)
        }), 40);
        AddContent(new SimpleText(new TextConfig { Text = account.Name, FontSize = 21, Color = Color.RGB(TextColor) }), 70);

        AddLink("Click here to change password").AddEventListener(MouseEvent.LeftClick, () => OverlayManager.Set(new ChangePasswordFrame(this)));
        AddLink("Not you?  Click here").AddEventListener(MouseEvent.LeftClick, () => DispatchEvent(new Event(LogoutEvent)));
        RightButton.AddEventListener(MouseEvent.LeftClick, CloseOverlay);
    }
}