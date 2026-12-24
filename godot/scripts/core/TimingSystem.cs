using System;

namespace Ginga.Core
{
    /// <summary>
    /// Evaluates Timing Ring precision (±65 / ±165 / ±280 ms) and Barra de Ginga rewards.
    /// </summary>
    public static class TimingSystem
    {
        public static TimingGrade Evaluate(float timeDeltaMs, CoreConfig cfg, float perfectWindowMult = 1.0f)
        {
            float absMs = Math.Abs(timeDeltaMs);
            float clampedMult = Vec3.Clamp(perfectWindowMult, cfg.PerfectWindowMultMin, cfg.PerfectWindowMultMax);
            float perfectLimit = cfg.PerfectWindowMs * clampedMult;

            if (absMs <= perfectLimit) return TimingGrade.Perfect;
            if (absMs <= cfg.GoodWindowMs) return TimingGrade.Good;
            if (absMs <= cfg.PoorWindowMs) return TimingGrade.Poor;
            return TimingGrade.Miss;
        }

        public static int ComputeGingaGain(
            TimingGrade grade,
            CoreConfig cfg,
            bool isThirdTouchPerfectChain,
            bool isHeroicSuperDefense,
            BlessingId blessing = BlessingId.None,
            int touchNumber = 1,
            ArchetypesBuildsConfig buildsConfig = null)
        {
            int gain = grade switch
            {
                TimingGrade.Perfect => cfg.GingaPerfectGain,
                TimingGrade.Good => cfg.GingaGoodGain,
                TimingGrade.Poor => cfg.GingaPoorGain,
                _ => 0
            };

            if (isThirdTouchPerfectChain)
                gain += cfg.GingaCombo3PerfectBonus;

            if (isHeroicSuperDefense)
            {
                int heroicBonus = buildsConfig?.DefaultSharkAttack?.HeroicDefenseGingaBonus ?? cfg.GingaSuperDefenseBonus;
                gain += heroicBonus;
            }

            // Vertical Slice Blessing: Peito de Aço (Nv. 1 default from buildsConfig)
            if (blessing == BlessingId.PeitoDeAco && touchNumber == 1 && grade == TimingGrade.Perfect)
            {
                float extra = buildsConfig?.GetBlessing(BlessingId.PeitoDeAco)?.GetExtraGinga(1, 6f) ?? 6f;
                gain += (int)Math.Round(extra);
            }

            return gain;
        }
    }
}
