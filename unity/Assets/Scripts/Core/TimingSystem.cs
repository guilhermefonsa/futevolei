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
            int touchNumber = 1)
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
                gain += cfg.GingaSuperDefenseBonus;

            // Vertical Slice Blessing: Peito de Aço (Nv. 1: +6 Ginga on Perfect 1st touch)
            if (blessing == BlessingId.PeitoDeAco && touchNumber == 1 && grade == TimingGrade.Perfect)
                gain += 6;

            return gain;
        }
    }
}
