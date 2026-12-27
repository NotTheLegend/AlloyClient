using System.Globalization;
using AlloyClient.Data;
using AlloyClient.Game.Objects;

namespace AlloyClient.Game.Components.Hud.Chat;

public static class ChatBoxCommands {
    
    public static bool TryRun(string text) {
        var args = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        switch (args[0]) {
            case "/mscale":
                SetMapScale(args);
                return true;
            case "/items" when AccountData.HasCreativeRank:
                UserInput.OpenOverlay.Dispatch(new ItemMenuView());
                return true;
            default:
                return false;
        }
    }

    private static void SetMapScale(string[] args) {
        if (args.Length != 2 ||
            !float.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var scale) ||
            scale is not (>= Settings.MinCameraZoom and <= Settings.MaxCameraZoom)) {
            Player.AddErrorLine($"Usage: /mscale {Settings.MinCameraZoom} - {Settings.MaxCameraZoom}");
            return;
        }

        Settings.CameraZoom.Set(scale);
    }
}