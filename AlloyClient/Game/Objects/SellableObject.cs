using AlloyClient.AssetLibraries;
using AlloyClient.AssetLibraries.Properties;
using AlloyClient.Game.Objects.Enums;
using AlloyClient.Networking.Enums;
using AlloyClient.Networking.Structs.DataObjects;
using AlloyClient.Ui.Components.Buttons;

namespace AlloyClient.Game.Objects;

public abstract class SellableObject(ushort soldType) : Entity {

    public ushort SoldType { get; protected set; } = soldType;

    public string SoldName => ObjectLibrary.TypeToObjectProps[SoldType].DisplayName;

    public virtual string SoldDescription => Properties.Description;

    public int Price { get; protected set; }

    public Currency Currency { get; protected set; }

    public int RankRequired { get; private set; }

    public virtual int GuildRankRequired => 0;

    public override void UpdateStats(StatData[] statData, int offset, int count) {
        base.UpdateStats(statData, offset, count);

        for (var i = 0; i < count; i++) {
            var stat = statData[offset + i];
            switch (stat.Type) {
                case StatsType.MerchandisePrice:
                    Price = stat.Value;
                    break;
                case StatsType.MerchandiseCurrency:
                    Currency = (Currency)stat.Value;
                    break;
                case StatsType.MerchandiseRankReq:
                    RankRequired = stat.Value;
                    break;
            }
        }
    }
}

public sealed class GuildMerchant : SellableObject {

    public override int GuildRankRequired => (int)GuildRank.Leader;

    public GuildMerchant(ObjectProperties properties) : base(properties.ObjectType) {
        Price = properties.Price;
        Currency = Currency.GuildFame;
    }
}

public sealed class ClosedVaultChest() : SellableObject(Const.VaultChest) {

    public override string SoldDescription => "A chest that will safely store 8 items and is accessible by all of your characters.";
}
