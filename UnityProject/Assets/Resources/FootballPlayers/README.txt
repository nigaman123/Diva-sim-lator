FOOTBALL BETA ASSETS

The Android build workflow downloads these real 3D assets into this folder before Unity imports the project:
- SoccerPlayerCharacter.fbx — realistic football player model, mid-stride pose.
- ClassicSoccerBall.fbx — textured football model.

Both are published by Mint under CC0 1.0, so they are free to use and modify. Sources:
https://mint.gg/free-3d-models/soccer-player-character
https://mint.gg/free-3d-models/classic-soccer-ball

Important: these two Mint models are static meshes, not rigged animated characters. The player model moves around the pitch in its supplied running pose; it does not yet have a true run/kick animation cycle. The existing Kenney animated-character pack remains only as a fallback if the soccer player FBX is missing.

The ball is an independent Rigidbody and is not attached to a player's foot. The stadium architecture pack has not yet been imported.
