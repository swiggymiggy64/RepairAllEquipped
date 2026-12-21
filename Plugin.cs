using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;

namespace RepairAllEquipped
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency("com.SPT.core", "4.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.mad-mike333.repairallequipped";
        public const string PluginName = "Repair All Equipped";
        public const string PluginVersion = "1.1.0";

        internal static ManualLogSource Log;

        internal static ConfigEntry<string> Trader;
        internal static ConfigEntry<bool> AskBeforeRepairing;
        internal static ConfigEntry<bool> UseRepairKits;
        internal static ConfigEntry<KitShortfall> KitShortfall;
        internal static ConfigEntry<float> OffsetX;
        internal static ConfigEntry<float> OffsetY;
        internal static ConfigEntry<float> ButtonWidth;
        internal static ConfigEntry<float> KitsToggleWidth;
        internal static ConfigEntry<float> TraderListWidth;
        internal static ConfigEntry<float> Height;
        internal static ConfigEntry<float> TextSize;

        private void Awake()
        {
            Log = Logger;

            Trader = Config.Bind("1. Repair", "Trader", "",
                "Who repairs your gear: a trader's ID or name. Leave blank to use the first trader in the list. " +
                "Easier to set with the trader list next to the REPAIR ALL button. " +
                "If the chosen trader can't repair an item, the cheapest trader that can is used instead.");
            AskBeforeRepairing = Config.Bind("1. Repair", "Confirm before repairing (off for one-click repair)", true,
                "On: show a list of what will be repaired, by which trader or kit, and the cost in roubles and kit points, and wait for you to confirm before paying. " +
                "Off: repair everything straight away with one click.");
            UseRepairKits = Config.Bind("1. Repair", "Use repair kits", false,
                "On: repair with the repair kits in your stash first, and use the trader for anything kits can't repair. " +
                "Easier to change with the KITS box next to the REPAIR ALL button. Locked kits are never used.");
            KitShortfall = Config.Bind("1. Repair", "When no kit has enough points", RepairAllEquipped.KitShortfall.TraderRepairsWholeItem,
                "Each item is repaired with one kit: the emptiest kit that can repair it fully. When no kit can: " +
                "'Trader repairs the whole item' keeps your kits and costs the item one repair's worth of max durability. " +
                "'Kit repairs part, trader finishes' repairs it fully, but two repairs cost it max durability twice. " +
                "'Kit repairs part, leave the rest' spends no roubles, but the item isn't fully repaired.");

            OffsetX = Config.Bind("2. Layout", "Left offset", 20f,
                "Distance from the left edge of the weight/health bar. The controls sit just above that bar.");
            OffsetY = Config.Bind("2. Layout", "Gap above stats bar", 15f,
                "Space between the weight/health bar and the controls. Higher = further up.");
            ButtonWidth = Config.Bind("2. Layout", "Repair button width", 150f, "Width of the REPAIR ALL button.");
            KitsToggleWidth = Config.Bind("2. Layout", "Kits box width", 100f, "Width of the KITS box.");
            TraderListWidth = Config.Bind("2. Layout", "Trader list width", 200f, "Width of the trader drop-down.");
            Height = Config.Bind("2. Layout", "Button height", 40f, "Height of all the controls.");
            TextSize = Config.Bind("2. Layout", "Text size", 20f,
                "Font size of the button and list text (shrinks further if it doesn't fit).");

            new EquipmentBuildPanelShowPatch().Enable();
            Log.LogInfo($"{PluginName} loaded.");
        }
    }
}
