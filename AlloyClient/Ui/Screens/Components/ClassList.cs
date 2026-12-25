using System.Linq;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Assets.Libraries;
using AlloyClient.Ui.Components.Elements;

namespace AlloyClient.Ui.Screens.Components;

public sealed class ClassList : Container {

    public static readonly EventType<Event> SelectEvent = "classSelect";

    private const int Columns = 7;
    private const int Gap = 12;
    private const int Padding = 10; // for the glow

    public ushort SelectedType { get; private set; }

    public ClassList() {
        AddChild(new SimpleText(new TextConfig {
            Text = "Choose a class", X = Settings.DefaultScreenWidth / 2, Y = 48, FontSize = 32, FontType = FontType.Bold, GlowStyle = new GlowStyle(Color.Black, 3), Anchor = UiAnchor.TopMiddle
        }));

        var list = AddChild(new ScrollableContainerV(new ScrollableContainerConfig {
            X = NewCharacterScreen.SideMargin - Padding, Y = 98, Width = Columns * (ClassCard.CardWidth + Gap) + 24, Height = 546, Padding = Padding
        }));
        list.Content.X = Padding;

        foreach (var type in ObjectLibrary.TypeToClassProps.Keys.Order()) {
            var index = list.Content.NumChildren;
            var card = list.Content.AddChild(new ClassCard(type));
            card.X = index % Columns * (ClassCard.CardWidth + Gap);
            card.Y = index / Columns * (ClassCard.CardHeight + Gap);
            card.AddEventListener(Event.Changed, () => DispatchEvent(new Event(Event.Changed)));
            card.AddEventListener(MouseEvent.LeftClick, () => {
                if (card.Unlocked) {
                    SelectedType = card.Type;
                    DispatchEvent(new Event(SelectEvent));
                }
            });
        }
    }
}