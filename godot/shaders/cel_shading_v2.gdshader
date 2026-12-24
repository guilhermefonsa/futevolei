shader_type spatial;
render_mode cull_back, depth_draw_opaque, diffuse_toon;

// Prova de material Cel Shading Anime V2 (GA-06):
// - Dois tons (iluminação difusa quantizada, limiar inicial 0,45, transição estreita)
// - Sombra colorida (ameixa/fria)
// - Pele fosca sem reflexo especular (specular_strength = 0.0 por padrão)

uniform vec4 albedo_color : source_color = vec4(1.0, 0.369, 0.227, 1.0); // #ff5e3a
uniform vec4 shadow_tint : source_color = vec4(0.56, 0.45, 0.62, 1.0);
uniform float shadow_threshold : hint_range(0.0, 1.0) = 0.45;
uniform float shadow_smoothness : hint_range(0.001, 0.25) = 0.03;
uniform float specular_strength : hint_range(0.0, 1.0) = 0.0;
uniform float rim_strength : hint_range(0.0, 1.0) = 0.18;
uniform float rim_threshold : hint_range(0.0, 1.0) = 0.68;
uniform vec4 rim_color : source_color = vec4(1.0, 0.96, 0.88, 1.0);
uniform vec4 emission_color : source_color = vec4(0.0, 0.0, 0.0, 1.0);
uniform float emission_energy : hint_range(0.0, 4.0) = 0.0;

void fragment() {
    ALBEDO = albedo_color.rgb;
    ROUGHNESS = 1.0;
    METALLIC = 0.0;
    SPECULAR = specular_strength;
    EMISSION = emission_color.rgb * emission_energy;
}

void light() {
    float ndotl = dot(NORMAL, LIGHT);
    // Quantização estrita em 2 tons com transição estreita
    float band = smoothstep(
        shadow_threshold - shadow_smoothness,
        shadow_threshold + shadow_smoothness,
        ndotl * ATTENUATION
    );

    vec3 lit = ALBEDO * LIGHT_COLOR / PI;
    vec3 shaded = ALBEDO * shadow_tint.rgb * LIGHT_COLOR / PI;
    DIFFUSE_LIGHT += mix(shaded, lit, band);

    // Opcional: rim light discreto para destacar silhueta contra a areia
    if (rim_strength > 0.001) {
        float fresnel = 1.0 - max(dot(NORMAL, VIEW), 0.0);
        float rim_mask = smoothstep(rim_threshold - 0.04, rim_threshold + 0.04, fresnel) * step(0.1, ndotl + 0.35);
        DIFFUSE_LIGHT += rim_color.rgb * rim_mask * rim_strength * 0.35;
    }
}
