using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Ginga.Core
{
    /// <summary>
    /// Zero-dependency deterministic loader for godot/data/configs/physics_core.json.
    /// Keeps Ginga.Core strictly pure netstandard2.1 with no external packages.
    /// </summary>
    public static class CoreConfigLoader
    {
        private static readonly Regex KeyValueRegex = new Regex(
            "\"(?<key>[a-zA-Z0-9_]+)\"\\s*:\\s*(?<val>true|false|-?[0-9]+(?:\\.[0-9]+)?)",
            RegexOptions.Compiled);

        public static CoreConfig LoadFromJson(string json)
        {
            var cfg = new CoreConfig();
            if (string.IsNullOrWhiteSpace(json))
                return cfg;

            foreach (Match m in KeyValueRegex.Matches(json))
            {
                string key = m.Groups["key"].Value;
                string raw = m.Groups["val"].Value;

                if (raw == "true" || raw == "false")
                {
                    bool b = raw == "true";
                    if (key == "win_by_two") cfg.WinByTwo = b;
                    continue;
                }

                if (!float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out float f))
                    continue;

                int i = (int)Math.Round(f);
                switch (key)
                {
                    case "fixed_step_hz": cfg.FixedStepHz = Math.Max(30, i); break;
                    case "length_x_m": cfg.CourtHalfLengthX = f * 0.5f; break;
                    case "width_y_m": cfg.CourtHalfWidthY = f * 0.5f; break;
                    case "net_height_m": cfg.NetHeightZ = f; break;
                    case "net_tape_thickness_m": cfg.NetTapeThickness = f; break;
                    case "radius_m": cfg.BallRadius = f; break;
                    case "gravity_m_s2": cfg.Gravity = f; break;
                    case "air_drag_coeff": cfg.AirDragCoeff = f; break;
                    case "magnus_coeff": cfg.MagnusCoeff = f; break;
                    case "net_tape_restitution": cfg.NetTapeRestitution = f; break;
                    case "sand_bounce_restitution": cfg.SandBounceRestitution = f; break;
                    case "max_speed_normal_m_s": cfg.MaxBallSpeedNormal = f; break;
                    case "max_speed_super_m_s": cfg.MaxBallSpeedSuper = f; break;
                    case "perfect": cfg.PerfectWindowMs = f; break;
                    case "good": cfg.GoodWindowMs = f; break;
                    case "poor": cfg.PoorWindowMs = f; break;
                    case "max": cfg.GingaMax = i; break;
                    case "perfect_gain": cfg.GingaPerfectGain = i; break;
                    case "good_gain": cfg.GingaGoodGain = i; break;
                    case "poor_gain": cfg.GingaPoorGain = i; break;
                    case "combo_3_perfect_bonus": cfg.GingaCombo3PerfectBonus = i; break;
                    case "super_defense_bonus": cfg.GingaSuperDefenseBonus = i; break;
                    case "points_to_win_set": cfg.PointsToWinSet = i; break;
                    case "point_cap": cfg.PointCap = i; break;
                    case "max_touches_per_side": cfg.MaxTouchesPerSide = i; break;
                    case "same_player_touch_lock_ms": cfg.SamePlayerTouchLockMs = i; break;
                    case "move_max_speed_m_s": cfg.MoveMaxSpeed = f; break;
                    case "sand_accel_m_s2": cfg.SandAccel = f; break;
                    case "sand_decel_m_s2": cfg.SandDecel = f; break;
                    case "touch_reach_m": cfg.TouchReach = f; break;
                    case "peixinho_reach_m": cfg.PeixinhoReach = f; break;
                    case "peixinho_speed_m_s": cfg.PeixinhoSpeed = f; break;
                    case "peixinho_duration_ms": cfg.PeixinhoDurationS = f / 1000f; break;
                    case "peixinho_recovery_ms": cfg.PeixinhoRecoveryS = f / 1000f; break;
                    case "peixinho_cooldown_s": cfg.PeixinhoCooldownS = f; break;
                    case "move_speed_mult_min": cfg.MoveSpeedMultMin = f; break;
                    case "move_speed_mult_max": cfg.MoveSpeedMultMax = f; break;
                    case "perfect_window_mult_min": cfg.PerfectWindowMultMin = f; break;
                    case "perfect_window_mult_max": cfg.PerfectWindowMultMax = f; break;
                    case "peixinho_min_cooldown_s": cfg.PeixinhoMinCooldownS = f; break;
                    case "max_extra_sand_bounce_per_set": cfg.MaxExtraSandBouncePerSet = i; break;
                }
            }

            return cfg;
        }
    }
}
