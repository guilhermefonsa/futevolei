using Ginga.Core;
using Godot;

namespace Ginga.Godot.Presentation
{
    /// <summary>
    /// Representação 2.5D greybox estilizada de um jogador na quadra:
    /// cápsula + cabeça + sombra circular + anel de identificação (P1/P2/IA) + inclinação de Peixinho.
    /// </summary>
    public partial class PlayerView : Node3D
    {
        [Export] public int PlayerIndex { get; set; } = 0;

        private Node3D _bodyPivot;
        private MeshInstance3D _torsoMesh;
        private MeshInstance3D _headMesh;
        private MeshInstance3D _ringMesh;
        private Label3D _tagLabel;
        private Label3D _pingLabel;
        private bool _useCelV2 = true;
        private bool _outlineEnabled = true;

        public override void _Ready()
        {
            BuildVisuals();
        }

        public void SetVisualMode(bool useCelV2, bool outlineEnabled)
        {
            if (_useCelV2 == useCelV2 && _outlineEnabled == outlineEnabled)
                return;
            _useCelV2 = useCelV2;
            _outlineEnabled = outlineEnabled;
            ApplyBodyMaterials();
        }

        private void ApplyBodyMaterials()
        {
            if (_torsoMesh != null)
            {
                _torsoMesh.MaterialOverride = _useCelV2
                    ? CelShadingMaterialFactory.CreateCelMaterial(StitchPalette.CoralPrimary, _outlineEnabled ? 2.5f : 0f)
                    : new StandardMaterial3D { AlbedoColor = StitchPalette.CoralPrimary, Roughness = 0.65f };
            }
            if (_headMesh != null)
            {
                _headMesh.MaterialOverride = _useCelV2
                    ? CelShadingMaterialFactory.CreateCelMaterial(StitchPalette.SandLight, _outlineEnabled ? 2.2f : 0f, rimStrength: 0.10f)
                    : new StandardMaterial3D { AlbedoColor = StitchPalette.SandLight, Roughness = 0.6f };
            }
        }

        public void SyncState(PlayerState state, string pingText = "")
        {
            Position = CoordConverter.ToGodotGround(state.Position, 0f);

            // Cor do time / arquétipo (Paleta Stitch)
            Color jerseyColor = state.Team == TeamSide.Left
                ? (state.Archetype == ArchetypeId.MalandroOrla ? StitchPalette.CoralPrimary : StitchPalette.OceanTurquoise)
                : (state.Archetype == ArchetypeId.MalandroOrla ? StitchPalette.SurfacePanel : StitchPalette.SurfaceDark);

            if (_torsoMesh?.MaterialOverride != null)
                CelShadingMaterialFactory.SetColor(_torsoMesh.MaterialOverride, jerseyColor);

            // Anel de identificação no chão
            if (_ringMesh?.MaterialOverride is StandardMaterial3D ringMat)
            {
                if (state.Team == TeamSide.Left)
                    ringMat.AlbedoColor = state.PlayerId == 0 ? StitchPalette.CoralPrimary : (state.IsAI ? StitchPalette.OceanTurquoise : StitchPalette.TimingPerfect);
                else
                    ringMat.AlbedoColor = StitchPalette.CoralSoft;
            }

            // Inclinação visual durante o Peixinho (dive)
            if (state.IsDiving)
            {
                float dirX = state.Velocity.Magnitude > 0.1f ? state.Velocity.X : (state.Team == TeamSide.Left ? 1f : -1f);
                float tiltSign = dirX >= 0f ? -1f : 1f;
                _bodyPivot.Rotation = new Vector3(0f, 0f, tiltSign * Mathf.DegToRad(62f));
                _bodyPivot.Position = new Vector3(0f, 0.35f, 0f);
            }
            else if (state.IsRecovering)
            {
                _bodyPivot.Rotation = new Vector3(0f, 0f, Mathf.DegToRad(18f));
                _bodyPivot.Position = new Vector3(0f, 0.12f, 0f);
            }
            else
            {
                _bodyPivot.Rotation = Vector3.Zero;
                _bodyPivot.Position = Vector3.Zero;
            }

            // Label de identificação (P1 / P2 / IA)
            if (_tagLabel != null)
            {
                string role = state.Team == TeamSide.Left
                    ? (state.PlayerId == 0 ? "P1" : (state.IsAI ? "IA" : "P2"))
                    : $"ADV {state.PlayerId - 1}";
                string arch = state.Archetype == ArchetypeId.MalandroOrla ? "Malandro" : "Capoeira";
                _tagLabel.Text = $"{role} • {arch}";
            }

            if (_pingLabel != null)
            {
                _pingLabel.Visible = !string.IsNullOrEmpty(pingText);
                _pingLabel.Text = pingText;
            }
        }

        private void BuildVisuals()
        {
            // Sombra no chão
            var shadow = new MeshInstance3D
            {
                Name = "GroundShadow",
                Mesh = new CylinderMesh { TopRadius = 0.52f, BottomRadius = 0.52f, Height = 0.015f, RadialSegments = 20 },
                Position = new Vector3(0f, 0.01f, 0f),
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = new Color(0.08f, 0.06f, 0.12f, 0.45f),
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
                }
            };
            AddChild(shadow);

            // Anel de identificação do jogador
            _ringMesh = new MeshInstance3D
            {
                Name = "FootRing",
                Mesh = new TorusMesh { InnerRadius = 0.48f, OuterRadius = 0.60f, Rings = 24, RingSegments = 8 },
                Position = new Vector3(0f, 0.02f, 0f),
                Scale = new Vector3(1f, 0.15f, 1f),
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = StitchPalette.CoralPrimary,
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
                }
            };
            AddChild(_ringMesh);

            _bodyPivot = new Node3D { Name = "BodyPivot" };
            AddChild(_bodyPivot);

            // Corpo estilizado (cápsula)
            _torsoMesh = new MeshInstance3D
            {
                Name = "Torso",
                Mesh = new CapsuleMesh { Radius = 0.32f, Height = 1.15f },
                Position = new Vector3(0f, 0.72f, 0f)
            };
            _bodyPivot.AddChild(_torsoMesh);

            // Cabeça estilizada
            _headMesh = new MeshInstance3D
            {
                Name = "Head",
                Mesh = new SphereMesh { Radius = 0.24f },
                Position = new Vector3(0f, 1.52f, 0f)
            };
            _bodyPivot.AddChild(_headMesh);

            ApplyBodyMaterials();

            // Etiqueta acima da cabeça
            _tagLabel = new Label3D
            {
                Name = "TagLabel",
                Position = new Vector3(0f, 2.05f, 0f),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                FontSize = 28,
                OutlineSize = 8,
                Modulate = StitchPalette.WhiteLine,
                OutlineModulate = StitchPalette.SurfaceDark
            };
            AddChild(_tagLabel);

            // Balão de ping ("SOBE!" / "SOLTA!")
            _pingLabel = new Label3D
            {
                Name = "PingLabel",
                Position = new Vector3(0f, 2.55f, 0f),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                FontSize = 38,
                OutlineSize = 10,
                Modulate = StitchPalette.TimingPerfect,
                OutlineModulate = StitchPalette.SurfaceDark,
                Visible = false
            };
            AddChild(_pingLabel);
        }
    }
}
