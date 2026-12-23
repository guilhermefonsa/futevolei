using Ginga.Core;
using Godot;

namespace Ginga.Godot.Presentation
{
    /// <summary>
    /// Renderiza a bola 3D, a sombra dinâmica projetada na areia (escala por altura Z)
    /// e o Anel de Timing determinístico (usando BallPhysics.PredictLanding) para leitura em <10s.
    /// </summary>
    public partial class BallAndTimingView : Node3D
    {
        private MeshInstance3D _ballMesh;
        private MeshInstance3D _shadowMesh;
        private Node3D _timingRingRoot;
        private MeshInstance3D _targetRingMesh;
        private MeshInstance3D _shrinkingRingMesh;

        public override void _Ready()
        {
            BuildVisuals();
        }

        public void SyncState(BallState ball, BallLandingPrediction prediction, CoreConfig cfg)
        {
            // 1. Bola 3D
            _ballMesh.Position = CoordConverter.ToGodot(ball.Position);
            if (_ballMesh.MaterialOverride is StandardMaterial3D ballMat)
            {
                if (ball.IsSuperSharkAttack)
                {
                    ballMat.AlbedoColor = StitchPalette.CoralPrimary;
                    ballMat.EmissionEnabled = true;
                    ballMat.Emission = StitchPalette.CoralPrimary;
                    ballMat.EmissionEnergyMultiplier = 2.2f;
                }
                else if (ball.IsMagnetizedSet)
                {
                    ballMat.AlbedoColor = StitchPalette.OceanTurquoise;
                    ballMat.EmissionEnabled = true;
                    ballMat.Emission = StitchPalette.OceanTurquoise;
                    ballMat.EmissionEnergyMultiplier = 1.2f;
                }
                else
                {
                    ballMat.AlbedoColor = StitchPalette.WhiteLine;
                    ballMat.EmissionEnabled = false;
                }
            }

            // Rotação visual proporcional ao spin/velocidade
            _ballMesh.RotateY(ball.Spin.Z * 0.03f);
            _ballMesh.RotateZ(-ball.Velocity.X * 0.02f);

            // 2. Sombra dinâmica diretamente sob a bola (quanto mais alta, menor/mais suave)
            _shadowMesh.Position = CoordConverter.ToGodotGround(ball.Position.XY, 0.018f);
            float heightFactor = Mathf.Clamp(1.0f - (ball.Position.Z / 7.5f), 0.35f, 1.0f);
            _shadowMesh.Scale = new Vector3(heightFactor, 1f, heightFactor);

            // 3. Anel de Timing no ponto exato previsto de impacto/sweet-spot
            bool showRing = prediction.Valid && (ball.Phase == BallPhase.Live || ball.Phase == BallPhase.SpecialSuper);
            _timingRingRoot.Visible = showRing;
            if (!showRing)
                return;

            _timingRingRoot.Position = CoordConverter.ToGodotGround(prediction.SweetSpotXY, 0.03f);

            float tMs = prediction.TimeToSweetSpotS * 1000f;
            float norm = Mathf.Clamp(tMs / 650f, 0f, 1f);
            float shrinkScale = Mathf.Lerp(1.0f, 2.8f, norm);
            _shrinkingRingMesh.Scale = new Vector3(shrinkScale, 0.12f, shrinkScale);

            // Cor do Anel de Timing conforme janela oficial (±65 / ±165 / ±280 ms)
            Color ringColor;
            if (tMs <= cfg.PerfectWindowMs)
                ringColor = StitchPalette.TimingPerfect; // Ouro (PERFEITO!)
            else if (tMs <= cfg.GoodWindowMs)
                ringColor = StitchPalette.TimingGood;    // Turquesa (BOM)
            else if (tMs <= cfg.PoorWindowMs)
                ringColor = StitchPalette.TimingPoor;    // Coral (RUIM)
            else
                ringColor = StitchPalette.WhiteLine;     // Aproximando

            if (_shrinkingRingMesh.MaterialOverride is StandardMaterial3D shrinkMat)
                shrinkMat.AlbedoColor = ringColor;

            if (_targetRingMesh.MaterialOverride is StandardMaterial3D targetMat)
                targetMat.AlbedoColor = tMs <= cfg.PerfectWindowMs ? StitchPalette.TimingPerfect : StitchPalette.SurfaceDark;
        }

        private void BuildVisuals()
        {
            // Esfera da bola (raio levemente ampliado para leitura arcade em 2.5D)
            _ballMesh = new MeshInstance3D
            {
                Name = "BallMesh",
                Mesh = new SphereMesh { Radius = 0.22f, RadialSegments = 20, Rings = 12 },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = StitchPalette.WhiteLine,
                    Roughness = 0.35f
                }
            };
            AddChild(_ballMesh);

            // Sombra projetada na areia
            _shadowMesh = new MeshInstance3D
            {
                Name = "BallShadow",
                Mesh = new CylinderMesh { TopRadius = 0.34f, BottomRadius = 0.34f, Height = 0.012f, RadialSegments = 18 },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = new Color(0.08f, 0.06f, 0.12f, 0.58f),
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
                }
            };
            AddChild(_shadowMesh);

            // Raiz do Anel de Timing
            _timingRingRoot = new Node3D { Name = "TimingRingRoot", Visible = false };
            AddChild(_timingRingRoot);

            // Anel alvo interno fixo (sweet-spot)
            _targetRingMesh = new MeshInstance3D
            {
                Name = "TargetRing",
                Mesh = new TorusMesh { InnerRadius = 0.44f, OuterRadius = 0.54f, Rings = 28, RingSegments = 8 },
                Scale = new Vector3(1f, 0.12f, 1f),
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = StitchPalette.SurfaceDark,
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
                }
            };
            _timingRingRoot.AddChild(_targetRingMesh);

            // Anel externo que fecha em direção ao centro
            _shrinkingRingMesh = new MeshInstance3D
            {
                Name = "ShrinkingRing",
                Mesh = new TorusMesh { InnerRadius = 0.46f, OuterRadius = 0.58f, Rings = 28, RingSegments = 8 },
                Scale = new Vector3(2.0f, 0.12f, 2.0f),
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = StitchPalette.TimingGood,
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
                }
            };
            _timingRingRoot.AddChild(_shrinkingRingMesh);
        }
    }
}
