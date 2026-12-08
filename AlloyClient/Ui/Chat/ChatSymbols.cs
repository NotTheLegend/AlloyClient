using System.Collections.Generic;

namespace AlloyClient.Ui.Chat;

public static class ChatSymbols {

    /// <summary>Symbols players can type as :name: in chat, used by chat lines and speech bubbles</summary>
    public static readonly HashSet<string> Allowed = [
        ..FameUtils.StarSymbolNames,
        // emote names go here
    ];
}
