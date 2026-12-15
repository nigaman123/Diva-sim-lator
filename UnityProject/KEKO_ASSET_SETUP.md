# Keko Simulator — free assets only

No paid Asset Store package is required or selected.

## City and environment (free CC0)
The Android build downloads these free assets automatically:
- Kenney City Kit Suburban — buildings, trees, fences and street props.
- Kenney Modular Buildings — modular walls, windows, doors and roof pieces.
- ambientCG surface maps — asphalt, brick, concrete, grass, ground and metal PBR textures.
- Kenney UI Pack — interface sprites.

All downloaded environment packs are permissively licensed; the Kenney packs and ambientCG maps are CC0. The download step is part of `.github/workflows/unity-android.yml`.

## Player model (free CC0)
**Quaternius Universal Base Characters** — six Humanoid-rigged bases and 20 hairstyles; 5.0/5 from 21 ratings on the itch.io listing. Download the Standard ZIP at no cost; do not choose the optional paid Source ZIP.
Official page: https://quaternius.itch.io/universal-base-characters

## NPC models (free)
**City-Themed Low-Poly Characters – Free Pack** — five rigged city characters (casual urban, athlete, doctor, delivery worker and office worker), Mixamo-compatible and mobile optimized. Free on the Unity Asset Store.
Official page: https://assetstore.unity.com/packages/3d/characters/city-themed-low-poly-characters-free-pack-324242

## Free animations (CC0)
**Quaternius Universal Animation Library** — free Standard ZIP, humanoid locomotion and other animations, CC0.
Official page: https://quaternius.itch.io/universal-animation-library

## Import steps
1. Add the two free character packs above to the Unity project. The Quaternius Standard download is free; the optional Source version is not needed.
2. Open **Tools → Keko Simulator → Free Character Pack Installer**.
3. Choose the Regular Male base from Quaternius as **Player model**.
4. Add the five different City-Themed characters as NPCs.
5. Click **Install free character models**.

The installer creates actual Unity prefabs under `Assets/Resources/Characters`. It uses `PrefabUtility.SaveAsPrefabAsset`, so FBX model files are not merely renamed to `.prefab`.

## Honest status
The source project has free-asset integration code and a CC0 city downloader. The character model files are not committed to this repository until the free packs are imported into Unity. Importing and device testing are still required before calling the APK complete.
