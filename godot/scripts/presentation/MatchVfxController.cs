using Godot;

namespace Ginga.Godot.Presentation
{
    /// <summary>
    /// Controlador leve de partículas 3D (CpuParticles3D) na paleta Stitch:
    /// poeira de areia no Peixinho, faíscas douradas no PERFEITO! e explosão coral no Shark Attack.
    /// </summary>
    public partial class MatchVfxController : Node3D
    {
        private CpuParticles3D _sandBurst;
        private CpuParticles3D _perfectBurst;
        private CpuParticles3D _superBurst;

        public override void _Ready()
        {
            _sandBurst = CreateBurst("SandDiveBurst", StitchPalette.SandGold, amount: 18, speed: 3.4f, scale: 0.14f, lifetime: 0.45f);
            _perfectBurst = CreateBurst("PerfectSparkBurst", StitchPalette.TimingPerfect, amount: 22, speed: 4.8f, scale: 0.11f, lifetime: 0.38f);
            _superBurst = CreateBurst("SuperMeteorBurst", StitchPalette.CoralPrimary, amount: 36, speed: 7.2f, scale: 0.20f, lifetime: 0.55f);

            AddChild(_sandBurst);
            AddChild(_perfectBurst);
            AddChild(_superBurst);
        }

        public void EmitSandDive(Vector3 worldPos) => Trigger(_sandBurst, worldPos);
        public void EmitPerfectTouch(Vector3 worldPos) => Trigger(_perfectBurst, worldPos);
        public void EmitSuperExplosion(Vector3 worldPos) => Trigger(_superBurst, worldPos);

        private static void Trigger(CpuParticles3D particles, Vector3 worldPos)
        {
            if (particles == null) return;
            particles.GlobalPosition = worldPos;
            particles.Restart();
            particles.Emitting = true;
        }

        private static CpuParticles3D CreateBurst(string name, Color color, int amount, float speed, float scale, float lifetime)
        {
            var mesh = new BoxMesh { Size = new Vector3(scale, scale, scale) };
            mesh.Material = new StandardMaterial3D
            {
                AlbedoColor = color,
                EmissionEnabled = true,
                Emission = color,
                EmissionEnergyMultiplier = 0.8f,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
            };

            return new CpuParticles3D
            {
                Name = name,
                Mesh = mesh,
                OneShot = true,
                Explosiveness = 0.92f,
                Emitting = false,
                Amount = amount,
                Lifetime = lifetime,
                Direction = new Vector3(0f, 1f, 0f),
                Spread = 75f,
                InitialVelocityMin = speed * 0.6f,
                InitialVelocityMax = speed,
                Gravity = new Vector3(0f, -9.8f, 0f)
            };
        }
    }
}
