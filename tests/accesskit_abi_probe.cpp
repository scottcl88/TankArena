// Original focused C ABI probe using AccessKit's public header.
#include "accesskit.h"
#include <cmath>
#include <cstring>
#include <iostream>

int main() {
    for (int iteration = 0; iteration < 1000; ++iteration) {
        auto *node = accesskit_node_new(ACCESSKIT_ROLE_BUTTON);
        if (!node) return 1;
        const char *label = "Arena \xE2\x9C\x93";
        accesskit_node_set_label(node, label);
        auto *copy = accesskit_node_label(node);
        const bool valid = copy && std::strcmp(copy, label) == 0;
        if (copy) accesskit_string_free(copy);
        accesskit_node_clear_label(node);
        auto *cleared = accesskit_node_label(node);
        const bool absent = !cleared;
        if (cleared) accesskit_string_free(cleared);
        accesskit_node_free(node);
        if (!valid || !absent) return 2;
    }
    const auto scale = accesskit_affine_scale_non_uniform(2.0, 3.0);
    const accesskit_point input = {4.0, -5.0};
    const auto output = accesskit_affine_transform_point(scale, input);
    if (output.x != 8.0 || output.y != -15.0 || accesskit_affine_determinant(scale) != 6.0) return 3;
    const auto inverse = accesskit_affine_inverse(scale);
    const auto restored = accesskit_affine_transform_point(inverse, output);
    if (std::abs(restored.x - input.x) > 1e-12 || std::abs(restored.y - input.y) > 1e-12) return 4;
    std::cout << "ACCESSKIT_C_ABI_PROBE_PASS nodes=1000 geometry=scale/inverse\n";
    return 0;
}
