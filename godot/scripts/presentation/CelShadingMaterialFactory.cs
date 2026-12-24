using Godot;

namespace Ginga.Godot.Presentation
{
    /// <summary>
    /// Fábrica compartilhada de materiais Cel Shading Anime V2 (2 tons + contorno ameixa #151120)
    /// com fallback seguro para StandardMaterial3D caso os shaders não carreguem.
    /// </summary>
    public static class CelShadingMaterialFactory
    {
        private const string CelShaderPath = "res://shaders/cel_shading_v2.gdshader";
        private const string OutlineShaderPath = "res://shaders/cel_outline_v2.gdshader";

        private static Shader _celShader;
        private static Shader _outlineShader;
        private static bool _shadersLoaded;

        private static void EnsureShaders()
        {
            if (_shadersLoaded)
                return;
            _shadersLoaded = true;

            if (ResourceLoader.Exists(CelShaderPath))
                _celShader = GD.Load<Shader>(CelShaderPath);
            if (ResourceLoader.Exists(OutlineShaderPath))
                _outlineShader = GD.Load<Shader>(OutlineShaderPath);
        }

        public static Material CreateCelMaterial(
            Color albedo,
            float outlineWidthPx = 2.5f,
            float rimStrength = 0.18f,
            float shadowThreshold = 0.45f,
            Color? shadowTint = null)
        {
            EnsureShaders();

            if (_celShader == null)
            {
                return new StandardMaterial3D
                {
                    AlbedoColor = albedo,
                    Roughness = 0.9f
                };
            }

            var mat = new ShaderMaterial { Shader = _celShader };
            mat.SetShaderParameter("albedo_color", albedo);
            mat.SetShaderParameter("shadow_tint", shadowTint ?? new Color(0.56f, 0.45f, 0.62f, 1f));
            mat.SetShaderParameter("shadow_threshold", shadowThreshold);
            mat.SetShaderParameter("shadow_smoothness", 0.03f);
            mat.SetShaderParameter("specular_strength", 0.0f);
            mat.SetShaderParameter("rim_strength", rimStrength);

            if (_outlineShader != null && outlineWidthPx > 0.01f)
            {
                var outlineMat = new ShaderMaterial { Shader = _outlineShader };
                outlineMat.SetShaderParameter("outline_color", StitchPalette.SurfaceDark);
                outlineMat.SetShaderParameter("outline_width_px", outlineWidthPx);
                mat.NextPass = outlineMat;
            }

            return mat;
        }

        public static void SetColor(Material mat, Color albedo)
        {
            if (mat is ShaderMaterial sm)
                sm.SetShaderParameter("albedo_color", albedo);
            else if (mat is StandardMaterial3D std)
                std.AlbedoColor = albedo;
        }

        public static void SetEmission(Material mat, Color emission, float energy)
        {
            if (mat is ShaderMaterial sm)
            {
                sm.SetShaderParameter("emission_color", emission);
                sm.SetShaderParameter("emission_energy", energy);
            }
            else if (mat is StandardMaterial3D std)
            {
                std.EmissionEnabled = energy > 0.001f;
                std.Emission = emission;
                std.EmissionEnergyMultiplier = energy;
            }
        }

        public static void SetOutlineEnabled(Material mat, bool enabled, float outlineWidthPx = 2.5f)
        {
            EnsureShaders();
            if (mat is not ShaderMaterial sm)
                return;

            if (!enabled)
            {
                sm.NextPass = null;
                return;
            }

            if (sm.NextPass == null && _outlineShader != null)
            {
                var outlineMat = new ShaderMaterial { Shader = _outlineShader };
                outlineMat.SetShaderParameter("outline_color", StitchPalette.SurfaceDark);
                outlineMat.SetShaderParameter("outline_width_px", outlineWidthPx);
                sm.NextPass = outlineMat;
            }
        }
    }
}
