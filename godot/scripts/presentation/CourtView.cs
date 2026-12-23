using Ginga.Core;
using Godot;

namespace Ginga.Godot.Presentation
{
    /// <summary>
    /// Constrói a quadra 2.5D "Manhã na Orla" em greybox estilizado (16m x 9m, rede 2.20m + fita)
    /// seguindo a paleta Stitch e renderiza as crateras ativas do Shark Attack Meteoro.
    /// </summary>
    public partial class CourtView : Node3D
    {
        private readonly MeshInstance3D[] _craterMeshes = new MeshInstance3D[4];
        private MeshInstance3D _netTapeMesh;
        private float _netTapeFlashTimer;

        public override void _Ready()
        {
            BuildEnvironmentBackdrop();
            BuildSandCourt();
            BuildCourtLines();
            BuildNet();
            BuildCraterPool();
        }

        public void SyncCraters(CraterState[] craters, bool netTapeHit, float dt)
        {
            if (netTapeHit)
                _netTapeFlashTimer = 0.25f;

            if (_netTapeFlashTimer > 0f)
            {
                _netTapeFlashTimer = Mathf.Max(0f, _netTapeFlashTimer - dt);
                if (_netTapeMesh?.MaterialOverride is StandardMaterial3D tapeMat)
                {
                    tapeMat.AlbedoColor = _netTapeFlashTimer > 0f
                        ? StitchPalette.CoralPrimary
                        : StitchPalette.WhiteLine;
                }
            }

            if (craters == null)
                return;

            for (int i = 0; i < _craterMeshes.Length && i < craters.Length; i++)
            {
                var mesh = _craterMeshes[i];
                var crater = craters[i];
                mesh.Visible = crater.IsActive;
                if (crater.IsActive)
                {
                    mesh.Position = CoordConverter.ToGodotGround(crater.Center, 0.025f);
                    float scale = crater.Radius;
                    mesh.Scale = new Vector3(scale, 1f, scale);
                }
            }
        }

        private void BuildEnvironmentBackdrop()
        {
            // Faixa de oceano ao fundo (Z negativo = topo da câmera 2.5D)
            var ocean = CreateBox(
                "OceanStrip",
                new Vector3(44f, 0.2f, 16f),
                new Vector3(0f, -0.25f, -15.5f),
                StitchPalette.OceanDeep,
                roughness: 0.25f);
            AddChild(ocean);

            // Espuma / beira d'água turquesa
            var foam = CreateBox(
                "OceanFoam",
                new Vector3(44f, 0.12f, 2.2f),
                new Vector3(0f, -0.18f, -7.8f),
                StitchPalette.OceanTurquoise,
                roughness: 0.4f);
            AddChild(foam);

            // Calçadão escuro estilizado na borda inferior
            var boardwalk = CreateBox(
                "BoardwalkEdge",
                new Vector3(44f, 0.25f, 4.5f),
                new Vector3(0f, -0.12f, 9.5f),
                StitchPalette.SurfaceDark,
                roughness: 0.85f);
            AddChild(boardwalk);
        }

        private void BuildSandCourt()
        {
            // Praia externa (areia clara)
            var outerSand = CreateBox(
                "OuterSand",
                new Vector3(36f, 0.2f, 15f),
                new Vector3(0f, -0.12f, 0.3f),
                StitchPalette.SandLight,
                roughness: 0.95f);
            AddChild(outerSand);

            // Área jogável da quadra (16,0m x 9,0m — Areia Dourada Stitch)
            var courtSand = CreateBox(
                "CourtSand",
                new Vector3(16.0f, 0.04f, 9.0f),
                new Vector3(0f, -0.01f, 0f),
                StitchPalette.SandGold,
                roughness: 0.9f);
            AddChild(courtSand);
        }

        private void BuildCourtLines()
        {
            const float lineW = 0.08f;
            const float lineY = 0.015f;

            // Linhas laterais (topo/fundo, 16m)
            AddChild(CreateBox("LineTop", new Vector3(16.08f, 0.01f, lineW), new Vector3(0f, lineY, -4.5f), StitchPalette.WhiteLine));
            AddChild(CreateBox("LineBottom", new Vector3(16.08f, 0.01f, lineW), new Vector3(0f, lineY, 4.5f), StitchPalette.WhiteLine));

            // Linhas de fundo (esquerda/direita, 9m)
            AddChild(CreateBox("LineLeft", new Vector3(lineW, 0.01f, 9.08f), new Vector3(-8.0f, lineY, 0f), StitchPalette.WhiteLine));
            AddChild(CreateBox("LineRight", new Vector3(lineW, 0.01f, 9.08f), new Vector3(8.0f, lineY, 0f), StitchPalette.WhiteLine));

            // Linha central sob a rede
            AddChild(CreateBox("LineCenter", new Vector3(0.06f, 0.01f, 9.0f), new Vector3(0f, lineY, 0f), StitchPalette.SurfaceDark));
        }

        private void BuildNet()
        {
            // Postes laterais (madeira/crepuscular)
            AddChild(CreateBox("NetPostTop", new Vector3(0.14f, 2.45f, 0.14f), new Vector3(0f, 1.225f, -4.75f), StitchPalette.SurfaceDark));
            AddChild(CreateBox("NetPostBottom", new Vector3(0.14f, 2.45f, 0.14f), new Vector3(0f, 1.225f, 4.75f), StitchPalette.SurfaceDark));

            // Corpo da rede (semi-transparente para não esconder os jogadores)
            var netBody = new MeshInstance3D
            {
                Name = "NetBody",
                Mesh = new BoxMesh { Size = new Vector3(0.04f, 1.05f, 9.4f) },
                Position = new Vector3(0f, 1.62f, 0f)
            };
            var netMat = new StandardMaterial3D
            {
                AlbedoColor = new Color(StitchPalette.SurfaceDark.R, StitchPalette.SurfaceDark.G, StitchPalette.SurfaceDark.B, 0.55f),
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                Roughness = 0.8f
            };
            netBody.MaterialOverride = netMat;
            AddChild(netBody);

            // Fita superior oficial a Z = 2,20m (bola na fita vale no Arcade Híbrido!)
            _netTapeMesh = CreateBox(
                "NetTape",
                new Vector3(0.09f, 0.09f, 9.5f),
                new Vector3(0f, 2.20f, 0f),
                StitchPalette.WhiteLine,
                roughness: 0.35f);
            AddChild(_netTapeMesh);
        }

        private void BuildCraterPool()
        {
            for (int i = 0; i < _craterMeshes.Length; i++)
            {
                var crater = new MeshInstance3D
                {
                    Name = $"SharkCrater_{i}",
                    Mesh = new CylinderMesh
                    {
                        TopRadius = 1.0f,
                        BottomRadius = 1.05f,
                        Height = 0.03f,
                        RadialSegments = 24
                    },
                    Visible = false
                };
                var mat = new StandardMaterial3D
                {
                    AlbedoColor = StitchPalette.SandCrater,
                    EmissionEnabled = true,
                    Emission = StitchPalette.CoralPrimary,
                    EmissionEnergyMultiplier = 0.35f,
                    Roughness = 0.95f
                };
                crater.MaterialOverride = mat;
                AddChild(crater);
                _craterMeshes[i] = crater;
            }
        }

        private static MeshInstance3D CreateBox(string name, Vector3 size, Vector3 pos, Color color, float roughness = 0.7f)
        {
            var mesh = new MeshInstance3D
            {
                Name = name,
                Mesh = new BoxMesh { Size = size },
                Position = pos
            };
            mesh.MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = color,
                Roughness = roughness
            };
            return mesh;
        }
    }
}
