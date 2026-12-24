using System;
using System.Collections.Generic;
using Ginga.Core;

namespace Ginga.Godot.Presentation
{
    /// <summary>
    /// Identificadores dos presets traseiros em ordem crescente de afastamento (A → D → B → C).
    /// </summary>
    public enum CameraPresetId
    {
        A = 0, // Imersiva (proximidade, saque)
        D = 1, // Ginga (padrão)
        B = 2, // Clássica (dupla aberta)
        C = 3  // Tática (quadra completa)
    }

    /// <summary>
    /// Modos de operação do sistema de câmeras V2.
    /// </summary>
    public enum CameraViewMode
    {
        Manual = 0,
        Auto = 1,
        LateralReference = 2
    }

    public struct CameraPresetConfig
    {
        public CameraPresetId Id;
        public string Label;
        public float HeightM;
        public float BackOffsetM;
        public float PitchDeg;
        public float FovDeg;
        public string Use;
    }

    public struct LateralCameraConfig
    {
        public float PosX;
        public float PosY;
        public float PosZ;
        public float PitchDeg;
        public float FovDeg;
    }

    public sealed class CameraV2Config
    {
        public int Version { get; set; } = 1;
        public CameraPresetId DefaultPreset { get; set; } = CameraPresetId.D;
        public float CourtBacklineXM { get; set; } = 8.0f;
        public float MaxLateralPanM { get; set; } = 1.5f;
        public float SmoothTauS { get; set; } = 0.25f;
        public float SafeMarginPct { get; set; } = 0.06f;
        public float HudTopPx1080p { get; set; } = 76.0f;
        public float HudBottomPx1080p { get; set; } = 48.0f;
        public float ZoomRecoverDelayS { get; set; } = 0.5f;
        public float SafetyExtraZoomMax { get; set; } = 1.75f;
        public float SafetyZoomSpeedIn { get; set; } = 3.5f;
        public float SafetyZoomSpeedOut { get; set; } = 1.4f;
        public float MicroZoomMaxPct { get; set; } = 0.08f;
        public float MicroZoomInS { get; set; } = 0.12f;
        public float MicroZoomOutS { get; set; } = 0.22f;

        public CameraPresetConfig[] Presets { get; set; } = new[]
        {
            new CameraPresetConfig { Id = CameraPresetId.A, Label = "Imersiva", HeightM = 2.4f, BackOffsetM = 3.5f, PitchDeg = 14f, FovDeg = 60f, Use = "Proximidade, saque" },
            new CameraPresetConfig { Id = CameraPresetId.D, Label = "Ginga", HeightM = 4.0f, BackOffsetM = 5.0f, PitchDeg = 22f, FovDeg = 52f, Use = "Partida padrão" },
            new CameraPresetConfig { Id = CameraPresetId.B, Label = "Clássica", HeightM = 6.0f, BackOffsetM = 7.0f, PitchDeg = 27f, FovDeg = 50f, Use = "Dupla aberta" },
            new CameraPresetConfig { Id = CameraPresetId.C, Label = "Tática", HeightM = 14.0f, BackOffsetM = 5.0f, PitchDeg = 49f, FovDeg = 55f, Use = "Quadra completa" },
        };

        public LateralCameraConfig LateralReference { get; set; } = new LateralCameraConfig
        {
            PosX = 0f,
            PosY = 11.8f,
            PosZ = 13.8f,
            PitchDeg = 40f,
            FovDeg = 44f
        };

        public static CameraV2Config CreateDefault() => new CameraV2Config();

        /// <summary>
        /// Interpola continuamente entre presets vizinhos para zoom t ∈ [0, 3]
        /// (0=A, 1=D, 2=B, 3=C). Valores acima de 3 estendem além de C para segurança.
        /// </summary>
        public CameraPresetConfig Sample(float zoomT)
        {
            if (Presets == null || Presets.Length < 4)
                return CreateDefault().Presets[1];

            if (zoomT <= 0f)
                return Presets[0];

            if (zoomT >= 3f)
            {
                float extra = zoomT - 3f;
                var c = Presets[3];
                return new CameraPresetConfig
                {
                    Id = CameraPresetId.C,
                    Label = c.Label,
                    HeightM = c.HeightM + extra * 5.0f,
                    BackOffsetM = c.BackOffsetM + extra * 6.5f,
                    PitchDeg = Math.Min(62f, c.PitchDeg + extra * 6.0f),
                    FovDeg = Math.Min(62f, c.FovDeg + extra * 3.0f),
                    Use = c.Use
                };
            }

            int idx = Math.Min(2, (int)Math.Floor(zoomT));
            float frac = zoomT - idx;
            var p0 = Presets[idx];
            var p1 = Presets[idx + 1];

            return new CameraPresetConfig
            {
                Id = frac < 0.5f ? p0.Id : p1.Id,
                Label = frac < 0.5f ? p0.Label : p1.Label,
                HeightM = Lerp(p0.HeightM, p1.HeightM, frac),
                BackOffsetM = Lerp(p0.BackOffsetM, p1.BackOffsetM, frac),
                PitchDeg = Lerp(p0.PitchDeg, p1.PitchDeg, frac),
                FovDeg = Lerp(p0.FovDeg, p1.FovDeg, frac),
                Use = frac < 0.5f ? p0.Use : p1.Use
            };
        }

