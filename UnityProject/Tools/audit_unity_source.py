from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[2]
UNITY = ROOT / "UnityProject"
ASSETS = UNITY / "Assets"
SCRIPTS = ASSETS / "Scripts"
EDITOR = ASSETS / "Editor"

def require(label, condition):
    if condition:
        print(f"PASS: {label}")
        return True
    print(f"FAIL: {label}")
    return False

def main():
    world = (SCRIPTS / "DivaWorldBootstrap.cs").read_text(encoding="utf-8")
    gameplay = (SCRIPTS / "DivaGameplaySystems.cs").read_text(encoding="utf-8")
    installer = (EDITOR / "KekoCharacterAutoSetup.cs").read_text(encoding="utf-8")
    preflight = (EDITOR / "KekoCharacterBuildPreprocessor.cs").read_text(encoding="utf-8")
    locomotion = (SCRIPTS / "KekoRiggedLocomotion.cs").read_text(encoding="utf-8")
    town_npc = (SCRIPTS / "KekoTownNpc.cs").read_text(encoding="utf-8")
    downloader = (UNITY / "Tools" / "download_cc0_assets.py").read_text(encoding="utf-8")
    android = (EDITOR / "DivaAndroidBuildSettings.cs").read_text(encoding="utf-8")
    scene = (ASSETS / "Scenes" / "Main.unity").read_text(encoding="utf-8")
    build_settings = (UNITY / "ProjectSettings" / "EditorBuildSettings.asset").read_text(encoding="utf-8")
    workflow = (ROOT / ".github" / "workflows" / "unity-android.yml").read_text(encoding="utf-8")
    manifest = (UNITY / "Packages" / "manifest.json").read_text(encoding="utf-8")
    version = (UNITY / "ProjectSettings" / "ProjectVersion.txt").read_text(encoding="utf-8")
    model_dir = ASSETS / "QuaterniusCharacters"
    model_files = list(model_dir.glob("*.fbx"))
    texture_files = list((model_dir / "Textures").glob("*.png"))
    player_method = world.split("void BuildPlayer(){", 1)[-1].split("    // Load the imported humanoid player prefab.", 1)[0]
    start_method = world.split("void Start(){", 1)[-1].split("static Shader ResolveDivaShader()", 1)[0]

    checks = [
        require("Unity 6 project version is pinned", "6000.0.0f1" in version),
        require("Unity project folders and Android build settings exist",
                all((UNITY / p).exists() for p in ("Assets", "Packages", "ProjectSettings", ".gitignore"))),
        require("Quaternius FBX character models are bundled", len(model_files) >= 2),
        require("character texture maps are bundled", len(texture_files) >= 3),
        require("automatic installer configures the realistic CC0 player as a Humanoid",
                "ModelImporterAnimationType.Human" in installer and
                "man-base-character-rigged.fbx" in installer and "KekoPlayer.prefab" in installer),
        require("realistic CC0 player FBX is downloaded with its license",
                "grab3d.com/dl/man-base-character-rigged/man-base-character-rigged.fbx" in downloader and
                "GRAB3D-CC0-LICENSE.txt" in downloader and
                "man-base-character-rigged.fbx" in downloader),
        require("player animator controller uses imported walk and run clips",
                "CreatePlayerController()" in installer and "name.Contains(\"walk\")" in installer and
                "name.Contains(\"run\")" in installer and "AnimatorState running" in installer and
                'avatar.SetFloat("MoveSpeed"' in locomotion),
        require("player setup instantiates the imported prefab and has no procedural person geometry",
                "TryLoadCustomPlayerModel(root.transform);" in player_method and
                "CreatePrimitive" not in player_method and
                'Resources.Load<GameObject>("Characters/KekoPlayer")' in world),
        require("missing or invalid player assets stop startup instead of leaving an invisible player",
                "throw new InvalidOperationException(\"KekoPlayer prefab is missing" in world and
                "no visible renderer mesh" in world and "valid Humanoid Animator Avatar" in world),
        require("build preflight creates and validates the imported player and both NPC prefabs",
                "KekoCharacterBuildPreprocessor" in preflight and
                "BuildFailedException" in preflight and
                "Characters/People/NPC_00" in preflight and "Characters/People/NPC_01" in preflight and
                "KekoCharacterAutoSetup.InstallBundledCharacters()" in preflight),
        require("town spawns imported Humanoid pedestrians with rigged locomotion",
                "SpawnTownNpcs();" in world and "Characters/People/NPC_00" in world and
                "Characters/People/NPC_01" in world and "walker.Configure" in world and
                "class KekoTownNpc" in town_npc and "SetMotion(true" in town_npc),
        require("town environment uses imported street trees, planters, paths and fences",
                "BuildImportedStreetProps();" in world and
                "Imported Kenney street tree" in world and
                "Imported Kenney village path stones" in world),
        require("startup initializes the world materials and builds the full town-village map",
                "InitializeWorldMaterials();" in start_method and "BuildCity();" in start_method and
                "BuildPlayer();" in start_method and "BuildCamera();" in start_method and "BuildUI();" in start_method),
        require("player and town NPCs use imported Humanoid locomotion without generated player clothing",
                "KekoRiggedLocomotion" in world and "riggedAnimator.Initialize(customAnimator)" in world and
                "BuildStarterOutfit" not in locomotion and
                "AddWearableCapsule" not in locomotion and
                "Initialize(Animator source, bool addStarterOutfit = false)" in locomotion),
        require("camera sits just above and behind the player, avoids walls and auto recenters",
                "pitch=8f,distance=4.2f" in world and "CameraReturnDelay=6f" in world and
                "SetMovementDirection(move,v.y)" in world and "SphereCastNonAlloc(look,.30f" in world and
                "return target.position+worldOffset;" in world and
                "target.TransformPoint(localOffset)" not in world and
                "touch.position.x>Screen.width*.43f" not in world),
        require("main character is not modified with generated clothing or accessories",
                "BuildStarterOutfit" not in locomotion and "Keko crossbody bag" not in locomotion and
                "Keko black cap crown" not in locomotion),
        require("walk and run animations blend smoothly and include foot articulation",
                "Mathf.MoveTowards(moveBlend" in locomotion and
                "Mathf.MoveTowards(runBlend" in locomotion and
                "HumanBodyBones.LeftFoot" in locomotion and
                "Blend(leftFoot" in locomotion and
                "avatar.SetFloat(\"MoveSpeed\"" in locomotion),
        require("joystick horizontal direction is corrected",
                "Vector3 move=r*v.x+f*v.y;" in world),
        require("inventory contains a 33-bead tasbih with a Turkish flag and hand-held sway",
                (SCRIPTS / "KekoTasbihInventory.cs").exists() and
                "BeadCount = 33" in (SCRIPTS / "KekoTasbihInventory.cs").read_text(encoding="utf-8") and
                "CreateTurkishFlagTexture" in (SCRIPTS / "KekoTasbihInventory.cs").read_text(encoding="utf-8") and
                "SALLA" in (SCRIPTS / "KekoTasbihInventory.cs").read_text(encoding="utf-8") and
                "inventory.Initialize(player)" in world),
        require("imported building and village sign text uses readable orientations",
                "assetSign.transform.localScale=new Vector3(-1f,1f,1f)" in world and
                "signObject.transform.rotation=Quaternion.Euler(0f,90f,0f)" in world),
        require("camera pinch zoom ignores touches on the joystick and HUD",
                "firstOverUI" in world and "secondOverUI" in world and
                "if(!firstOverUI&&!secondOverUI)" in world),
        require("joystick pointer handling is isolated and resets on release",
                "class TouchStick:MonoBehaviour,IPointerDownHandler,IDragHandler,IPointerUpHandler" in world and
                "if(e.pointerId!=pointer)return" in world and "public void ResetInput()" in world),
        require("full-map ground is a solid walkable platform",
                'B("Continuous ground"' in world and "new Vector3(180,.5f,340)" in world),
        require("gameplay systems are retained but not auto-started",
                "Gameplay systems are intentionally not auto-started" in gameplay and
                "RuntimeInitializeOnLoadMethod" not in gameplay),
        require("Main scene is included in Android build settings",
                "Assets/Scenes/Main.unity" in build_settings),
        require("Android orientation and Unity splash settings are configured",
                'PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft' in android and
                "PlayerSettings.SplashScreen.showUnityLogo = false" in android),
        require("Android workflow downloads the CC0 environment before building",
                "download_cc0_assets.py" in workflow and "Download CC0 3D environment" in workflow),
        require("town-village map includes named shops, five apartment floors and rural houses",
                "void Shop(" in world and "BAKKAL" in world and "ÇAY OCAĞI" in world and
                "Imported shop building" in world and "void BuildVillageDistrict()" in world and
                "BuildVillageDistrict();" in world and "BuildImportedModularDistrict();" in world),
        require("imported Kenney modular towers and village houses are placed in the world",
                "building-sample-tower-a" in world and "building-sample-house-a" in world and
                "Environment/Modular/" in world and "PlaceImportedBuilding(" in world),
        require("shop exteriors use imported modular tower FBX assets and readable Turkish signs",
                "Imported shop building" in world and "building-sample-tower-a" in world and
                "sign.text=StoreName(index)" in world and "MakeShopPoster(index)" not in world),
        require("main road network is built from downloaded Kenney CC0 road FBX tiles",
                "BuildImportedRoadNetwork();" in world and "PlaceImportedRoadTile(\"road-straight\"" in world and
                "PlaceImportedRoadTile(\"road-crossroad\"" in world and
                "props/kenney-city-kit-roads/License.txt" in downloader and
                "road-straight road-straight-half road-crossroad" in downloader),
        require("player has mobile solo punch and kick animations with animation-only NPC reactions",
                'CreateActionButton(co.transform,"YUMRUK"' in world and
                'CreateActionButton(co.transform,"TEKME"' in world and
                "PlayNonContactAction" in locomotion and "PlayerActionTriggered?.Invoke(transform.position)" in locomotion and
                "animation only; NPC reactions are animation-triggered, with no hitbox or physical contact detection" in locomotion),
        require("nearby NPCs flee only when the player performs a punch or kick animation",
                "PlayerActionTriggered += ReactToPlayerAction" in town_npc and
                "PlayerActionTriggered -= ReactToPlayerAction" in town_npc and
                "Vector3.Distance(actor.position, playerPosition) > 7.5f" in town_npc and
                "fleeRemaining = 3.8f" in town_npc and "4.2f * Time.deltaTime" in town_npc and
                "walker.Configure(npc.transform.position,i*.37f,.62f+(i%3)*.08f,player)" in world),
        require("required Unity animation/audio/physics/UI modules are declared",
                all(x in manifest for x in ("com.unity.modules.animation", "com.unity.modules.audio",
                                            "com.unity.modules.physics", "com.unity.ugui"))),
    ]
    if not all(checks):
        print("Unity character-stage source audit failed.")
        return 1
    print(f"Unity character-stage source audit passed: {len(checks)} checks. This is not a Unity compile or device test.")
    return 0

if __name__ == "__main__":
    sys.exit(main())
