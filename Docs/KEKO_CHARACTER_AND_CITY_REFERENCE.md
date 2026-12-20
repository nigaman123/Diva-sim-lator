# KEKO SIMULATOR — Character & Village Art Direction

Updated: 2026-12-20

## Main character — required final asset

- Full-body, human-proportioned male 3D character with a real skinned mesh and a working Humanoid rig.
- Exact target outfit: black Adidas-style tracksuit with three clear white stripes on both sleeves and both trouser legs; black cap; visible dark short hair and complete face; black crossbody bag; white sneakers.
- Do not replace the requested look with a hoodie, superhero suit, red tracksuit, faceless model, or unrelated character.
- Do not use primitive capsules/spheres/cubes as the visible final clothing or body.
- The currently bundled Quaternius superhero FBX files are rigged starter/source characters only; they are not the approved final outfit.
- Do not mark the character complete until the actual imported model, textures/materials, Humanoid Avatar, and in-Unity preview have been checked.

## Animation requirements

- Real animation clips for idle, walk, and run where compatible with the final Humanoid rig.
- Smooth speed-based idle/walk/run blending, foot contact, natural arm swing, and turning to the movement direction.
- Retarget clips only after confirming the source and destination skeletons map correctly.
- Existing procedural locomotion code is not proof that imported idle/walk/run clips have been installed.
- Do not mark animation work complete until the clips are imported, assigned, and previewed on the final character in Unity.

## Village / neighbourhood — approved direction

The environment is a lived-in Turkish village-neighbourhood inspired by the broad everyday-life atmosphere of Hırt Simulator. Do not copy its map, proprietary models, textures, or other protected assets.

- Small, varied village houses with pitched roofs, plaster/brick surfaces, courtyards, garden walls, gates, and visible wear.
- Narrow local roads and side lanes, a modest village square, dirt/gravel shoulders, textured asphalt, and believable paths.
- Readable Turkish businesses: bakkal, kahvehane, çay ocağı, berber, and tamirci.
- Fountain/well, benches, trees, utility poles and wires, street lamps, bins, parked motorcycles, and small yard details.
- NPC residents and simple neighbourhood activity can be added after the environment assets and scene layout are verified.
- No modern mid-rise apartment district as the main environment.
- No crude cube-only buildings, flat colour placeholders, or primitive-only final structures.

## Asset-selection notes (research, not installation claims)

- The best-matching free village candidate found so far is **Styloo Village Asset Pack**: 12 MB, CC0, with seven house/building models, benches, fence pieces, a cart, garden, streetlight, trees, flowers, and FBX/glTF/GLB files. Its low-poly/top-down look still needs a Unity scene review and it does not supply Turkish shop signage or the full Hırt-style neighbourhood by itself. It is a candidate, not yet downloaded or imported.
- **KAEL** is a free 133 MB fully rigged, animation-ready male FBX/Blender candidate, but its listed outfit is a black hoodie, white T-shirt, and cargo trousers—not the requested Adidas tracksuit. Do not silently substitute it for the approved character.
- KayKit Medieval Hexagon is a genuinely free CC0 pack with 200+ stylized models and FBX/GLTF/OBJ files, but its medieval/hexagonal art direction is not a close match for a contemporary Turkish village. Do not use it as the main village without a deliberate style conversion and visual review.
- Unity Asset Store's WOODLAND - FREE kit lists 100 models, a 6.7 MB package, and Unity 6000.3 compatibility. The current project is Unity 6000.0.0f1, so compatibility must be tested before adoption; its woodland/fantasy cottage look also needs review against the approved village direction.
- The old Exterior Modular Village package is listed as free but is 187.3 MB and targets Unity 5.0.2; it is not the preferred mobile-first choice without an import/performance test.
- A black-tracksuit Sketchfab candidate was found under CC-BY, but its reported 758k triangles and unverified Humanoid rig/animation state make it unsuitable as an approved player model until inspected in Unity.
- Do not describe any candidate as installed, animated, or tested until the actual files have been imported and verified.

## Android quality constraints

- Keep the environment modular and use occlusion/culling and LODs where available.
- Prefer shared materials and atlased textures; keep texture resolutions modest and compress for Android.
- Limit real-time shadows, lights, transparency, and post-processing.
- Preserve the landscape mobile camera and controls.
- Run a Unity compile/build and a device test before claiming the result is error-free.

## Implementation order

1. Acquire and verify the exact rigged character asset and its license.
2. Import the character and verify its Humanoid Avatar and materials.
3. Acquire/import compatible idle, walk, and run clips; configure and preview the blend.
4. Acquire and verify a village environment kit compatible with the project; build the village from real assets, not primitive placeholders.
5. Run source audit, Unity import/compile, Android build, and device test.

This document is an approved specification and research record. It does not claim that the character, animation clips, village assets, or APK have been completed.
