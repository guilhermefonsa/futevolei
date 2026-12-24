using System;
using System.Collections.Generic;

namespace Ginga.Core
{
    /// <summary>
    /// Carregador e validador explícito para godot/data/configs/archetypes_builds.json.
    /// Nunca lança exceção em entrada inválida: retorna IsFallback = true com Errors detalhados.
    /// </summary>
    public static class ArchetypesBuildsLoader
    {
        private static readonly HashSet<string> ValidBlessingSlots = new HashSet<string>(StringComparer.Ordinal)
        {
            "reception", "set", "attack", "dive"
        };

        private static readonly HashSet<string> KnownArchetypeIds = new HashSet<string>(StringComparer.Ordinal)
        {
            "malandro_orla", "capoeirista"
        };

        private static readonly HashSet<string> KnownBlessingIds = new HashSet<string>(StringComparer.Ordinal)
        {
            "bl_rec_01", "bl_set_01", "bl_atk_01", "bl_div_01"
        };

        public static ConfigLoadResult<ArchetypesBuildsConfig> LoadFromJson(string json, CoreConfig safetyCaps = null)
        {
            var errors = new List<string>();
            var warnings = new List<string>();

            if (!MiniJson.TryParse(json, out object rootObj, out string parseError))
            {
                errors.Add(parseError ?? "Failed to parse archetypes_builds JSON.");
                return Fallback(errors, warnings);
            }

            if (!(rootObj is Dictionary<string, object> root))
            {
                errors.Add("Root JSON value must be an object.");
                return Fallback(errors, warnings);
            }

            var archetypes = ParseArchetypes(root, safetyCaps, errors, warnings);
            var superMoves = ParseSuperMoves(root, errors);
            var blessings = ParseBlessings(root, errors, warnings);

            // Minimum required IDs
            bool hasMalandro = false;
            bool hasCapoeirista = false;
            foreach (var a in archetypes)
            {
                if (a.Id == "malandro_orla") hasMalandro = true;
                else if (a.Id == "capoeirista") hasCapoeirista = true;
            }
            if (!hasMalandro) errors.Add("archetypes: missing required archetype id 'malandro_orla'.");
            if (!hasCapoeirista) errors.Add("archetypes: missing required archetype id 'capoeirista'.");

            bool hasSharkAttack = false;
            foreach (var s in superMoves)
            {
                if (s.Id == "shark_attack_meteoro") hasSharkAttack = true;
            }
            if (!hasSharkAttack) errors.Add("super_moves: missing required super move id 'shark_attack_meteoro'.");

            if (errors.Count > 0)
                return Fallback(errors, warnings);

            return new ConfigLoadResult<ArchetypesBuildsConfig>(
                new ArchetypesBuildsConfig(archetypes, superMoves, blessings),
                isFallback: false,
                errors: errors,
                warnings: warnings);
        }

        private static ConfigLoadResult<ArchetypesBuildsConfig> Fallback(List<string> errors, List<string> warnings)
        {
            return new ConfigLoadResult<ArchetypesBuildsConfig>(
                ArchetypesBuildsConfig.CreateDefault(),
                isFallback: true,
                errors: errors,
                warnings: warnings);
        }

