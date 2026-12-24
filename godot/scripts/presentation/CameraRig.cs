using System;
using Ginga.Core;
using Godot;

namespace Ginga.Godot.Presentation
{
    /// <summary>
    /// Controlador central de transformação da Camera3D (GA-06):
    /// - Presets traseiros A (Imersiva), D (Ginga), B (Clássica), C (Tática) em camera_v2.json
    /// - Modo Auto por fase do rally (saque A, recepção B, levantamento/ataque D, defesa aberta C)
    /// - Referência lateral original alternável apenas entre pontos
    /// - Pan lateral suavizado (±1,5m) centrado na dupla local
    /// - Proteção dinâmica de enquadramento (margem 6% + área do HUD, abrindo além de C se preciso)
    /// - Micro-zoom limitado à folga disponível e screen shake aditivo aplicado por último
    /// - Preferências persistentes em user://camera.cfg e modo Movimento Reduzido
    /// </summary>
    public partial class CameraRig : Node3D
    {
        private const string ConfigJsonPath = "res://data/configs/camera_v2.json";
        private const string PrefsPath = "user://camera.cfg";
        private const string PrefsSection = "camera";

        public CameraV2Config Config { get; private set; } = CameraV2Config.CreateDefault();
        public CameraViewMode Mode { get; private set; } = CameraViewMode.Manual;
        public CameraPresetId CurrentPreset => CameraV2Config.ZoomTToNearestPreset(_requestedZoomT);
        public bool ReducedMotion { get; private set; } = false;
        public bool ScreenShakeEnabled { get; private set; } = true;
        public TeamSide LocalTeamSide { get; set; } = TeamSide.Left;

        private Camera3D _camera;
        private float _requestedZoomT = 1.0f; // D = 1.0
        private float _activeZoomT = 1.0f;
        private float _safetyExtraZoom = 0f;
        private float _slackTimerS = 0f;
        private float _currentLateralPan = 0f;

        private float _microZoomTimer = 0f;
        private float _microZoomPeak = 0f;
        private float _shakeTimer = 0f;
        private float _shakeIntensity = 0f;

        public void Initialize(Camera3D camera)
        {
            _camera = camera;
            LoadJsonConfig();
            LoadPreferences();
            _activeZoomT = _requestedZoomT;
            ApplyCameraTransform(0f);
        }

        private void LoadJsonConfig()
        {
            if (!FileAccess.FileExists(ConfigJsonPath))
            {
                GD.PushWarning($"[CameraRig] '{ConfigJsonPath}' não encontrado; usando presets padrão.");
                Config = CameraV2Config.CreateDefault();
                return;
            }

            string json = FileAccess.GetFileAsString(ConfigJsonPath);
            var loaded = CameraV2ConfigLoader.LoadFromJson(json);
            foreach (string w in loaded.Warnings)
                GD.PushWarning($"[CameraRig] {w}");

            Config = loaded.Config;
            _requestedZoomT = CameraV2Config.PresetToZoomT(Config.DefaultPreset);
        }

        private void LoadPreferences()
        {
            var cfg = new ConfigFile();
            Error err = cfg.Load(PrefsPath);
            if (err != Error.Ok)
            {
                _requestedZoomT = CameraV2Config.PresetToZoomT(Config.DefaultPreset);
                Mode = CameraViewMode.Manual;
                ReducedMotion = false;
                ScreenShakeEnabled = true;
                return;
            }

            try
            {
                int modeInt = (int)cfg.GetValue(PrefsSection, "mode", (int)CameraViewMode.Manual);
                float zoomT = (float)cfg.GetValue(PrefsSection, "zoom_t", (double)CameraV2Config.PresetToZoomT(Config.DefaultPreset));
                bool reduced = (bool)cfg.GetValue(PrefsSection, "reduced_motion", false);
                bool shake = (bool)cfg.GetValue(PrefsSection, "screen_shake", true);

                if (modeInt < 0 || modeInt > 2 || float.IsNaN(zoomT) || float.IsInfinity(zoomT))
                {
                    GD.PushWarning("[CameraRig] Preferências inválidas em user://camera.cfg; restaurando D.");
                    RestoreDefaultD();
                    return;
                }

                Mode = (CameraViewMode)modeInt;
                _requestedZoomT = Mathf.Clamp(zoomT, 0f, 3f);
                ReducedMotion = reduced;
                ScreenShakeEnabled = shake;
                if (ReducedMotion && Mode == CameraViewMode.Auto)
                    Mode = CameraViewMode.Manual;
            }
            catch (Exception ex)
            {
                GD.PushWarning($"[CameraRig] Falha ao ler user://camera.cfg ({ex.Message}); restaurando D.");
                RestoreDefaultD();
            }
        }

