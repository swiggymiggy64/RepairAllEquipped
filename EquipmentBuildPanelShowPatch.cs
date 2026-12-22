using System;
using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace RepairAllEquipped
{
    /// <summary>
    /// Adds the Repair All controls whenever the character screen's equipment build panel is shown.
    /// </summary>
    public class EquipmentBuildPanelShowPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(EquipmentBuildPanel), "Show");
        }

        [PatchPostfix]
        public static void Postfix(EquipmentBuildPanel __instance, InventoryEquipment inventoryEquipment, Profile profile)
        {
            try
            {
                // The hideout mannequin screen reuses this panel - no repair button there.
                if (__instance.GetComponentInParent<HideoutMannequinEquipmentScreen>(true) != null)
                {
                    return;
                }

                RepairAllControls.GetOrCreate(__instance)?.Bind(inventoryEquipment, profile);
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"Could not add the Repair All button: {ex}");
            }
        }
    }
}