        private static List<ArchetypeDefinition> ParseArchetypes(
            Dictionary<string, object> root,
            CoreConfig safetyCaps,
            List<string> errors,
            List<string> warnings)
        {
            var result = new List<ArchetypeDefinition>();
            if (!TryGetNonEmptyArray(root, "archetypes", errors, out var arr))
                return result;

            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            var seenSpecialIds = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < arr.Count; i++)
            {
                string path = $"archetypes[{i}]";
                if (!(arr[i] is Dictionary<string, object> obj))
                {
                    errors.Add($"{path}: expected object.");
                    continue;
                }

                string id = ReadRequiredString(obj, "id", path, errors);
                string name = ReadRequiredString(obj, "name", path, errors);
                if (id != null)
                {
                    if (!seenIds.Add(id))
                        errors.Add($"{path}.id: duplicate archetype id '{id}'.");
                    else if (!KnownArchetypeIds.Contains(id))
                        warnings.Add($"{path}.id: archetype '{id}' has no ArchetypeId enum mapping yet.");
                }

                int unlockCost = ReadRequiredInt(obj, "unlock_cost_stars", path, min: 0, errors);

                var mods = new ArchetypeModifiers();
                if (!TryGetObject(obj, "modifiers", path, errors, out var modObj))
                {
                    // error already recorded
                }
                else
                {
                    string modPath = $"{path}.modifiers";
                    mods.MoveSpeedMult = ReadPositiveFloat(modObj, "move_speed_mult", modPath, errors);
                    mods.MagnusMult = ReadPositiveFloat(modObj, "magnus_mult", modPath, errors);
                    mods.PerfectWindowMult = ReadPositiveFloat(modObj, "perfect_window_mult", modPath, errors);
                    mods.PeixinhoCooldownMult = ReadPositiveFloat(modObj, "peixinho_cooldown_mult", modPath, errors);
                    mods.PeixinhoReachMult = ReadPositiveFloat(modObj, "peixinho_reach_mult", modPath, errors);

                    if (safetyCaps != null)
                    {
                        mods.MoveSpeedMult = ClampWithWarning(
                            mods.MoveSpeedMult,
                            safetyCaps.MoveSpeedMultMin,
                            safetyCaps.MoveSpeedMultMax,
                            $"{modPath}.move_speed_mult",
                            warnings);
                        mods.PerfectWindowMult = ClampWithWarning(
                            mods.PerfectWindowMult,
                            safetyCaps.PerfectWindowMultMin,
                            safetyCaps.PerfectWindowMultMax,
                            $"{modPath}.perfect_window_mult",
                            warnings);
                    }
                }

                var special = new SpecialDefinition();
                if (TryGetObject(obj, "special", path, errors, out var specObj))
                {
                    string specPath = $"{path}.special";
                    special.Id = ReadRequiredString(specObj, "id", specPath, errors) ?? "";
                    if (!string.IsNullOrEmpty(special.Id) && !seenSpecialIds.Add(special.Id))
                        errors.Add($"{specPath}.id: duplicate special id '{special.Id}'.");

                    special.CooldownS = ReadFloatInRange(specObj, "cooldown_s", specPath, 0f, 60f, minInclusive: false, maxInclusive: true, errors);

                    if (specObj.ContainsKey("post_net_delay_ms"))
                        special.PostNetDelayMs = ReadRequiredInt(specObj, "post_net_delay_ms", specPath, min: 0, errors);
                    if (specObj.ContainsKey("lateral_shift_m"))
                        special.LateralShiftM = ReadNonNegativeFloat(specObj, "lateral_shift_m", specPath, errors);
                    if (specObj.ContainsKey("max_intercept_z_m"))
                        special.MaxInterceptZM = ReadPositiveFloat(specObj, "max_intercept_z_m", specPath, errors);
                    if (specObj.ContainsKey("spike_speed_mult"))
                        special.SpikeSpeedMult = ReadPositiveFloat(specObj, "spike_speed_mult", specPath, errors);
                }

                result.Add(new ArchetypeDefinition
                {
                    Id = id ?? "",
                    Name = name ?? "",
                    UnlockCostStars = unlockCost,
                    Modifiers = mods,
                    Special = special
                });
            }

            return result;
        }

        private static List<SuperMoveDefinition> ParseSuperMoves(
            Dictionary<string, object> root,
            List<string> errors)
        {
            var result = new List<SuperMoveDefinition>();
            if (!TryGetNonEmptyArray(root, "super_moves", errors, out var arr))
                return result;

            var seenIds = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < arr.Count; i++)
            {
                string path = $"super_moves[{i}]";
                if (!(arr[i] is Dictionary<string, object> obj))
                {
                    errors.Add($"{path}: expected object.");
                    continue;
                }

                string id = ReadRequiredString(obj, "id", path, errors);
                string name = ReadRequiredString(obj, "name", path, errors);
                if (id != null && !seenIds.Add(id))
                    errors.Add($"{path}.id: duplicate super move id '{id}'.");

                int gingaCost = ReadRequiredInt(obj, "ginga_cost", path, min: 1, errors);
                float speedMult = ReadPositiveFloat(obj, "speed_mult", path, errors);
                int hitstopMs = ReadRequiredInt(obj, "hitstop_ms", path, min: 0, errors);
                float craterRadius = ReadPositiveFloat(obj, "crater_radius_m", path, errors);
                float craterDuration = ReadNonNegativeFloat(obj, "crater_duration_s", path, errors);
                float craterSlow = ReadFloatInRange(obj, "crater_slow_mult", path, 0f, 1.0f, minInclusive: false, maxInclusive: true, errors);
                int heroicBonus = ReadRequiredInt(obj, "heroic_defense_ginga_bonus", path, min: 0, errors);

                result.Add(new SuperMoveDefinition
                {
                    Id = id ?? "",
                    Name = name ?? "",
                    GingaCost = gingaCost,
                    SpeedMult = speedMult,
                    HitstopMs = hitstopMs,
                    CraterRadiusM = craterRadius,
                    CraterDurationS = craterDuration,
                    CraterSlowMult = craterSlow,
                    HeroicDefenseGingaBonus = heroicBonus
                });
            }

