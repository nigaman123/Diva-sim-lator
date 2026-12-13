# Diva Simulator — implementation handoff (2026-12-14)

Read this file and `REFERENCE_VIDEO_SPEC.md` before continuing work in another chat.

## Verified video references
- The source videos are mounted in the original conversation only; use `REFERENCE_VIDEO_SPEC.md` as the durable description.
- `1000293520.mp4`: neighborhood-life simulation: third-person character, paved square and asphalt roads, apartment/shop blocks, fountain, trees, benches, streetlights, minimap, time/currency HUD, on-foot and motorbike touch controls.
- `1000293136.mp4`: Brawl Stars-style main menu, player profile/currencies, mode card, character roster, leaderboard, store, social/friends and settings screens. Recreate only broad UX ideas with original art.
- `1000293139.mp4`: loading/roster transition and top-down arena match with left joystick and right-side action buttons. This is a separate gameplay reference.
- User-requested shop rule: exterior and interior views must both be opaque; each side should display its own 2D image rather than showing the live opposite side.

## Changes committed
- `UnityProject/REFERENCE_VIDEO_SPEC.md`: verified visual/UX reference notes.
- `UnityProject/Assets/Scripts/DivaCloudSave.cs`: local-first PlayerPrefs save and optional Worker GET/PUT synchronization.
- `UnityProject/Assets/Scripts/DivaGameplaySystems.cs`: loads local/cloud wallet+inventory and saves after job rewards and purchases.
- `cloud-save/src/index.js`, `cloud-save/wrangler.toml`, `cloud-save/README.md`: Cloudflare Worker + KV scaffold and deployment instructions.
- `project.godot`: enables ETC2/ASTC import as a workaround for blank Android export configuration errors.

## Not complete — do not claim otherwise
- Cloud save is NOT live: Worker has not been deployed, KV namespace ID is a placeholder, and `WorkerUrl` in `DivaCloudSave.cs` is blank. Current progress persistence is local only.
- Shop façade/interior 2D photo panels and real interior rooms are NOT implemented. Current shop geometry and interaction need redesign; old code teleports the player to the world center.
- High-quality rigged 3D character models and real walk/run animation clips are NOT implemented; current characters are primitive meshes.
- No real-device performance profiling or Android gameplay test has been completed.
- The temporary generated app icon is not a final custom Diva logo.
- No validated Unity APK is available.

## Build pipeline distinction
- `.github/workflows/android.yml` currently builds the **Godot project at repository root**, not `UnityProject/`.
- Latest confirmed completed workflow (run 49177207030): Android SDK setup and SDK package install succeeded; Godot download, template install, editor import succeeded; Android export failed with a blank configuration error.
- The likely cause was ETC2/ASTC import disabled. This was enabled in `project.godot` in commit 5dfc916fb5cb04f545f38929fa128e2b4b9f4003.
- A new run was queued after that change: 49178031807. Check its final result before claiming export success.
- The Unity project is built through the user's Unity Cloud Build configuration, not the root Godot workflow. These two build paths must not be confused.

## Next implementation order
1. Check run 49178031807 result and read export logs if it still fails.
2. Fix shop architecture/entry/exit and add separate exterior/interior 2D texture planes; do not use a solid full-cube shop with a teleport-to-center shortcut.
3. Replace primitive avatar/NPCs with original rigged mobile-ready models and animation clips.
4. Deploy Worker with the user's Cloudflare account, set WorkerUrl, then test save/load on two app sessions and offline fallback.
5. Add mobile performance budgets (shared materials, object pooling/instancing, limited shadows, LOD/culling) and test on the actual Android device.
6. Validate Unity compile/build and test portrait/landscape startup, UI touch, shop interactions, persistence and performance before sharing an APK.

## Verification honesty
Static source inspection is not a Unity compile. A green Godot workflow is not a Unity build. A configured Worker is not a deployed Worker. Never claim "100% identical", "error-free", or "tested on device" without evidence.


## 2026-12-14 mobile prototype updates (source changes committed)
- `DivaWorldBootstrap.cs`: shop ground floors rebuilt as wall segments with an actual doorway gap; storefront window now has an opaque illustrated 2D poster; upper floors retain solid building collision; player arms/legs now receive a procedural walk swing; joystick input is normalized against the full joystick area.
- `DivaGameplaySystems.cs`: shop interaction now moves the player to a separate enclosed interior room; the interior uses an opaque 2D illustrated outdoor backdrop instead of a live view; exit returns to the actual selected shop entrance; NPCs now have arms/legs and light wandering/limb motion.
- These are procedural Unity primitive meshes and runtime-generated 2D illustrations, not professionally modeled/rigged character assets or photographic textures.
- The interior room and controls have not been tested in Unity Editor or on a phone. Verify the doorway orientation, CharacterController transitions, joystick touch and camera behavior in the next build.
- No actual Unity compilation or APK test was available during these source edits. Balanced-brace checks passed, but they are not a compiler.
