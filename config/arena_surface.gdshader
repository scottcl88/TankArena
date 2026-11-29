shader_type spatial;

// Matte, world-space surface detail without overlapping geometry or textures.
uniform vec4 base_color : source_color = vec4(0.28, 0.33, 0.38, 1.0);
uniform vec2 panel_size = vec2(8.0, 8.0);
uniform float joint_width = 0.055;
uniform float joint_strength = 0.08;
uniform float color_variation = 0.035;
uniform float texture_strength = 0.16;
uniform bool wall_mode = false;

varying vec3 world_position;
varying vec3 world_normal;

float hash_cell(vec2 cell) {
    return fract(sin(dot(cell, vec2(127.1, 311.7))) * 43758.5453);
}

float soft_noise(vec2 point) {
    vec2 cell = floor(point);
    vec2 blend = fract(point);
    blend = blend * blend * (3.0 - 2.0 * blend);
    return mix(
        mix(hash_cell(cell), hash_cell(cell + vec2(1.0, 0.0)), blend.x),
        mix(hash_cell(cell + vec2(0.0, 1.0)),
            hash_cell(cell + vec2(1.0, 1.0)), blend.x), blend.y);
}

void vertex() {
    world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    world_normal = normalize(MODEL_NORMAL_MATRIX * NORMAL);
}

void fragment() {
    vec2 coordinates = world_position.xz;
    if (wall_mode) {
        coordinates = abs(world_normal.x) > abs(world_normal.z)
            ? world_position.zy : world_position.xy;
    }

    vec2 cell = fract(coordinates / panel_size);
    vec2 edge_distance = min(cell, 1.0 - cell) * panel_size;
    float nearest_edge = min(edge_distance.x, edge_distance.y);
    float feather = max(0.05, fwidth(nearest_edge) * 1.4);
    float joint = 1.0 - smoothstep(joint_width, joint_width + feather, nearest_edge);
    vec2 panel_id = floor(coordinates / panel_size);
    float panel_tone = hash_cell(panel_id);
    float broad_tone = soft_noise(coordinates * 0.18);
    float fine_tone = soft_noise(coordinates * 0.95);
    vec3 color = base_color.rgb * (1.0
        + (panel_tone - 0.5) * color_variation
        + (broad_tone - 0.5) * texture_strength
        + (fine_tone - 0.5) * texture_strength * 0.32);
    color *= 1.0 - joint * joint_strength;

    if (wall_mode) {
        float lower_base = 1.0 - smoothstep(0.32, 0.82, world_position.y);
        float upper_cap = smoothstep(2.60, 2.86, world_position.y);
        color *= 1.0 - lower_base * 0.10 + upper_cap * 0.07;
    }

    ALBEDO = color;
    ROUGHNESS = 0.86 + (fine_tone - 0.5) * 0.04;
    METALLIC = 0.0;
}
