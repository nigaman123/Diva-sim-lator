# KEKO SIMULATOR — Unity character-first project

Unity 6 Android project. The current startup is intentionally a clean character preview:
- Empty Main scene in the repository.
- Landscape Android orientation; Unity splash screen disabled.
- One imported, rigged human character from the free Quaternius Universal Base Characters pack.
- A simple preview floor, directional light and third-person camera.
- No city, neighbourhood, NPC crowd, shops or gameplay systems are started in this first stage.

## Character source
The repository includes the free Quaternius FBX models and their texture files under
`Assets/QuaterniusCharacters`. The pack is CC0 and the models use a Humanoid rig.
The current prefab installer automatically creates:
- `Assets/Resources/Characters/KekoPlayer.prefab`
- `Assets/Resources/Characters/People/NPC_00.prefab`
- `Assets/Resources/Characters/People/NPC_01.prefab`

Open the project with Unity 6000.0.0f1 and wait for asset import. If the prefabs are not created,
run **Tools → Keko Simulator → Install Bundled 3D Characters**. The visible player is loaded
from the imported FBX prefab; no code-generated cube/primitive person is used as a fallback.

## Current limitations
- Imported model and textures are included, but visual appearance and Humanoid mapping still need
  an actual Unity Editor/Play Mode check.
- Animation clips/controller have not yet been assigned or verified.
- The old gameplay scripts are retained for later stages, but they are not auto-started.
- City/environment downloads are disabled in the Android build workflow for this character-only stage.

## Android build
The GitHub Actions workflow requires repository secrets `UNITY_LICENSE`, `UNITY_EMAIL`,
and `UNITY_PASSWORD`. It builds an Android APK and publishes the APK as a release asset
and a workflow artifact. A successful source audit is not a substitute for a Unity compile
or a physical-device test.
