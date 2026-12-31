using System.Collections.Generic;
using AlloyClient.Game.Objects;
using Alloy.UiLib.Core;
using Alloy.Engine;
using AlloyClient.Game;

namespace AlloyClient.Ui.Character;

public record struct StatusData(Entity Owner, string Text, uint Color, int Lifetime, int OffsetTime, bool Scattered);

public class NotificationLayer : Sprite {
    private const uint Red = 0xFF0000; // damage and condition effects
    private const uint PiercedColor = 0x9000FF;
    private const int Lifetime = 1000;
    private const int EffectLifetime = 3000;
    private const int EffectGap = 500;
    private const uint LevelUpColor = 0x00FF00;
    private const int LevelUpLifetime = 2000;
    private const uint GainColor = 0x00FF00; // XP and quests
    private const uint FameColor = 0xE25F00;
    private const int FameLifetime = 2000;

    private static readonly Queue<StatusData> TextQueue = new();
    private readonly List<CharacterStatusText> _list = [];

    public NotificationLayer() {
        TracksBounds = false; // there can be hundreds of texts, and all of them move on every frame
    }
    
    private static void AddStatusText(Entity en, string text, uint color, int lifetime, int offsetTime = 0, bool scattered = false) {
        TextQueue.Enqueue(new StatusData(en, text, color, lifetime, offsetTime, scattered));
    }

    public static void AddDamage(Entity en, int damage, bool pierced) {
        if (damage > 0) {
            AddDamage(en, $"-{damage}", pierced ? PiercedColor : Red);
        }
    }

    public static void AddLevelUp(Entity en) => AddStatusText(en, "Level Up!", LevelUpColor, LevelUpLifetime, GetWait(en));

    public static void AddXpGain(Entity en, int xp) => AddStatusText(en, $"+{xp} XP", GainColor, Lifetime, GetWait(en));

    /// <param name="isAfterXp"> There's also text for the XP, they'd cover each other </param>
    public static void AddFameGain(Entity en, int fame, bool isAfterXp) => AddStatusText(en, $"+{fame} Fame", FameColor, FameLifetime, GetWait(en) + (isAfterXp ? Lifetime : 0));

    public static void AddQuestComplete(Entity en) => AddStatusText(en, "Quest Complete!", GainColor, Lifetime, GetDelay(ref en.NextNotification, Lifetime));

    // All over the place, so they don't cover each other
    private static void AddDamage(Entity en, string text, uint color) => AddStatusText(en, text, color, Lifetime, scattered: true);

    // The server uses the same packet for all of them
    public static void AddFromServer(Entity en, string text, uint color) {
        if (text.StartsWith('-') && int.TryParse(text, out _)) {
            AddDamage(en, text, color);
            en.OnHit();
        } else if (color == Red) {
            AddStatusText(en, text, color, EffectLifetime, GetDelay(ref en.NextEffectText, EffectGap));
        } else { // one at a time
            AddStatusText(en, text, color, Lifetime, GetDelay(ref en.NextNotification, Lifetime));
        }
    }

    // Until what the server sent is gone. Nothing else has to wait for these, there can be a lot of them at once
    private static int GetWait(Entity en) => (int)Math.Max(0, en.NextNotification - Main.GetTime());

    private static int GetDelay(ref double next, int gap) {
        var now = Main.GetTime();
        var start = Math.Max(next, now);
        next = start + gap;
        return (int)(start - now);
    }

    public void Update(in GameTime gameTime, in Camera camera) {
        while (TextQueue.TryDequeue(out var data)) {
            var child = new CharacterStatusText(data.Owner, data.Text, data.Color, data.Lifetime, data.OffsetTime + gameTime.TotalMs, data.Scattered);
            AddChild(child);
            _list.Add(child);
        }

        for (var i = _list.Count - 1; i >= 0; i--) {
            var status = _list[i];
            if (!status.Update(in gameTime, in camera)) {
                _list.RemoveAt(i);
                RemoveChild(status);
            }
        }
    }
}