        private void RestoreDefaultD()
        {
            Mode = CameraViewMode.Manual;
            _requestedZoomT = CameraV2Config.PresetToZoomT(CameraPresetId.D);
            _safetyExtraZoom = 0f;
            SavePreferences();
        }

        private void SavePreferences()
        {
            var cfg = new ConfigFile();
            cfg.SetValue(PrefsSection, "mode", (int)Mode);
            cfg.SetValue(PrefsSection, "zoom_t", _requestedZoomT);
            cfg.SetValue(PrefsSection, "reduced_motion", ReducedMotion);
            cfg.SetValue(PrefsSection, "screen_shake", ScreenShakeEnabled);
            cfg.Save(PrefsPath);
        }

        /// <summary>
        /// Alternância manual A → D → B → C → A. Sai do modo Auto.
        /// </summary>
        public string CyclePreset()
        {
            if (Mode == CameraViewMode.LateralReference)
                Mode = CameraViewMode.Manual;
            else if (Mode == CameraViewMode.Auto)
                Mode = CameraViewMode.Manual;

            int nextIdx = ((int)CurrentPreset + 1) % 4;
            _requestedZoomT = nextIdx;
            _slackTimerS = 0f;
            SavePreferences();

            var p = Config.Presets[nextIdx];
            return $"CÂMERA {p.Id} · {p.Label.ToUpperInvariant()}";
        }

        /// <summary>
        /// Zoom contínuo pela roda do mouse/atalhos. Sai do modo Auto.
        /// </summary>
        public void AdjustZoom(float deltaZoomT)
        {
            if (Mathf.IsZeroApprox(deltaZoomT))
                return;
            if (Mode == CameraViewMode.LateralReference)
                return;

            Mode = CameraViewMode.Manual;
            _requestedZoomT = Mathf.Clamp(_requestedZoomT + deltaZoomT, 0f, 3f);
            _slackTimerS = 0f;
            SavePreferences();
        }

        public string ToggleAutoMode()
        {
            if (ReducedMotion)
                return "AUTO INDISPONÍVEL (MOV. REDUZIDO ATIVO)";

            if (Mode == CameraViewMode.Auto)
            {
                Mode = CameraViewMode.Manual;
                SavePreferences();
                return $"CÂMERA MANUAL · {CurrentPreset}";
            }

            Mode = CameraViewMode.Auto;
            SavePreferences();
            return "CÂMERA AUTO ATIVA";
        }

        public string ToggleReducedMotion()
        {
            ReducedMotion = !ReducedMotion;
            if (ReducedMotion)
            {
                if (Mode == CameraViewMode.Auto)
                    Mode = CameraViewMode.Manual;
                _microZoomTimer = 0f;
                _shakeTimer = 0f;
                _shakeIntensity = 0f;
            }
            SavePreferences();
            return ReducedMotion ? "MOVIMENTO REDUZIDO: ON" : "MOVIMENTO REDUZIDO: OFF";
        }

        /// <summary>
        /// Alterna entre a vista traseira V2 e a referência lateral original.
        /// Deve ser chamada apenas entre pontos para nunca misturar eixos durante o rally.
        /// </summary>
        public bool TryToggleLateralReference(BallPhase ballPhase, out string statusMessage)
        {
            if (ballPhase != BallPhase.ServeReady && ballPhase != BallPhase.Dead)
            {
                statusMessage = "TROCA LATERAL APENAS ENTRE PONTOS";
                return false;
            }

            if (Mode == CameraViewMode.LateralReference)
            {
                Mode = CameraViewMode.Manual;
                statusMessage = $"VISTA TRASEIRA V2 · {CurrentPreset}";
            }
            else
            {
                Mode = CameraViewMode.LateralReference;
                statusMessage = "VISTA LATERAL (REFERÊNCIA ORIGINAL)";
            }

            _safetyExtraZoom = 0f;
            SavePreferences();
            return true;
        }

        public void TriggerShake(float duration, float intensity)
        {
            if (!ScreenShakeEnabled || ReducedMotion)
                return;
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
        }

        public void TriggerMicroZoom(float pct = 0.08f)
        {
            if (ReducedMotion)
                return;
            _microZoomPeak = Mathf.Clamp(pct, 0f, Config.MicroZoomMaxPct);
            _microZoomTimer = Config.MicroZoomInS + Config.MicroZoomOutS;
        }

