using System.Collections.Generic;
using System.Text;
using AlloyClient.Ui;
using AlloyClient.Ui.Chat;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Game.Components.Hud.Chat;

public class ChatBoxLineData {
    public readonly double Time;
    public readonly string Name;
    public readonly int NumStars;
    public readonly string Recipient;
    public readonly bool ToMe;
    public readonly string Text;
    public readonly uint NameColor; // 0 = default
    public readonly uint TextColor;

    public readonly ChatBoxLine Sprite;

    public ChatBoxLineData(double time, string name, int numStars, string recipient, string text, uint nameColor = 0, uint textColor = 0) {
        Time = time;
        Name = name;
        NumStars = numStars;
        Recipient = recipient;
        ToMe = recipient == Map.LocalPlayer?.Name;
        Text = text;
        NameColor = nameColor;
        TextColor = textColor;

        Sprite = new ChatBoxLine(this);
    }
}

public class ChatBoxLine : Container {

    public const string ServerChatName = "";
    public const string ClientChatName = "*Client*";
    public const string ErrorChatName = "*Error*";
    public const string HelpChatName = "*Help*";
    public const string GuildChatName = "*Guild*";
    public const string PartyChatName = "*Party*";
    public const char EnemyNameChar = '#';
    public const char AdminNameChar = '@';

    private const uint DefaultColor = 0xFFFFFF;
    private const uint PlayerColor = 0x00FF00;
    private const uint ServerColor = 0xFFFF00;
    private const uint ClientColor = 0x0000FF;
    private const uint ErrorColor = 0xFF0000;
    private const uint HelpColor = 0xFF5B05;
    private const uint GuildColor = 0xA6FF5D;
    private const uint PartyColor = 0xB478FF;
    private const uint EnemyColor = 0xFFA800;
    private const uint AdminColor = 0xFFFF00;
    private const uint TellColor = 0x00F0FF;

    private const int LineHeight = 18;

    private const int TextY = 2;

    public ChatBoxLine(ChatBoxLineData data) {
        var markup = new StringBuilder();
        AppendStar(markup, data);
        AppendPm(markup, data);
        AppendName(markup, data);
        AppendText(markup, data);

        var text = new RichText(new TextConfig {
            FontSize = LineHeight,
            FontType = FontType.Bold,
            Color = Color.RGB(DefaultColor),
            GlowStyle = new GlowStyle(Color.Black, 3),
            MaxWidth = ChatBox.MaxWidth,
            Y = TextY
        });
        text.SetText(markup.ToString());
        AddChild(text);
    }

    private static void AppendStar(StringBuilder sb, ChatBoxLineData data) {
        if (data.NumStars < 0 || data.Recipient != string.Empty && !data.ToMe && !IsChannel(data.Recipient)) {
            return;
        }

        sb.Append("%[symbol=").Append(FameUtils.StarsToSymbol(data.NumStars)).Append("] ");
    }

    private static bool IsChannel(string recipient) => recipient is GuildChatName or PartyChatName;

    private static StringBuilder AppendColor(StringBuilder sb, uint color) => sb.Append("%[color=0x").Append(color.ToString("X6")).Append(']');

    private static void AppendPm(StringBuilder sb, ChatBoxLineData data) {
        if (data.ToMe || IsChannel(data.Recipient) || data.Recipient == string.Empty) {
            return;
        }

        AppendColor(sb, DefaultColor).Append("To: ");
    }

    private static void AppendName(StringBuilder sb, ChatBoxLineData data) {
        var color = PlayerColor;

        var name = data.Name;

        switch (name) {
            case ServerChatName:
            case ClientChatName:
            case ErrorChatName:
            case HelpChatName:
                return;
        }

        if (name.StartsWith(EnemyNameChar)) {
            color = EnemyColor;
            name = name.Substring(1);
        }

        if (name.StartsWith(AdminNameChar)) {
            color = AdminColor;
            name = name.Substring(1);
        }

        if (data.Recipient == GuildChatName) {
            color = GuildColor;
        } else if (data.Recipient == PartyChatName) {
            color = PartyColor;
        } else if (data.Recipient != string.Empty) {
            if (!data.ToMe) {
                name = data.Recipient;
            }
        } else if (data.NameColor != 0) {
            color = data.NameColor;
        }

        AppendColor(sb, color).Append('<').Append(RichText.Escape(name)).Append(">  ");
    }

    private static void AppendText(StringBuilder sb, ChatBoxLineData data) {
        var name = data.Name;

        var color = name switch {
            ServerChatName => ServerColor,
            ClientChatName => ClientColor,
            ErrorChatName => ErrorColor,
            HelpChatName => HelpColor,
            _ => DefaultColor
        };

        if (name.StartsWith(AdminNameChar)) {
            color = AdminColor;
        }

        if (data.Recipient == GuildChatName) {
            color = GuildColor;
        } else if (data.Recipient == PartyChatName) {
            color = PartyColor;
        } else if (data.Recipient != string.Empty) {
            color = TellColor;
        } else if (data.TextColor != 0) {
            color = data.TextColor;
        }

        AppendColor(sb, color).Append(RichText.Escape(data.Text, ChatSymbols.Allowed));
    }
}
