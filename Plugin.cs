using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;

namespace RepairAllEquipped
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency("com.SPT.core", "4.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.repairallequipped.client";
        public const string PluginName = "Repair All Equipped";
        public const string PluginVersion = "1.2.0";

        /// <summary>Trader setting value meaning "pick the cheapest trader for each item".</summary>
        public const string Cheapest = "Cheapest";

        internal static ManualLogSource Log;

        internal static ConfigEntry<string> Trader;
        internal static ConfigEntry<bool> AskBeforeRepairing;
        internal static ConfigEntry<float> OffsetX;
        internal static ConfigEntry<float> OffsetY;
        internal static ConfigEntry<float> ButtonWidth;
        internal static ConfigEntry<float> TraderListWidth;
        internal static ConfigEntry<float> Height;
        internal static ConfigEntry<float> TextSize;

        private void Awake()
        {
            Log = Logger;

            Trader = Config.Bind("1. Repair", "Trader", Cheapest,
                "Who repairs your gear: Cheapest (cheapest trader for each item) or a trader's ID or name. " +
                "Easier to set with the trader list next to the REPAIR ALL button. " +
                "If the chosen trader can't repair an item, the cheapest trader that can is used instead.");
            AskBeforeRepairing = Config.Bind("1. Repair", "Confirm before repairing (off = one-click repair)", true,
                "On: show a list of what will be repaired, by whom and the total price, and wait for you to confirm before paying. " +
                "Off: repair everything straight away with one click.");

            OffsetX = Config.Bind("2. Layout", "Left offset", 25f,
                "Distance from the left edge of the weight/health bar. The controls sit just above that bar.");
            OffsetY = Config.Bind("2. Layout", "Gap above stats bar", 12f,
                "Space between the weight/health bar and the controls. Higher = further up.");
            ButtonWidth = Config.Bind("2. Layout", "Repair button width", 200f, "Width of the REPAIR ALL button.");
            TraderListWidth = Config.Bind("2. Layout", "Trader list width", 200f, "Width of the trader drop-down.");
            Height = Config.Bind("2. Layout", "Button height", 40f, "Height of both controls.");
            TextSize = Config.Bind("2. Layout", "Text size", 20f,
                "Font size of the button and list text (shrinks further if it doesn't fit).");

            new EquipmentBuildPanelShowPatch().Enable();
            Log.LogInfo($"{PluginName} loaded.");
        }
    }
}
