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
        require("automatic installer configures Humanoid rigs and creates prefabs",
                "ModelImporterAnimationType.Human" in installer and
                "KekoPlayer.prefab" in installer and "NPC_00.prefab" in installer),
        require("player setup instantiates the imported prefab and has no procedural person geometry",
                "TryLoadCustomPlayerModel(root.transform);" in player_method and
                "CreatePrimitive" not in player_method and
                'Resources.Load<GameObject>("Characters/KekoPlayer")' in world),
        require("missing imported player prefab produces a clear error instead of a blocky fallback",
                "KekoPlayer prefab is missing" in world),
        require("startup initializes the world materials and builds the full town-village map",
                "InitializeWorldMaterials();" in start_method and "BuildCity();" in start_method and
                "BuildPlayer();" in start_method and "BuildCamera();" in start_method and "BuildUI();" in start_method),
        require("player receives rigged humanoid locomotion and starter outfit",
                "KekoRiggedLocomotion" in world and "riggedAnimator.Initialize(customAnimator)" in world and
                "BuildStarterOutfit" in (SCRIPTS / "KekoRiggedLocomotion.cs").read_text(encoding="utf-8")),
        require("camera sits just above and behind the player, avoids walls and auto recenters",
                "pitch=8f,distance=4.2f" in world and "CameraReturnDelay=6f" in world and
                "SetMovementDirection(move,v.y)" in world and "SphereCastNonAlloc(look,.30f" in world and
                "target.TransformPoint(localOffset)" in world and
                "touch.position.x>Screen.width*.43f" not in world),
        require("keko streetwear outfit uses smooth wearable meshes",
                "Keko black cap crown" in (SCRIPTS / "KekoRiggedLocomotion.cs").read_text(encoding="utf-8") and
                "Keko left trouser stripe" in (SCRIPTS / "KekoRiggedLocomotion.cs").read_text(encoding="utf-8")),
        require("walk and run animations blend smoothly and include foot articulation",
                "Mathf.MoveTowards(moveBlend" in (SCRIPTS / "KekoRiggedLocomotion.cs").read_text(encoding="utf-8") and
                "Mathf.MoveTowards(runBlend" in (SCRIPTS / "KekoRiggedLocomotion.cs").read_text(encoding="utf-8") and
                "HumanBodyBones.LeftFoot" in (SCRIPTS / "KekoRiggedLocomotion.cs").read_text(encoding="utf-8") and
                "Blend(leftFoot" in (SCRIPTS / "KekoRiggedLocomotion.cs").read_text(encoding="utf-8")),
        require("joystick horizontal direction is corrected",
                "Vector3 move=r*(-v.x)+f*v.y;" in world),
        require("tracksuit has three stripes on both sleeves",
                "Keko left sleeve stripe" in (SCRIPTS / "KekoRiggedLocomotion.cs").read_text(encoding="utf-8") and
                "Keko right sleeve stripe" in (SCRIPTS / "KekoRiggedLocomotion.cs").read_text(encoding="utf-8")),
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
        require("town-village map includes imported residential blocks, named shops and a rural district",
                "TryBuildCityAsset(" in world and "building-type-" in world and
                "void Shop(" in world and "BAKKAL" in world and "ÇAY OCAĞI" in world and
                "void BuildVillageDistrict()" in world and "BuildVillageDistrict();" in world),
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