        public void UpdateCamera(float dt, WorldState state, BallLandingPrediction prediction)
        {
            if (_camera == null)
                return;

            // 1. Seleciona alvo de zoom (Manual vs. Auto)
            float targetZoomT = _requestedZoomT;
            if (Mode == CameraViewMode.Auto && !ReducedMotion)
                targetZoomT = ComputeAutoTargetZoomT(state);

            // 2. Pan lateral centrado na dupla local (±1,5m)
            float targetPan = ComputeDuoLateralPan(state);
            float alpha = 1f - Mathf.Exp(-Mathf.Max(0.0001f, dt) / Config.SmoothTauS);
            _currentLateralPan = Mathf.Lerp(_currentLateralPan, targetPan, alpha);
            _activeZoomT = Mathf.Lerp(_activeZoomT, targetZoomT, alpha);

            // 3. Aplica transformação base + proteção dinâmica de enquadramento
            if (Mode != CameraViewMode.LateralReference)
            {
                ApplyCameraTransform(0f);

                bool outOfBounds = CheckSafetyBoundsViolated(state, prediction);
                if (outOfBounds)
                {
                    _slackTimerS = 0f;
                    _safetyExtraZoom = Mathf.Min(
                        Config.SafetyExtraZoomMax,
                        _safetyExtraZoom + Config.SafetyZoomSpeedIn * dt);
                }
                else
                {
                    _slackTimerS += dt;
                    if (_slackTimerS >= Config.ZoomRecoverDelayS && _safetyExtraZoom > 0f)
                    {
                        _safetyExtraZoom = Mathf.Max(
                            0f,
                            _safetyExtraZoom - Config.SafetyZoomSpeedOut * dt);
                    }
                }
            }

            // 4. Micro-zoom aditivo (limitado à folga disponível)
            float microZoomDelta = ComputeMicroZoomOffset(dt, _safetyExtraZoom <= 0.01f);

            // 5. Reaplica transformação final com folga de segurança e micro-zoom
            ApplyCameraTransform(microZoomDelta);

            // 6. Screen shake aditivo local aplicado POR ÚLTIMO e zerado ao terminar
            ApplyAdditiveShake(dt);
        }

        private float ComputeAutoTargetZoomT(WorldState state)
        {
            // Saque → A (0); Recepção (0/1 toque do nosso lado) → B (2);
            // Levantamento/Ataque (2/3 toques do nosso lado) → D (1);
            // Defesa aberta (bola no lado adversário) → C (3).
            if (state.Ball.Phase == BallPhase.ServeReady)
                return CameraV2Config.PresetToZoomT(CameraPresetId.A);

            if (state.Ball.Phase == BallPhase.Dead)
                return CameraV2Config.PresetToZoomT(CameraPresetId.D);

            bool ballOnLocalSide = LocalTeamSide == TeamSide.Left
                ? state.Ball.Position.X <= 0f
                : state.Ball.Position.X >= 0f;

            if (!ballOnLocalSide)
                return CameraV2Config.PresetToZoomT(CameraPresetId.C);

            if (state.Ball.TouchesOnCurrentSide <= 1)
                return CameraV2Config.PresetToZoomT(CameraPresetId.B);

            return CameraV2Config.PresetToZoomT(CameraPresetId.D);
        }

        private float ComputeDuoLateralPan(WorldState state)
        {
            int p0 = LocalTeamSide == TeamSide.Left ? 0 : 2;
            int p1 = LocalTeamSide == TeamSide.Left ? 1 : 3;
            float avgLogicalY = 0.5f * (state.Players[p0].Position.Y + state.Players[p1].Position.Y);
            // No espaço Godot: Z = -logicalY
            float desiredPanZ = -avgLogicalY;
            return Mathf.Clamp(desiredPanZ, -Config.MaxLateralPanM, Config.MaxLateralPanM);
        }

        private float ComputeMicroZoomOffset(float dt, bool hasSafetySlack)
        {
            if (_microZoomTimer <= 0f || ReducedMotion || !hasSafetySlack)
            {
                _microZoomTimer = 0f;
                return 0f;
            }

            _microZoomTimer = Mathf.Max(0f, _microZoomTimer - dt);
            float total = Config.MicroZoomInS + Config.MicroZoomOutS;
            float elapsed = total - _microZoomTimer;

            if (elapsed <= Config.MicroZoomInS)
                return _microZoomPeak * (elapsed / Config.MicroZoomInS);

            float outElapsed = elapsed - Config.MicroZoomInS;
            return _microZoomPeak * (1f - Mathf.Clamp(outElapsed / Config.MicroZoomOutS, 0f, 1f));
        }