            return result;
        }

        private static List<BlessingDefinition> ParseBlessings(
            Dictionary<string, object> root,
            List<string> errors,
            List<string> warnings)
        {
            var result = new List<BlessingDefinition>();
            if (!TryGetNonEmptyArray(root, "vertical_slice_blessings", errors, out var arr))
                return result;

            var seenIds = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < arr.Count; i++)
            {
                string path = $"vertical_slice_blessings[{i}]";
                if (!(arr[i] is Dictionary<string, object> obj))
                {
                    errors.Add($"{path}: expected object.");
                    continue;
                }

                string id = ReadRequiredString(obj, "id", path, errors);
                string slot = ReadRequiredString(obj, "slot", path, errors);
                string name = ReadRequiredString(obj, "name", path, errors);

                if (id != null)
                {
                    if (!seenIds.Add(id))
                        errors.Add($"{path}.id: duplicate blessing id '{id}'.");
                    else if (!KnownBlessingIds.Contains(id))
                        warnings.Add($"{path}.id: blessing '{id}' has no BlessingId enum mapping yet.");
                }

                if (slot != null && !ValidBlessingSlots.Contains(slot))
                    errors.Add($"{path}.slot: invalid slot '{slot}'. Expected one of: reception, set, attack, dive.");

                var def = new BlessingDefinition
                {
                    Id = id ?? "",
                    Slot = slot ?? "",
                    Name = name ?? ""
                };

                if (obj.ContainsKey("extra_ginga_on_perfect_reception"))
                    def.ExtraGingaOnPerfectReception = ReadLevelArray(obj, "extra_ginga_on_perfect_reception", path, min: 0f, max: float.MaxValue, minInclusive: true, errors);
                if (obj.ContainsKey("third_touch_speed_mult"))
                    def.ThirdTouchSpeedMult = ReadLevelArray(obj, "third_touch_speed_mult", path, min: 0f, max: float.MaxValue, minInclusive: false, errors);
                if (obj.ContainsKey("knockback_m"))
                    def.KnockbackM = ReadLevelArray(obj, "knockback_m", path, min: 0f, max: float.MaxValue, minInclusive: true, errors);
                if (obj.ContainsKey("reach_mult"))
                    def.ReachMult = ReadLevelArray(obj, "reach_mult", path, min: 0f, max: float.MaxValue, minInclusive: false, errors);
                if (obj.ContainsKey("recovery_reduction_mult"))
                    def.RecoveryReductionMult = ReadLevelArray(obj, "recovery_reduction_mult", path, min: 0f, max: 1.0f, minInclusive: false, errors);

                result.Add(def);
            }

            return result;
        }

        private static bool TryGetNonEmptyArray(Dictionary<string, object> parent, string key, List<string> errors, out List<object> array)
        {
            array = null;
            if (!parent.TryGetValue(key, out object val))
            {
                errors.Add($"{key}: missing required array.");
                return false;
            }
            if (!(val is List<object> list))
            {
                errors.Add($"{key}: expected array.");
                return false;
            }
            if (list.Count == 0)
            {
                errors.Add($"{key}: array must not be empty.");
                return false;
            }
            array = list;
            return true;
        }

        private static bool TryGetObject(Dictionary<string, object> parent, string key, string path, List<string> errors, out Dictionary<string, object> obj)
        {
            obj = null;
            if (!parent.TryGetValue(key, out object val))
            {
                errors.Add($"{path}.{key}: missing required object.");
                return false;
            }
            if (!(val is Dictionary<string, object> dict))
            {
                errors.Add($"{path}.{key}: expected object.");
                return false;
            }
            obj = dict;
            return true;
        }

        private static string ReadRequiredString(Dictionary<string, object> obj, string key, string path, List<string> errors)
        {
            if (!obj.TryGetValue(key, out object val) || !(val is string s))
            {
                errors.Add($"{path}.{key}: missing or invalid string.");
                return null;
            }
            if (string.IsNullOrWhiteSpace(s))
            {
                errors.Add($"{path}.{key}: string must not be empty or whitespace.");
                return null;
            }
            return s;
        }

        private static bool TryReadFiniteDouble(Dictionary<string, object> obj, string key, string path, List<string> errors, out double number)
        {
            number = 0;
            if (!obj.TryGetValue(key, out object val) || !(val is double d))
            {
                errors.Add($"{path}.{key}: missing or invalid number.");
                return false;
            }
            if (double.IsNaN(d) || double.IsInfinity(d))
            {
                errors.Add($"{path}.{key}: number must be finite.");
                return false;
            }
            number = d;
            return true;
        }

        private static int ReadRequiredInt(Dictionary<string, object> obj, string key, string path, int min, List<string> errors)
        {
            if (!TryReadFiniteDouble(obj, key, path, errors, out double d))
                return min;
            if (Math.Floor(d) != d || d < int.MinValue || d > int.MaxValue)
            {
                errors.Add($"{path}.{key}: expected integer, got {d}.");
                return min;
            }
            int v = (int)d;
            if (v < min)
                errors.Add($"{path}.{key}: value {v} must be >= {min}.");
            return v;
        }

        private static float ReadPositiveFloat(Dictionary<string, object> obj, string key, string path, List<string> errors)
        {
            if (!TryReadFiniteDouble(obj, key, path, errors, out double d))
                return 1.0f;
            float f = (float)d;
            if (!IsFinite(f) || f <= 0f)
                errors.Add($"{path}.{key}: value {d} must be finite and > 0.");
            return f;
        }

        private static float ReadNonNegativeFloat(Dictionary<string, object> obj, string key, string path, List<string> errors)
        {
            if (!TryReadFiniteDouble(obj, key, path, errors, out double d))
                return 0f;
            float f = (float)d;
            if (!IsFinite(f) || f < 0f)
                errors.Add($"{path}.{key}: value {d} must be finite and >= 0.");
            return f;
        }

        private static float ReadFloatInRange(
            Dictionary<string, object> obj,
            string key,
            string path,
            float min,
            float max,
            bool minInclusive,
            bool maxInclusive,
            List<string> errors)
        {
            if (!TryReadFiniteDouble(obj, key, path, errors, out double d))
                return min;
            float f = (float)d;
            bool minOk = minInclusive ? f >= min : f > min;
            bool maxOk = maxInclusive ? f <= max : f < max;
            if (!IsFinite(f) || !minOk || !maxOk)
            {
                string minOp = minInclusive ? ">=" : ">";
                string maxOp = maxInclusive ? "<=" : "<";
                errors.Add($"{path}.{key}: value {d} must be finite, {minOp} {min} and {maxOp} {max}.");
            }
            return f;
        }

        private static float[] ReadLevelArray(
            Dictionary<string, object> obj,
            string key,
            string path,
            float min,
            float max,
            bool minInclusive,
            List<string> errors)
        {
            if (!obj.TryGetValue(key, out object val) || !(val is List<object> list))
            {
                errors.Add($"{path}.{key}: expected array of 3 numbers.");
                return null;
            }
            if (list.Count != 3)
            {
                errors.Add($"{path}.{key}: expected exactly 3 level values, got {list.Count}.");
                return null;
            }

            var values = new float[3];
            for (int i = 0; i < 3; i++)
            {
                if (!(list[i] is double d) || double.IsNaN(d) || double.IsInfinity(d))
                {
                    errors.Add($"{path}.{key}[{i}]: expected finite number.");
                    continue;
                }
                float f = (float)d;
                bool minOk = minInclusive ? f >= min : f > min;
                if (!IsFinite(f) || !minOk || f > max)
                {
                    string op = minInclusive ? ">=" : ">";
                    errors.Add($"{path}.{key}[{i}]: value {d} out of valid range ({op} {min} and <= {max}).");
                }
                values[i] = f;
            }

            return values;
        }

        private static float ClampWithWarning(float value, float min, float max, string path, List<string> warnings)
        {
            if (!IsFinite(value))
                return value;
            if (value < min)
            {
                warnings.Add($"{path}: value {value} below safety cap {min}; clamped.");
                return min;
            }
            if (value > max)
            {
                warnings.Add($"{path}: value {value} above safety cap {max}; clamped.");
                return max;
            }
            return value;
        }

        private static bool IsFinite(float f) => !float.IsNaN(f) && !float.IsInfinity(f);
    }
}
