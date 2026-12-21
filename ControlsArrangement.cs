using System.ComponentModel;

namespace RepairAllEquipped
{
    /// <summary>How the REPAIR ALL button, the KITS box and the trader list are laid out.</summary>
    public enum ControlsArrangement
    {
        [Description("One row")]
        OneRow,

        [Description("Two rows")]
        TwoRows,

        [Description("Column")]
        Column
    }
}