        public static float PresetToZoomT(CameraPresetId id) => (float)(int)id;

        public static CameraPresetId ZoomTToNearestPreset(float zoomT)
        {
            int clamped = (int)Math.Round(Math.Max(0f, Math.Min(3f, zoomT)));
            return (CameraPresetId)clamped;
        }

        private static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }

    public sealed class CameraV2LoadResult
    {
        public CameraV2Config Config { get; set; } = CameraV2Config.CreateDefault();
        public bool IsFallback { get; set; }
        public List<string> Warnings { get; } = new List<string>();
    }

    /// <summary>
    /// Loader puro C# para camera_v2.json usando Ginga.Core.MiniJson.
    /// </summary>
    public static class CameraV2ConfigLoader
    {
        public static CameraV2LoadResult LoadFromJson(string json)
        {
            var result = new CameraV2LoadResult();
            if (string.IsNullOrWhiteSpace(json))
            {
                result.IsFallback = true;
                result.Warnings.Add("JSON vazio em camera_v2.json; usando padrões D (Ginga).");
                return result;
            }

            try
            {
                if (!MiniJson.TryParse(json, out object rootObj, out string parseError) || rootObj is not Dictionary<string, object> root)
                {
                    result.IsFallback = true;
                    result.Warnings.Add($"JSON inválido em camera_v2.json ({parseError}); usando padrões.");
                    return result;
                }

                var cfg = CameraV2Config.CreateDefault();
                cfg.Version = GetInt(root, "version", cfg.Version);
                cfg.DefaultPreset = ParsePreset(GetString(root, "default_preset", "D"), CameraPresetId.D);
                cfg.CourtBacklineXM = GetFloat(root, "court_backline_x_m", cfg.CourtBacklineXM);
                cfg.MaxLateralPanM = GetFloat(root, "max_lateral_pan_m", cfg.MaxLateralPanM);
                cfg.SmoothTauS = Math.Max(0.02f, GetFloat(root, "smooth_tau_s", cfg.SmoothTauS));
                cfg.SafeMarginPct = Clamp(GetFloat(root, "safe_margin_pct", cfg.SafeMarginPct), 0.01f, 0.2f);
                cfg.HudTopPx1080p = Math.Max(0f, GetFloat(root, "hud_top_px_1080p", cfg.HudTopPx1080p));
                cfg.HudBottomPx1080p = Math.Max(0f, GetFloat(root, "hud_bottom_px_1080p", cfg.HudBottomPx1080p));
                cfg.ZoomRecoverDelayS = Math.Max(0f, GetFloat(root, "zoom_recover_delay_s", cfg.ZoomRecoverDelayS));
                cfg.SafetyExtraZoomMax = Math.Max(0f, GetFloat(root, "safety_extra_zoom_max", cfg.SafetyExtraZoomMax));
                cfg.SafetyZoomSpeedIn = Math.Max(0.5f, GetFloat(root, "safety_zoom_speed_in", cfg.SafetyZoomSpeedIn));
                cfg.SafetyZoomSpeedOut = Math.Max(0.2f, GetFloat(root, "safety_zoom_speed_out", cfg.SafetyZoomSpeedOut));
                cfg.MicroZoomMaxPct = Clamp(GetFloat(root, "micro_zoom_max_pct", cfg.MicroZoomMaxPct), 0f, 0.15f);
                cfg.MicroZoomInS = Math.Max(0.02f, GetFloat(root, "micro_zoom_in_s", cfg.MicroZoomInS));
                cfg.MicroZoomOutS = Math.Max(0.04f, GetFloat(root, "micro_zoom_out_s", cfg.MicroZoomOutS));

                if (root.TryGetValue("presets", out object presetsObj) && presetsObj is List<object> list)
                {
                    var parsed = new CameraPresetConfig[4];
                    var defaults = CameraV2Config.CreateDefault().Presets;
                    Array.Copy(defaults, parsed, 4);

                    foreach (var item in list)
                    {
                        if (item is not Dictionary<string, object> pDict)
                            continue;
                        string idStr = GetString(pDict, "id", "");
                        if (!TryParsePreset(idStr, out var id))
                            continue;
                        int idx = (int)id;
                        parsed[idx] = new CameraPresetConfig
                        {
                            Id = id,
                            Label = GetString(pDict, "label", defaults[idx].Label),
                            HeightM = GetFloat(pDict, "height_m", defaults[idx].HeightM),
                            BackOffsetM = GetFloat(pDict, "back_offset_m", defaults[idx].BackOffsetM),
                            PitchDeg = Clamp(GetFloat(pDict, "pitch_deg", defaults[idx].PitchDeg), 5f, 80f),
                            FovDeg = Clamp(GetFloat(pDict, "fov_deg", defaults[idx].FovDeg), 25f, 85f),
                            Use = GetString(pDict, "use", defaults[idx].Use)
                        };
                    }
                    cfg.Presets = parsed;
                }

                if (root.TryGetValue("lateral_reference", out object latObj) && latObj is Dictionary<string, object> lat)
                {
                    var d = cfg.LateralReference;
                    cfg.LateralReference = new LateralCameraConfig
                    {
                        PosX = GetFloat(lat, "pos_x", d.PosX),
                        PosY = GetFloat(lat, "pos_y", d.PosY),
                        PosZ = GetFloat(lat, "pos_z", d.PosZ),
                        PitchDeg = Clamp(GetFloat(lat, "pitch_deg", d.PitchDeg), 5f, 80f),
                        FovDeg = Clamp(GetFloat(lat, "fov_deg", d.FovDeg), 25f, 85f)
                    };
                }

                result.Config = cfg;
                return result;
            }
            catch (Exception ex)
            {
                result.IsFallback = true;
                result.Warnings.Add($"Erro ao ler camera_v2.json ({ex.Message}); usando padrões.");
                return result;
            }
        }

