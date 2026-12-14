# Diva Simulator — Unity 6 Android project

This is the mobile Unity edition. The original Godot project in the repository root is preserved separately.

## Current prototype systems
- Landscape mobile layout, camera-relative movement, touch joystick, camera orbit and camera obstruction handling.
- Procedural 3D neighbourhood with roads, a plaza, ten individually named storefronts, distinct shop accents and different interiors.
- Eight walking neighbourhood residents, three diva rivals, and ten shopkeeper characters created inside their stores.
- Story deliveries, multi-stop delivery jobs, and multi-step cleanup or arrangement jobs. Job payouts are clamped to **140–160 TL**.
- Slow shop relationships: the first conversation gives no points; later conversations add at most one point every ten minutes per store; finishing a shop job adds one point.
- Wallet, fame, inventory, a 300 TL loan with 330 TL repayment, story and rival progress, and local PlayerPrefs saving.
- Main menu, settings, neighbourhood map, minimap, district labels, in-game clock, day/night lighting, notebook and a ten-contestant diva stage.
- Optional procedural footstep sound with a settings toggle.

## Project setup
- Unity Editor version recorded in ProjectSettings/ProjectVersion.txt: **6000.0.0f1**.
- Open the UnityProject folder as the Unity project.
- The enabled Android build scene is Assets/Scenes/Main.unity. Most of the prototype world is generated at runtime by the bootstrap scripts.
- Android product name, package identifier, landscape orientation, splash-screen setting and generated application icon are configured by Assets/Editor/DivaAndroidBuildSettings.cs.

## Save and cloud status
- Local progress saves through PlayerPrefs.
- Cloudflare Worker code and validation tests are present, but cloud synchronization is not live until a Worker/KV deployment is configured and DivaCloudSave.WorkerUrl is set.
- The repository root Build Android APK workflow builds the separate Godot project; it is not a Unity Android build.

## Verification limits
- GitHub Actions runs a 16-check static source audit covering C# delimiters, shop and NPC counts, rewards, affinity, debt, map/time, day/night and camera collision code.
- A static audit is not a C# compilation. No Unity Editor compile, Unity Build Automation run, Android APK from this Unity project, or physical-device gameplay test has been completed.
- Characters, buildings and props are original procedural primitive-based models. This is a prototype foundation, not finished professional rigged art. It follows broad neighbourhood-simulation ideas without copying another game's protected assets, characters, map or UI.
