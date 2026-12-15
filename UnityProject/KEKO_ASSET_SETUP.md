# Keko Simulator — selected asset setup

## Selected city
The project uses the Kenney City Kit Suburban + Kenney Modular Buildings set, with ambientCG PBR ground/surface maps. These are permissively licensed assets. The existing city builder already tries to load the imported suburban building FBXs and tree models, and falls back to its procedural geometry when an asset is absent.

1. Open `UnityProject` in the Unity Editor.
2. Run **Tools → Keko Simulator → Download and Import Ready Assets**.
3. Wait for the FBX and texture import to finish. Check the Console for import errors.

## Selected characters (the two Asset Store packs are paid)
- Player: Advanced People Pack 2.
- NPCs: Low Poly Animated People.

The paid packs are not included in this repository. After obtaining and importing them through your Unity Asset Store account:

1. Open **Tools → Keko Simulator → Character Pack Installer**.
2. Drag one Advanced People Pack 2 character prefab into **Player prefab**.
3. Drag up to 12 Low Poly Animated People prefabs into the NPC list. Prefer varied adult human characters with casual/streetwear outfits.
4. Click **Install selected character prefabs**.
5. The player prefab is copied to `Assets/Resources/Characters/KekoPlayer.prefab`; NPC prefabs are copied to `Assets/Resources/Characters/LowPolyPeople/`.
6. Reimport and run the scene. The player loader uses the custom prefab when present; NPCs use the selected Low Poly prefabs when present. If the folders are empty, the procedural fallbacks remain active.

For best results, select upright humanoid prefabs facing Unity forward (+Z), with feet near the model origin. Keep animation controllers on NPC prefabs if the pack provides them.

## Honest build status
Importing these files does not by itself validate the scene. Run a Unity Editor playtest and an Android build after importing. The repository does not include the paid model pack files, and this setup cannot purchase them or download them from a user's Asset Store account.
