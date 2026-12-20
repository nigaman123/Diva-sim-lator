# KEKO SIMULATOR — free human character setup

## Selected character pack

**Quaternius Universal Base Characters**
- Official page: https://quaternius.com/packs/universalbasecharacters
- Use the free **Standard** download only; do not select the paid Source version.
- CC0 license: free for personal and commercial projects.
- Six game-ready human base models with Humanoid rigs.
- Twenty hairstyles and animation-friendly topology.
- FBX and glTF formats; use FBX for the current Unity import path.
- Average model complexity is about 13,000 triangles: detailed stylized humans, not cubes or primitive block people.

## Import into Unity

1. Download and extract the free Standard pack.
2. Copy the FBX character models into `UnityProject/Assets/QuaterniusCharacters`.
3. Wait for Unity to finish importing.
4. Open **Tools → Keko Simulator → Free Character Pack Installer**.
5. Select the Regular Male model for **Player model**.
6. Add different human models in the NPC slots.
7. Click **Install free character models**.

The installer saves the player prefab to `Assets/Resources/Characters/KekoPlayer.prefab` and NPC prefabs to `Assets/Resources/Characters/People`. The runtime already loads those exact locations.

## Animation

The base characters use a Humanoid rig and are compatible with the free Quaternius Universal Animation Library:
https://quaternius.com/packs/universalanimationlibrary.html

Import compatible idle, walk and run clips, create/assign a Humanoid Animator Controller, and test the model in Play Mode. The model import alone does not prove that animations are correctly assigned.

## Important verification

The character model files are not committed to this repository. They must be imported before the final player/NPC appearance can be verified. Confirm:
- The player prefab has visible renderers and correct scale.
- NPC prefabs use different models.
- Materials and textures render correctly.
- Humanoid rig mapping succeeds.
- Idle/walk/run animations play.
- The Android build runs smoothly on the target device.
