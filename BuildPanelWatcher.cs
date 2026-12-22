using System;
using UnityEngine;

namespace RepairAllEquipped
{
    /// <summary>
    /// Lives on the equipment build panel and shows/hides the Repair All controls along with it
    /// (the controls are parented elsewhere, so they don't follow the panel's visibility on their own).
    /// </summary>
    public class BuildPanelWatcher : MonoBehaviour
    {
        public RepairAllControls Controls;

        public BuildPanelWatcher(IntPtr pointer) : base(pointer)
        {
        }

        private void OnEnable()
        {
            if (Controls != null)
            {
                Controls.SetVisible(true);
            }
        }

        private void OnDisable()
        {
            if (Controls != null)
            {
                Controls.SetVisible(false);
            }
        }
    }
}
