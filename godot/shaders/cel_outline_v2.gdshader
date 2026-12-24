shader_type spatial;
render_mode cull_front, unshaded, depth_draw_opaque;

// Contorno Inverted Hull V2 (GA-06):
// - Ameixa Stitch #151120
// - Espessura alvo ~2-3 px em 1080p na câmera D, reduzida à distância para evitar cintilação em C.

uniform vec4 outline_color : source_color = vec4(0.08235, 0.06667, 0.12549, 1.0); // #151120
uniform float outline_width_px : hint_range(0.0, 8.0) = 2.5;
uniform float distance_fade_start : hint_range(2.0, 40.0) = 14.0;
uniform float distance_fade_end : hint_range(5.0, 60.0) = 32.0;

void vertex() {
    vec4 clip_pos = PROJECTION_MATRIX * MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
    vec3 clip_normal = mat3(PROJECTION_MATRIX) * (mat3(MODELVIEW_MATRIX) * NORMAL);

    float view_dist = length((MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz);
    float fade = 1.0 - smoothstep(distance_fade_start, distance_fade_end, view_dist);
    float px = outline_width_px * mix(0.45, 1.0, fade);

    vec2 screen_dir = length(clip_normal.xy) > 0.0001 ? normalize(clip_normal.xy) : vec2(0.0);
    vec2 offset = screen_dir * (px * 2.0 / VIEWPORT_SIZE) * clip_pos.w;
    clip_pos.xy += offset;

    POSITION = clip_pos;
}

void fragment() {
    ALBEDO = outline_color.rgb;
}
