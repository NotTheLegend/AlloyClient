using System.Collections.Generic;
using AlloyClient.AssetLibraries;
using AlloyClient.Networking.Enums;
using AlloyClient.Networking.Structs.DataObjects;
using AlloyClient.Ui.Chat;

namespace AlloyClient.Game.Objects;

public sealed class Merchant(ushort type) : SellableObject(type) {

    private const int MessageTime = 5000;
    private const int BubbleTime = 6000; // longer, so there's no gap before the next one

    private int _count = -1;
    private int _minutesLeft = -1;
    private int _discount;

    private double _nextMessageAt;
    private int _messageIndex;

    public override void UpdateStats(StatData[] statData, int offset, int count) {
        base.UpdateStats(statData, offset, count);

        for (var i = 0; i < count; i++) {
            var stat = statData[offset + i];
            switch (stat.Type) {
                case StatsType.MerchandiseType:
                    SetItem((ushort)stat.Value);
                    break;
                case StatsType.MerchandiseCount:
                    _count = stat.Value;
                    break;
                case StatsType.MerchandiseMinsLeft:
                    _minutesLeft = stat.Value;
                    break;
                case StatsType.MerchandiseDiscount:
                    _discount = stat.Value;
                    break;
                case StatsType.MerchandisePrice:
                case StatsType.MerchandiseRankReq:
                    _nextMessageAt = 0;
                    break;
            }
        }
    }

    public override bool Update(double time, double dt) {
        if (time >= _nextMessageAt) {
            _nextMessageAt = time + MessageTime;
            ShowNextMessage();
        }

        return base.Update(time, dt);
    }

    // looks like the item it sells
    private void SetItem(ushort type) {
        if (!ObjectLibrary.TypeToItem.TryGetValue(type, out var item)) {
            return;
        }

        SoldType = type;
        var textures = ObjectLibrary.TypeToTextureData[type];
        CurrentTexture = textures.GetTexture();
        SetTexture(CurrentTexture, false);
        RenderState.SetMask(textures.Mask);
        RenderState.SetDyes(ItemLibrary.LookupDye(item.Texture1), ItemLibrary.LookupDye(item.Texture2), ItemLibrary.LookupDye(item.Texture3));
    }

    private void ShowNextMessage() {
        List<(string Text, SpeechColors Colors)> messages = [];
        if (_minutesLeft == int.MaxValue) {
            messages.Add(("New!", SpeechColors.New));
        } else if (_minutesLeft is >= 0 and <= 5) {
            messages.Add((_minutesLeft switch {
                0 => "Going soon!",
                1 => "Going in 1 min!",
                _ => $"Going in {_minutesLeft} mins!"
            }, SpeechColors.Hurry));
        }

        if (_count is 1 or 2) {
            messages.Add(($"{_count} left!", SpeechColors.Hurry));
        }

        if (_discount > 0) {
            messages.Add(($"{_discount}% off!", SpeechColors.Discount));
        }

        if (messages.Count == 0) {
            return;
        }

        _messageIndex = (_messageIndex + 1) % messages.Count;
        var (text, colors) = messages[_messageIndex];
        ChatLayer.QueueSpeech(new SpeechData(this, text, "", BubbleTime, colors, true));
    }
}
