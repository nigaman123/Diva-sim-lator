# KEKO SIMULATOR — bundled human character setup

## Selected free pack

**Quaternius Universal Base Characters**
- Official pack: https://quaternius.com/packs/universalbasecharacters
- Free Standard content; CC0 license.
- Six base human variants in the full pack, with Humanoid rigs and mix-and-match hairstyles.
- The repository currently bundles two FBX character models plus their texture maps.
- Stylized human proportions; not cubes or primitive block characters.

## Automatic Unity setup

The FBX models are already stored in `Assets/QuaterniusCharacters`.
After Unity 6000.0.0f1 imports the assets, the editor setup creates the player and two NPC prefabs.

If automatic setup does not run, use:
**Tools → Keko Simulator → Install Bundled 3D Characters**

Expected output:
- `Assets/Resources/Characters/KekoPlayer.prefab`
- `Assets/Resources/Characters/People/NPC_00.prefab`
- `Assets/Resources/Characters/People/NPC_01.prefab`

## Verification still required

The FBX files being present does not prove Unity imported them correctly. In Unity Editor, verify:
- Player prefab has visible renderers and correct scale.
- Textures/materials render correctly.
- Model Rig is set to Humanoid and avatar mapping succeeds.
- A Play Mode preview displays the imported model.

Animation clips/controller are a separate next step and are not yet assigned in this project.
