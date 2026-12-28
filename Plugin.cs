using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using BepInEx.Unity.IL2CPP.Configuration;
using UnityEngine;

namespace RepairAllEquipped
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency("com.sptushonka.core", "~5.0.0")]
    public class Plugin : BasePlugin
    {
        public const string PluginGuid = "com.mad-mike333.repairallequipped";
        public const string PluginName = "Repair All Equipped";
        public const string PluginVersion = "2.0.2";

        /// <summary>Furthest the controls can be placed from the weight/health bar, either way.</summary>
        internal const float PositionLimit = 1000f;

        private const string Layout = "2. Layout";

        // Static copies of BasePlugin's Log and Config, for the rest of the mod.
        internal static new ManualLogSource Log;
        internal static ConfigFile Settings;

        internal static ConfigEntry<string> Trader;
        internal static ConfigEntry<bool> AskBeforeRepairing;
        internal static ConfigEntry<bool> UseRepairKits;
        internal static ConfigEntry<KitShortfall> KitShortfall;
        internal static ConfigEntry<ControlsArrangement> Arrangement;
        internal static ConfigEntry<bool> ShowTraderList;
        internal static ConfigEntry<bool> ShowKitsLabel;
        internal static ConfigEntry<KeyboardShortcut> MoveKey;
        internal static ConfigEntry<float> PositionX;
        internal static ConfigEntry<float> PositionY;
        internal static ConfigEntry<float> ButtonWidth;
        internal static ConfigEntry<float> KitsToggleWidth;
        internal static ConfigEntry<float> TraderListWidth;
        internal static ConfigEntry<float> Height;
        internal static ConfigEntry<float> TextSize;

        public override void Load()
        {
            Log = base.Log;
            Settings = Config;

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

            Arrangement = Config.Bind(Layout, "Arrangement", ControlsArrangement.OneRow,
                "How the controls are laid out. One row: side by side. " +
                "Two rows: REPAIR ALL and KITS on top, the trader list underneath. " +
                "Column: stacked, all as wide as the widest one.");
            ShowTraderList = Config.Bind(Layout, "Show trader list", true,
                "Off: hides the trader drop-down. Pick the trader with the Trader setting in 1. Repair instead.");
            ShowKitsLabel = Config.Bind(Layout, "Show KITS label", true,
                "Off: the KITS box shows only its tick box, which takes less room. Hover over it to see what it does.");
            MoveKey = Config.Bind(Layout, "Move key", new KeyboardShortcut(KeyCode.LeftAlt),
                "Hold this key on the character screen to show a handle at the left of the controls. " +
                "Drag the handle to move them.");
            PositionX = Config.Bind(Layout, "Horizontal position", 20f, new ConfigDescription(
                "Distance from the left edge of the weight/health bar to the controls. Negative values move them left. " +
                "Dragging with the move key changes this too.",
                new AcceptableValueRange<float>(-PositionLimit, PositionLimit)));
            PositionY = Config.Bind(Layout, "Vertical position", 15f, new ConfigDescription(
                "Height of the controls above the weight/health bar. Negative values move them down. " +
                "Dragging with the move key changes this too.",
                new AcceptableValueRange<float>(-PositionLimit, PositionLimit)));
            ButtonWidth = Config.Bind(Layout, "Repair button width", 150f, "Width of the REPAIR ALL button.");
            KitsToggleWidth = Config.Bind(Layout, "Kits box width", 100f,
                "Width of the KITS box when its label is shown.");
            TraderListWidth = Config.Bind(Layout, "Trader list width", 200f, "Width of the trader drop-down.");
            Height = Config.Bind(Layout, "Button height", 40f, "Height of all the controls.");
            TextSize = Config.Bind(Layout, "Text size", 20f,
                "Font size of the button and list text (shrinks further if it doesn't fit).");

            // Before 1.2.0 the position settings had other names: keep what players set there.
            MoveOldSetting("Left offset", PositionX);
            MoveOldSetting("Gap above stats bar", PositionY);

            new EquipmentBuildPanelShowPatch().Enable();
            Log.LogInfo($"{PluginName} loaded.");
        }

        /// <summary>Copies a renamed setting's saved value to its new entry, then drops the old one from the file.</summary>
        private void MoveOldSetting(string oldKey, ConfigEntry<float> target)
        {
            var definition = new ConfigDefinition(Layout, oldKey);
            ConfigEntry<float> old = Config.Bind(definition, (float)target.DefaultValue);
            if (!Mathf.Approximately(old.Value, (float)target.DefaultValue))
            {
                target.Value = old.Value;
            }

            Config.Remove(definition);
            Config.Save();
        }
    }
}
