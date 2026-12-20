# KEKO SIMULATOR — Character & City Art Direction Reference

This document preserves the approved visual direction from the character concept image generated on 2026-12-20.

## Main character — approved look

- Human-proportioned, fully 3D rigged male character; do not use cube/blocky geometry.
- Black tracksuit with clean white stripes along sleeves and trouser legs.
- Black cap, dark short hair, black crossbody shoulder bag.
- White sneakers.
- Keep the outfit silhouette, proportions, and overall look close to the approved concept image.
- Use a proper skinned/rigged character asset and fitted clothing meshes/materials where possible; do not rely on primitive shapes as the final visible outfit.

## Animation requirements

- Natural idle / standing animation with subtle breathing and small weight shifts.
- Smooth walk cycle with believable foot planting and arm swing.
- Smooth run cycle, faster cadence and stronger arm movement.
- Blend idle, walk, and run based on movement speed; avoid abrupt snapping.
- Character movement and animation must face and follow the movement direction.
- Keep animation performant for Android devices.

## Future city — visual reference direction

When the city environment is built, match the approved concept image's visual quality and material/texture treatment:
- Realistic-looking green grass with visible fine surface variation, not a flat solid-color plane.
- Asphalt road and sidewalk with believable surface textures and clear edges.
- Mid-rise residential apartment blocks with varied facades, windows, balconies, and natural wear.
- Mature leafy trees, boundary walls/fences, and street lighting.
- Small neighborhood shops such as a Turkish **Bakkal**, with readable storefront signage.
- Daylight, natural shadows, balanced colors, and consistent material quality across character and environment.
- The city should feel like a coherent lived-in Turkish neighborhood, not a collection of primitive cubes.

## Quality guardrails

- Do not downgrade the city to flat colors or crude placeholder geometry when production environment work begins.
- Do not make the character visibly blocky or toy-like.
- Keep the character and city at a consistent level of texture detail, lighting, and finish.
- The generated concept image is a visual target/reference, not a claim that the in-game model or city is already implemented.

## Implementation order

1. Build/import the final rigged character and fitted outfit.
2. Implement and tune idle, walk, and run animation blending.
3. Verify the character in the Unity scene and on an Android build.
4. Build the city later using the environment direction above, matching the same material and lighting quality.
