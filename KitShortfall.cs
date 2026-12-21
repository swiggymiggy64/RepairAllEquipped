using System.ComponentModel;

namespace RepairAllEquipped
{
    /// <summary>
    /// What to do with an item when no single repair kit has enough points to repair it fully.
    /// One repair never draws on more than one kit: SPT's server only credits the first kit's points.
    /// </summary>
    public enum KitShortfall
    {
        [Description("Trader repairs the whole item")]
        TraderRepairsWholeItem,

        [Description("Kit repairs part, trader finishes")]
        KitThenTrader,

        [Description("Kit repairs part, leave the rest")]
        KitOnly
    }
}
