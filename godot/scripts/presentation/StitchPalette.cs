using Godot;

namespace Ginga.Godot.Presentation
{
    /// <summary>
    /// Paleta oficial do Design System "Ginga na Areia" (docs/STITCH_DESIGN.md).
    /// </summary>
    public static class StitchPalette
    {
        // Superfície / Base (crepuscular / madeira escura)
        public static readonly Color SurfaceDark = new Color("151120");
        public static readonly Color SurfacePanel = new Color("211b31");

        // Primária (Coral Pôr-do-Sol)
        public static readonly Color CoralPrimary = new Color("ff5e3a");
        public static readonly Color CoralSoft = new Color("ffb4a3");

        // Secundária (Areia Dourada)
        public static readonly Color SandGold = new Color("e5c278");
        public static readonly Color SandLight = new Color("f4dca4");
        public static readonly Color SandCrater = new Color("9d7740");

        // Terciária (Turquesa Oceano)
        public static readonly Color OceanTurquoise = new Color("84d2e4");
        public static readonly Color OceanDeep = new Color("2a7b96");

        // Feedback de Timing
        public static readonly Color TimingPerfect = new Color("ffe169");
        public static readonly Color TimingGood = new Color("84d2e4");
        public static readonly Color TimingPoor = new Color("ff5e3a");
        public static readonly Color WhiteLine = new Color("fff7e6");
    }
}
