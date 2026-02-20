using EMF;
using RimWorld;

namespace Rimsouled
{
    public enum AdvancementType
    {
        FOUNDATION,
        COPPER,
        IRON,
        JADE,
        LOW_GOLD,
        GOLD,
        HIGH_GOLD,
        TRUE_GOLD,
        UNDERLORD,
        HERALD,
        SAGE
    }
    [DefOf]
    public static class RimsouledDefOf
    {
        public static AbilityResourceDef Rimsouled_PureMadra;

        public static StatDef Stat_Madra;
        public static StatDef Stat_MadraRegen;
        public static StatDef Stat_MadraCyclingEfficiency;
        public static StatDef Stat_MadraCostFactor;
        public static StatDef Stat_WayChannelSpeed;
        public static StatDef Stat_Authority;


        public static AdvancementStageDef Rimsouled_Foundation;
        public static AdvancementStageDef Rimsouled_Copper;
        public static AdvancementStageDef Rimsouled_Iron;
        public static AdvancementStageDef Rimsouled_Jade;

        public static AdvancementStageDef Rimsouled_LowGold;
        public static AdvancementStageDef Rimsouled_Gold;
        public static AdvancementStageDef Rimsouled_HighGold;
        public static AdvancementStageDef Rimsouled_TrueGold;

        public static AdvancementStageDef Rimsouled_Underlord;
        public static AdvancementStageDef Rimsouled_Herald;
        public static AdvancementStageDef Rimsouled_Sage;
    }
}