        private static bool TryParsePreset(string s, out CameraPresetId id)
        {
            switch ((s ?? "").Trim().ToUpperInvariant())
            {
                case "A": id = CameraPresetId.A; return true;
                case "D": id = CameraPresetId.D; return true;
                case "B": id = CameraPresetId.B; return true;
                case "C": id = CameraPresetId.C; return true;
                default: id = CameraPresetId.D; return false;
            }
        }

        private static CameraPresetId ParsePreset(string s, CameraPresetId fallback) =>
            TryParsePreset(s, out var id) ? id : fallback;

        private static float GetFloat(Dictionary<string, object> d, string key, float fallback)
        {
            if (d.TryGetValue(key, out object v) && v != null)
            {
                if (v is double dv) return (float)dv;
                if (v is float fv) return fv;
                if (v is long lv) return lv;
                if (v is int iv) return iv;
                if (float.TryParse(v.ToString(), System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out float parsed))
                    return parsed;
            }
            return fallback;
        }

        private static int GetInt(Dictionary<string, object> d, string key, int fallback)
        {
            if (d.TryGetValue(key, out object v) && v != null)
            {
                if (v is long lv) return (int)lv;
                if (v is int iv) return iv;
                if (v is double dv) return (int)Math.Round(dv);
                if (int.TryParse(v.ToString(), out int parsed))
                    return parsed;
            }
            return fallback;
        }

        private static string GetString(Dictionary<string, object> d, string key, string fallback)
        {
            if (d.TryGetValue(key, out object v) && v is string s)
                return s;
            return fallback;
        }

        private static float Clamp(float v, float min, float max) => Math.Max(min, Math.Min(max, v));
    }

    /// <summary>
    /// Conversão de eixos de controle humano conforme a orientação da câmera ativa (GA-06 seção 3).
    /// Aplicada antes de gravar InputFrame; Ginga.Core e IA mantêm sempre eixos lógicos.
    /// </summary>
    public static class CameraInputMapper
    {
        public static Vec2 ToCoreMove(Vec2 screenRightForward, CameraViewMode mode, TeamSide teamSide = TeamSide.Left)
        {
            if (mode == CameraViewMode.LateralReference)
                return screenRightForward;

            float right = screenRightForward.X;
            float forward = screenRightForward.Y;

            // Traseira em X negativo: olhar de -X para +X => core(frente, -direita)
            if (teamSide == TeamSide.Left)
                return new Vec2(forward, -right);

            // Extremidade oposta (+X): inverter ambos os sinais => core(-frente, +direita)
            return new Vec2(-forward, right);
        }
    }
}