        private void ApplyCameraTransform(float microZoomPct)
        {
            if (_camera == null)
                return;

            if (Mode == CameraViewMode.LateralReference)
            {
                var lat = Config.LateralReference;
                _camera.Position = new Vector3(lat.PosX, lat.PosY, lat.PosZ);
                _camera.RotationDegrees = new Vector3(-lat.PitchDeg, 0f, 0f);
                _camera.Fov = lat.FovDeg;
                return;
            }

            float finalZoomT = Mathf.Clamp(_activeZoomT + _safetyExtraZoom, 0f, 3f + Config.SafetyExtraZoomMax);
            var sample = Config.Sample(finalZoomT);

            float sideSign = LocalTeamSide == TeamSide.Left ? -1f : 1f;
            float logicalX = sideSign * (Config.CourtBacklineXM + sample.BackOffsetM);
            float logicalZ = sample.HeightM;

            // CoordConverter.ToGodot(logicalX, 0, logicalZ) + pan lateral no eixo Z da Godot
            Vector3 pos = CoordConverter.ToGodot(new Vec3(logicalX, 0f, logicalZ));
            pos.Z += _currentLateralPan;

            float yawDeg = LocalTeamSide == TeamSide.Left ? -90f : 90f;
            float fov = sample.FovDeg * (1f - microZoomPct);

            _camera.Position = pos;
            _camera.RotationDegrees = new Vector3(-sample.PitchDeg, yawDeg, 0f);
            _camera.Fov = Mathf.Clamp(fov, 25f, 85f);
        }

        private bool CheckSafetyBoundsViolated(WorldState state, BallLandingPrediction prediction)
        {
            if (_camera == null)
                return false;

            var viewport = GetViewport();
            if (viewport == null)
                return false;

            Vector2 size = viewport.GetVisibleRect().Size;
            if (size.X <= 1f || size.Y <= 1f)
                return false;

            float hudScale = size.Y / 1080f;
            float minX = size.X * Config.SafeMarginPct;
            float maxX = size.X * (1f - Config.SafeMarginPct);
            float minY = Mathf.Max(size.Y * Config.SafeMarginPct, Config.HudTopPx1080p * hudScale);
            float maxY = size.Y - Mathf.Max(size.Y * Config.SafeMarginPct, Config.HudBottomPx1080p * hudScale);

            int p0 = LocalTeamSide == TeamSide.Left ? 0 : 2;
            int p1 = LocalTeamSide == TeamSide.Left ? 1 : 3;

            // Pés e cabeças da dupla local
            if (!IsPointInSafeArea(CoordConverter.ToGodotGround(state.Players[p0].Position, 0f), minX, maxX, minY, maxY)) return true;
            if (!IsPointInSafeArea(CoordConverter.ToGodotGround(state.Players[p0].Position, 1.85f), minX, maxX, minY, maxY)) return true;
            if (!IsPointInSafeArea(CoordConverter.ToGodotGround(state.Players[p1].Position, 0f), minX, maxX, minY, maxY)) return true;
            if (!IsPointInSafeArea(CoordConverter.ToGodotGround(state.Players[p1].Position, 1.85f), minX, maxX, minY, maxY)) return true;

            // Bola e sombra real
            if (!IsPointInSafeArea(CoordConverter.ToGodot(state.Ball.Position), minX, maxX, minY, maxY)) return true;
            if (!IsPointInSafeArea(CoordConverter.ToGodotGround(state.Ball.Position.XY, 0.02f), minX, maxX, minY, maxY)) return true;

            // Anel de Timing (queda prevista)
            if (prediction.Valid && (state.Ball.Phase == BallPhase.Live || state.Ball.Phase == BallPhase.SpecialSuper))
            {
                if (!IsPointInSafeArea(CoordConverter.ToGodotGround(prediction.SweetSpotXY, 0.03f), minX, maxX, minY, maxY))
                    return true;
            }

            return false;
        }

        private bool IsPointInSafeArea(Vector3 worldPoint, float minX, float maxX, float minY, float maxY)
        {
            // Confere se ponto está atrás da câmera antes de projetar
            Vector3 forward = -_camera.GlobalTransform.Basis.Z;
            Vector3 toPoint = worldPoint - _camera.GlobalPosition;
            if (toPoint.Dot(forward) <= 0.1f)
                return false;

            if (_camera.IsPositionBehind(worldPoint))
                return false;

            Vector2 screenPos = _camera.UnprojectPosition(worldPoint);
            return screenPos.X >= minX && screenPos.X <= maxX && screenPos.Y >= minY && screenPos.Y <= maxY;
        }

        private void ApplyAdditiveShake(float dt)
        {
            if (_shakeTimer <= 0f || !ScreenShakeEnabled || ReducedMotion)
            {
                _shakeTimer = 0f;
                _shakeIntensity = 0f;
                return;
            }

            _shakeTimer = Mathf.Max(0f, _shakeTimer - dt);
            float ox = (float)GD.RandRange(-_shakeIntensity, _shakeIntensity);
            float oy = (float)GD.RandRange(-_shakeIntensity, _shakeIntensity);

            // Deslocamento aditivo nos eixos locais da câmera (funciona em qualquer ângulo)
            Vector3 right = _camera.GlobalTransform.Basis.X;
            Vector3 up = _camera.GlobalTransform.Basis.Y;
            _camera.Position += right * ox + up * oy;
        }
    }
}
