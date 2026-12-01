// ============================================================
// Клас: SortingLayerNames
// Відповідальність: назви Sorting Layers проєкту в одному місці (runtime): Ground, Decor, Buildings, Units, Air, Vfx, WorldUI.
// Хто викликає / від чого залежить: UnitFactory (спрайти юнітів/снарядів), ArenaBootstrapper, SortingLayerSetup (створює ці шари в TagManager).
// Ключові правила GDD: — (порядок шарів задано тікетом E1-T4).
// ============================================================
namespace ArcaneTowers.Core
{
    public static class SortingLayerNames
    {
        public const string Ground = "Ground";
        public const string Decor = "Decor";
        public const string Buildings = "Buildings";
        public const string Units = "Units";
        public const string Air = "Air";
        public const string Vfx = "Vfx";
        public const string WorldUI = "WorldUI";
    }
}
