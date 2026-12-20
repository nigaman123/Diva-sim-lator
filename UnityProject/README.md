# KEKO SIMULATOR — Unity Mobile Project

Unity 6 project targeting Android in landscape orientation.

## Project structure
- `Assets/Scenes`: Unity scenes.
- `Assets/Scripts`: gameplay, player, NPC, UI, audio, save and world systems.
- `Assets/Editor`: Android build settings and free-asset import tools.
- `Assets/Resources`: runtime resources, shaders and imported character prefabs.
- `Packages`: Unity package manifest.
- `ProjectSettings`: Unity project and build settings.
- `Tools`: source audit and CC0 environment asset downloader.

## Character art direction
Use detailed, rigged stylized human 3D models with recognizable human proportions. Do not use cubes, primitive block people, or placeholder geometric characters as final player/NPC models.

The selected free character source is **Quaternius Universal Base Characters**:
https://quaternius.com/packs/universalbasecharacters

Use the free Standard download. It is CC0, supports Humanoid retargeting, and includes six base human models plus mix-and-match hairstyles. Import the FBX models into Unity, then use **Tools → Keko Simulator → Free Character Pack Installer** to create player and NPC prefabs. The character files are not bundled in this repository and must be imported before the final visual test.

## Environment assets
The Android workflow downloads free CC0 environment assets:
- Kenney City Kit Suburban.
- Kenney Modular Buildings.
- ambientCG PBR surface maps.
- Kenney UI Pack.

The city asset importer checks that the downloaded prefab set is present before reporting success.

## Implemented in source
- Neighbourhood scene with roads, plaza, fountain, benches, trees and storefronts.
- Player/NPC systems, mobile joystick, camera orbit and interaction controls.
- Motorcycle controls, garage, upgrades and riding systems.
- Clothing, jobs, missions, wallet, needs, day/night and save systems.

## Build and verification
- Unity version: 6000.0.0f1.
- The Unity Android workflow requires repository Actions secrets `UNITY_LICENSE`, `UNITY_EMAIL`, and `UNITY_PASSWORD` and must be manually dispatched.
- The source audit checks source structure and expected feature hooks. It is not a Unity Editor compile, Android APK build, or physical-device playtest.
- Always verify compilation, imported model materials, humanoid rig, animations and Android performance before calling a build complete.
