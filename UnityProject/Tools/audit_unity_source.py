from pathlib import Path
import ast
import re
import sys

ROOT = Path(__file__).resolve().parents[2]
SCRIPTS = ROOT / "UnityProject" / "Assets" / "Scripts"
WORLD_PATH = SCRIPTS / "DivaWorldBootstrap.cs"
GAME_PATH = SCRIPTS / "DivaGameplaySystems.cs"
SAVE_PATH = SCRIPTS / "DivaCloudSave.cs"
WORKER_PATH = ROOT / "cloud-save" / "src" / "index.js"
RIG_PATH = SCRIPTS / "DivaRiggedCharacter.cs"
COLLISION_PATH = SCRIPTS / "DivaCollisionRelay.cs"
POLE_PATH = SCRIPTS / "DivaWobblePole.cs"
HUMANOID_PATH = SCRIPTS / "DivaHumanoidAnimator.cs"
IMPORTER_PATH = ROOT / "UnityProject" / "Assets" / "Editor" / "DivaRiggedModelImporter.cs"
AUDIO_PATH = SCRIPTS / "DivaAudioManager.cs"
TEXTURE_IMPORTER_PATH = ROOT / "UnityProject" / "Assets" / "Editor" / "KekoAssetTextureImporter.cs"
TEXTURE_FACTORY_PATH = SCRIPTS / "DivaTextureFactory.cs"
FALLBACK_SHADER_PATH = ROOT / "UnityProject" / "Assets" / "Resources" / "DivaFallback.shader"
BLENDER_PATH = ROOT / "UnityProject" / "Tools" / "generate_rigged_roach.py"

def require(label, condition):
    if not condition:
        print(f"FAIL: {label}")
        return False
    print(f"PASS: {label}")
    return True

def initializer(source, marker):
    start = source.find(marker)
    if start < 0:
        raise ValueError(f"Missing initializer: {marker}")
    opening = source.find("{", start)
    closing = source.find("};", opening)
    if opening < 0 or closing < 0:
        raise ValueError(f"Malformed initializer: {marker}")
    return source[opening + 1:closing]

def count_strings(block):
    return len(re.findall(r'"(?:\\.|[^"\\])*"', block))

def balanced_csharp(source):
    pairs = {")": "(", "]": "[", "}": "{"}
    stack = []
    state = "code"
    i = 0
    while i < len(source):
        ch = source[i]
        nxt = source[i + 1] if i + 1 < len(source) else ""
        if state == "line":
            if ch == "\n":
                state = "code"
        elif state == "block":
            if ch == "*" and nxt == "/":
                state = "code"
                i += 1
        elif state == "string":
            if ch == "\\":
                i += 1
            elif ch == '"':
                state = "code"
        elif state == "char":
            if ch == "\\":
                i += 1
            elif ch == "'":
                state = "code"
        else:
            if ch == "/" and nxt == "/":
                state = "line"
                i += 1
            elif ch == "/" and nxt == "*":
                state = "block"
                i += 1
            elif ch == '"':
                state = "string"
            elif ch == "'":
                state = "char"
            elif ch in "([{":
                stack.append(ch)
            elif ch in ")]}":
                if not stack or stack.pop() != pairs[ch]:
                    return False
        i += 1
    return state not in ("string", "char", "block") and not stack

def main():
    world = WORLD_PATH.read_text(encoding="utf-8")
    game = GAME_PATH.read_text(encoding="utf-8")
    save = SAVE_PATH.read_text(encoding="utf-8")
    worker = WORKER_PATH.read_text(encoding="utf-8")
    rig = RIG_PATH.read_text(encoding="utf-8")
    collision = COLLISION_PATH.read_text(encoding="utf-8")
    pole = POLE_PATH.read_text(encoding="utf-8")
    humanoid = HUMANOID_PATH.read_text(encoding="utf-8")
    importer = IMPORTER_PATH.read_text(encoding="utf-8")
    audio = AUDIO_PATH.read_text(encoding="utf-8")
    texture_importer = TEXTURE_IMPORTER_PATH.read_text(encoding="utf-8")
    texture_factory = TEXTURE_FACTORY_PATH.read_text(encoding="utf-8")
    fallback_shader = FALLBACK_SHADER_PATH.read_text(encoding="utf-8")
    blender_generator = BLENDER_PATH.read_text(encoding="utf-8")
    map_script = (SCRIPTS / "DivaMapTap.cs").read_text(encoding="utf-8")
    editor_build = (ROOT / "UnityProject" / "ProjectSettings" / "EditorBuildSettings.asset").read_text(encoding="utf-8")
    android_settings = (ROOT / "UnityProject" / "Assets" / "Editor" / "DivaAndroidBuildSettings.cs").read_text(encoding="utf-8")
    scene_meta = (ROOT / "UnityProject" / "Assets" / "Scenes" / "Main.unity.meta").read_text(encoding="utf-8")
    results = []

    for path, source in (
        (WORLD_PATH, world),
        (GAME_PATH, game),
        (SAVE_PATH, save),
        (SCRIPTS / "DivaMapTap.cs", map_script),
        (RIG_PATH, rig),
        (COLLISION_PATH, collision),
        (POLE_PATH, pole),
        (HUMANOID_PATH, humanoid),
        (IMPORTER_PATH, importer),
        (AUDIO_PATH, audio),
        (TEXTURE_IMPORTER_PATH, texture_importer),
        (TEXTURE_FACTORY_PATH, texture_factory),
    ):
        results.append(require(f"{path.name}: balanced C# delimiters", balanced_csharp(source)))

    store_names = initializer(world, "string[] names={")
    shop_names = initializer(game, "readonly string[] shopNames=")
    shop_owners = initializer(game, "readonly string[] shopOwners=")
    resident_names = initializer(game, "string[] names =")
    spots = initializer(game, "Vector3[] spots=")
    tops = initializer(game, "Color[] tops=")
    hairs = initializer(game, "Color[] hairs=")
    skins = initializer(game, "Color[] skins=")

    results.append(require("10 unique physical storefront labels", count_strings(store_names) == 10))
    results.append(require("10 gameplay shop names and 10 shop owners", count_strings(shop_names) == 10 and count_strings(shop_owners) == 10))
    results.append(require("12 regular residents plus 3 rivals", "const int NeighbourCount=12;" in game and count_strings(resident_names) == 15 and spots.count("new Vector3(") == 15))
    results.append(require("matching visual data for all 15 NPCs", tops.count("new Color(") == 15 and hairs.count("new Color(") == 15 and skins.count("new Color(") == 15))
    results.append(require("right and left storefronts use distinct indices", "i+(side==1?5:0)" in world))
    results.append(require("delivery jobs can target all 8 regular residents", "rng.Next(0,NeighbourCount)" in game and "jobTarget=(giver.index+offset)%NeighbourCount" in game and "rng.Next(0,5)" not in game))
    results.append(require("all job rewards are bounded to 140–160 TL", "Mathf.Clamp(activeJobReward,140,160)" in game and all(x in game for x in ("rng.Next(140,161)", "rng.Next(150,161)", "rng.Next(146,157)", "rng.Next(140,151)"))))
    results.append(require("slow shop affinity: no first-chat points, max +1 per 10 minutes, +1 per job", "TimeSpan.FromMinutes(10).Ticks" in game and "if(!firstConversation)" in game and game.count("shopAffinity[shopIndex]+1") >= 1 and game.count("shopAffinity[index]+1") >= 1))
    results.append(require("loan and repayment values are persisted in local/cloud save", "money+=300;debt=330" in game and "money-=debt;debt=0" in game and "public int debt" in save and "debt" in worker))
    results.append(require("minimap, player direction, district label and game clock exist", all(x in game for x in ("BuildMinimap(go.transform)", "minimapPlayerMarker.localRotation", "ÇARŞI", "GÜN "))))
    results.append(require("day/night lighting is driven by the saved game clock", all(x in world for x in ("void UpdateDayNight()", "worldTimeMinutes/1440f", "PlayerPrefs.GetFloat(\"diva_world_time\",480f)", "AdvanceWorldTimeHours"))))
    results.append(require("camera uses non-allocating obstruction checks, vehicle framing and touch zoom", "Physics.SphereCastNonAlloc" in world and "ResolveCameraPosition" in world and "SetRideMode" in world and "Input.touchCount>=2" in world))
    results.append(require("landscape orientation and mobile joystick exist", "Screen.orientation=ScreenOrientation.LandscapeLeft" in world and "TouchStick" in world))
    results.append(require("village district, rural fields and enterable village kahvehane exist", all(x in world for x in ("BuildVillageDistrict();", "void BuildVillageDistrict()", "KÖYÜMÜZE HOŞ GELDİN", "KÖY KAHVEHANESİ", "Village crop row")) and all(x in game for x in ("currentShopIsVillage", "KÖY KAHVEHANESİNE GİR", "shopInteriorDoor", "Köy kahvehanesine girdin."))))
    results.append(require("shops are walkable inside and controls unlock after closing menus", "worldBootstrap.SetMovementEnabled(true)" in game and "SetControlsLocked(false)" in game and "if(Vector3.Distance(player.position,shopInteriorDoor)<2.8f)" in game))
    results.append(require("right-side destination map has instant shop shortcuts and tracking marker", all(x in game for x in ("BuildDestinationShortcuts(go.transform)", "Right-side top-down neighbourhood map", "BAKKAL","TAMİRCİ","KÖY KAHVESİ","SetDestinationShortcut(int index)","minimapDestinationMarker","SetDestinationTarget("))))
    results.append(require("hidden forest hut has shamans, dog and night-only visitor", all(x in world for x in ("BuildNightHut();","void BuildNightHut()","Forest shaman elder","Forest shaman keeper","Friendly forest dog","nightGuest=CurrentHour>=23 || CurrentHour<5","IsNightHutGuestAvailable")) and all(x in game for x in ("EnterNightHut()","ExitNightHut()","OpenNightHutVisitor()","CollectNightHutSeal()","Gizemli Mühür"))))
    results.append(require("first- and third-person camera settings include visible first-person hands", all(x in world for x in ("SetFirstPerson(bool enabled)","BuildFirstPersonHands()","HidePlayerHead(true)","firstPersonHands.transform.localPosition","SetMoving(bool moving)")) and all(x in game for x in ("ToggleCameraMode()","KAMERA: 1. ŞAHIS","KAMERA: 3. ŞAHIS"))))

    results.append(require("joystick is moved inward and has a drift deadzone", "new Vector2(164,148)" in world and "magnitude<.12f" in world))
    asset_downloader = (ROOT / "UnityProject" / "Tools" / "download_cc0_assets.py").read_text(encoding="utf-8")
    results.append(require("expanded Kenney models and rural PBR maps are included in build preparation", 'for name in "abcdefghijklmnopqrstu":' in asset_downloader and "Metal063_2K-JPG" in asset_downloader))
    results.append(require("roughness textures are imported as linear data and used by the PBR shader", all(x in texture_importer for x in ('assetPath.EndsWith("_Roughness.jpg")', "importer.sRGBTexture = !")) and all(x in texture_factory for x in ('"_Roughness"', '"_UseRoughnessMap"', "realRoughness!=null ? 1f : 0f")) and all(x in fallback_shader for x in ('_RoughnessMap ("Roughness", 2D)', "_UseRoughnessMap", "1.0 - roughness"))))
    results.append(require("joystick hides while menus/dialogs lock player movement", "stick.gameObject.SetActive(enabled)" in world and "stick.ResetInput()" in world))
    results.append(require("no malformed literal newline tokens remain in character construction", not re.search(r";\\n\s+(?:Part|HumanPart)\(", world) and not re.search(r";\\n\s+(?:Part|HumanPart)\(", game)))

    results.append(require("Diva house and furnished bedroom exist", all(x in world for x in ("void BuildHome()", "BuildHome();", "HomeDoorPosition", "HomeBedPosition", "FAKİR EV", "Bedroom mattress"))))
    results.append(require("sleep enters/exits home and advances the clock", all(x in game for x in ("void EnterHome()", "void ExitHome()", "void OpenSleepMenu()", "IEnumerator SleepRoutine", "AdvanceWorldTimeHours(hours)"))))
    results.append(require("energy drains while moving, persists and slows tired movement", all(x in game for x in ('PlayerPrefs.GetInt("diva_energy",100)', 'PlayerPrefs.SetInt("diva_energy",energy)', "energyDrainTimer>=30f", "SetMovementMultiplier(energy<=15||hunger<=10||thirst<=10?.68f:1f)")) and "SetMovementMultiplier" in world))
    results.append(require("sleep restores energy and supports short rest", "StartSleep(8f,100)" in game and "StartSleep(2f,Mathf.Min(100,energy+35))" in game))
    results.append(require("rideable motorbike mounts, dismounts and reports speed", all(x in world for x in ("BuildMotorbike(", "public bool MountMotorbike(", "public void DismountMotorbike(", "CurrentSpeedKmh=0f;", "CurrentSpeedKmh=vehicleThrottle&&!vehicleBrake?baseSpeed*3.6f:0f;", "motorbikeInteractAfter")) and all(x in game for x in ("MountMotorbike(player)", "DismountMotorbike(player)", "CurrentSpeedKmh", "HIZ: "))))
    results.append(require("motorbike has separate hold-to-use gas and brake pedals", all(x in world for x in ('CreatePedal(co.transform,"GAZ"', 'CreatePedal(co.transform,"FREN"', "IPointerDownHandler,IPointerUpHandler,IPointerExitHandler", "SetVehiclePedalsVisible(true)", "SetVehiclePedalsVisible(false)", "vehicleThrottle&&!vehicleBrake", "if(vehicleBrake)baseSpeed=0f"))))
    results.append(require("motorbike wheelie and tuck controls exist; tuck adds speed and modes are exclusive", all(x in world for x in ('CreatePedal(co.transform,"ÖN KALDIR"', 'CreatePedal(co.transform,"YATARAK"', "vehicleWheelie?-17f", "vehicleTuck?9f", "(vehicleTuck?7f:0f)", "if(value)vehicleTuck=false", "if(value)vehicleWheelie=false"))))
    results.append(require("fountain-side public bench has 2-hour rest and 8-hour sleep", all(x in world for x in ("PublicBenchPosition", "IsNearPublicBench")) and all(x in game for x in ("OpenBenchSleepMenu()", "BenchSleepRoutine", "StartBenchSleep(2f", "StartBenchSleep(8f", "AdvanceWorldTimeHours(hours)"))))
    results.append(require("clothing shop includes exactly 5 tops, 5 pants, 5 shoes, 5 hats and 3 glasses", all(x in game for x in ('new[]{"Siyah parlak mont"', 'new[]{"Siyah bol pantolon"', 'new[]{"Siyah spor ayakkabı"', 'new[]{"Siyah kep"', 'new[]{"Siyah çerçeve gözlük"')) and all(x in game for x in ("KIYAFET DENE / SATIN AL", "BuyOrWearWardrobeItem()", "SaveWardrobeLook()", "keko_wardrobe_owned_"))))
    results.append(require("player wardrobe selections visibly update all pants, both shoes, hat and glasses", all(x in world for x in ("ApplyPlayerLook(int top,int pants,int shoes,int hat,int glasses)", "playerPantsRenderers", "playerShoesRenderers", "playerHats", "HumanHat", "Grey beanie", "Brown bucket hat", "playerGlasses[i].SetActive"))))
    results.append(require("wardrobe applies pants and shoe colours through the declared renderer arrays", "playerPantsRenderers[i].material.color=pantsColor" in world and "playerShoesRenderers[i].material.color=shoeColor" in world and not re.search(r"\bplayerPantsRenderer\b", world) and not re.search(r"\bplayerShoesRenderer\b", world)))
    results.append(require("hunger and thirst drain over time, persist, and affect movement", all(x in game for x in ('PlayerPrefs.GetInt("keko_hunger",100)', 'PlayerPrefs.GetInt("keko_thirst",100)', 'PlayerPrefs.SetInt("keko_hunger",hunger)', 'PlayerPrefs.SetInt("keko_thirst",thirst)', "survivalDrainTimer>=45f", "hunger<=10||thirst<=10"))))
    results.append(require("mechanic offers 10:00–17:00 five-place race with specified rewards and victory animation", all(x in game for x in ('"Tamirci"', '"Usta Rıza"', '"MOTOR YARIŞINA KATILMAK İSTER MİSİN?"', "OpenMotorRaceConfirmation()", "AcceptMotorRace()", "BeginMotorRace()", "UpdateMotorRace()", "FinishMotorRace()", "motorRacePoints", "motorRaceCheckpoint++", "hour>=10&&hour<17", "place==1?5000:place==2?2000:place==3?1500:place==4?1000:700", "PlayVictoryDance()")) and all(x in HUMANOID_PATH.read_text(encoding="utf-8") for x in ("PlayVictoryDance()", "victoryDanceEndsAt"))))
    results.append(require("wealthy uncle gives repeatable every-two-day spare-part collection mission", all(x in game for x in ("BuildRichUncle()", "OpenUncleMission()", "StartUncleMission()", "TryCollectUncleItem()", "keko_uncle_last_day", "uncleCollected*50", "Lost motorcycle spare part", "day-uncleLastMissionDay"))))
    results.append(require("poor house must be purchased and furniture purchases persist", all(x in game for x in ("OpenHomePurchaseMenu()", "BuyHome()", "keko_home_owned", "FAKİR EV SATIŞI", "OpenFurnitureMenu()", "BuyHomeFurniture(", "BuildHomeFurniture(", "keko_home_furniture_"))))


    results.append(require("wheelie and tucked riding animate the player body as well as the motorcycle", "SetVehicleTrick(vehicleTuck,vehicleWheelie)" in world and all(x in humanoid for x in ("SetVehicleTrick(bool isTucked,bool isWheelie)", "tucked ? 48f", "wheelie ? -15f"))))

    results.append(require("food, bottled water and fountain hydration can restore needs", all(x in game for x in ("void DrinkWater()", "void EatSnack()", "void DrinkFromFountain()", "waterCount--", "snackCount--", "thirst+40", "hunger+35", "thirst+20"))))


    results.append(require("NPC and shopkeeper character details/idle motion exist", all(x in game for x in ("Human face", "Shopkeeper head", "Shopkeeper work cap", "Shopkeeper reading glasses", "shopkeeperVisual.transform.rotation")) and "Human head" in world))
    results.append(require(
        "third-person human avatar has articulated limbs and animation states",
        all(x in world for x in ("void BuildPlayer()", "Dark jacket torso", "Human head", "Sneaker", "DivaHumanoidAnimator", "SetMotion(walking&&!IsRiding"))
        and all(x in humanoid for x in ("Configure(", "Quaternion.Euler(stride", "running ? 39f : 27f", "riding ? -24f : 0f"))
    ))
    results.append(require("plaza paving and trees have denser visual detail", all(x in world for x in ("z+=2", "x+=2", "Mature tree trunk", "Rounded leaf cluster", "Tree upper foliage"))))
    results.append(require("expanded city has two residential roads and ten apartment blocks", all(x in world for x in ("BuildOuterDistrict();", "void BuildOuterDistrict()", "void BuildResidentialBlock(", "Outer north residential road", "Outer south residential road", "Apartment rooftop water tank", "Apartment balcony rail"))))
    results.append(require("player and all 15 neighbourhood NPCs have extra keko face marks", all(x in world for x in ("Thick left keko eyebrow", "Right cheek black mark 1", "Chin stubble 1")) and all(x in game for x in ("Right cheek black spot 1", "Uneven keko eyebrow left", "Crooked keko mouth"))))

    # Regression guards for the Android compiler failure and user-owned player model slot.
    results.append(require("shoe sole material is declared before it is textured", world.find("Material sole=M(") >= 0 and world.find("Material sole=M(") < world.find("DivaTextureFactory.Apply(sole,")))
    results.append(require("optional user FBX player model overrides only the visual mesh and keeps a procedural fallback", all(x in world for x in ('Resources.Load<GameObject>("Characters/KekoPlayer")', "TryLoadCustomPlayerModel(root.transform);", "The built-in character remains active", "controller=root.AddComponent<CharacterController>()"))))

    results.append(require("cloud sync preserves local progress on equal revisions", "cloud.revision > local.revision" in save and "local.revision>=cloudRevision" in save))
    results.append(require("runtime materials always request the Resources shader fallback before Shader.Find", all(x in world for x in ('Resources.Load<Shader>("DivaFallback")', 'new Material(ResolveDivaShader())')) and all(x in game for x in ('Resources.Load<Shader>("DivaFallback")', 'new Material(ResolveDivaShader())'))))
    results.append(require("race standings use the actual displayed contestant names", "contestantName=people!=null&&i<people.Length?people[i].name" in game and "string[] rivals={" not in game))
    results.append(require("the home is marked on the expanded map", '"FAKİR EV"' in game and 'new Vector2(.5f,.73f)' in game and 'Mathf.Lerp(-84f,198f,uv.y)' in game))
    scene_meta_guid = re.search(r"(?m)^guid:\s*([0-9a-f]{32})\s*$", scene_meta)
    build_scene_guid = re.search(r"(?m)^\s*guid:\s*([0-9a-f]+)\s*$", editor_build)
    results.append(require("Main scene GUID matches its .meta file", scene_meta_guid is not None and build_scene_guid is not None and scene_meta_guid.group(1) == build_scene_guid.group(1)))
    results.append(require("Android scene, landscape, app name and splash settings are configured", "Assets/Scenes/Main.unity" in editor_build and "PlayerSettings.productName = \"Keko Simülatör\"" in android_settings and "UIOrientation.LandscapeLeft" in android_settings and "PlayerSettings.SplashScreen.showUnityLogo = false" in android_settings))

    results.append(require("rigged runtime loads the FBX and includes all six named animation states", all(x in rig for x in ('Resources.Load<GameObject>("Characters/DivaRoach")', 'Play("Idle")', 'Play("Fall")', 'Play("GetUp")', 'Play(running ? "Run" : "Walk")', 'Play("Ride")'))))
    results.append(require("Unity importer uses Legacy clips and configures animation takes", all(x in importer for x in ("ModelImporterAnimationType.Legacy", "OnPreprocessAnimation", "defaultClipAnimations", "clips[i].loop = loops"))))
    results.append(require("procedural Blender model contains a real armature and six animation actions", all(x in blender_generator for x in ('"LegUpper.L.F"', 'animate("Idle"', 'animate("Walk"', 'animate("Run"', 'animate("Ride"', 'animate("Fall"', 'animate("GetUp"', "bake_anim_use_all_actions=True"))))
    results.append(require("fast running into an NPC starts a non-graphic knockdown animation", all(x in game for x in ("TryPlayerNpcCollision()", "worldBootstrap.CurrentMoveSpeed<3.7f", "p.rigged.KnockDown(1.05f)", 'Show("Koşarken "'))))
    results.append(require("vehicle obstacle contact only triggers a brief arcade wobble", all(x in world for x in ("HandleControllerCollision(ControllerColliderHit hit)", "DivaWobblePole", "pole.Bump(", "CurrentSpeedKmh=Mathf.Max(0f,CurrentSpeedKmh-4f)")) and "OnControllerColliderHit" in collision and "riggedPlayer.KnockDown" not in world))

    results.append(require("closer angled city overview menu camera exists", all(x in world for x in ("SetMenuOverview(bool enabled)", "new Vector3(0f,30f,-39f)", "menuOverview")) and all(x in game for x in ('"BAŞLAT"', '"MOTOR AL"', '"MODİFİYE"', '"AYARLAR"', "StartGameFromMenu", "BuildMenuMapPreview"))))
    results.append(require("five-bike garage with saved ownership and purchases exists", all(x in game for x in ('readonly string[] bikeNames={"Scooter","Enduro","Naked","Chopper","Sport"}', "readonly int[] bikePrices={10000,20000,32000,45000,60000}", "BuyOrSelectPreviewBike()", 'PlayerPrefs.SetInt("diva_bike_owned_"', "ConfigureGarageMotorbike")) and all(x in world for x in ("public void ConfigureGarageMotorbike(", "motorbikeOwned&&!IsRiding"))))
    results.append(require("motor modification saves paint and three performance levels", all(x in game for x in ("ChangeBikePaint()", "UpgradeBike()", "bikeUpgradeLevel>=3", 'PlayerPrefs.SetInt("diva_bike_paint"', 'PlayerPrefs.SetInt("diva_bike_upgrade"')) and all(x in world for x in ("motorbikePaint", "motorbikeUpgrade", "Painted fuel tank", "Performance exhaust tip"))))
    results.append(require("passerby money request cooldown persists per NPC", all(x in game for x in ('"YOLDAN GEÇENE PARA SOR"', 'PlayerPrefs.SetString("diva_npc_ask_ticks_"', 'TimeSpan.FromMinutes(1).Ticks', "void AskForMoney()", "money+=tip"))))
    results.append(require("all residents, rivals and shopkeepers use human models with walk animation", all(x in game for x in ("DivaHumanoidAnimator anim=root.gameObject.AddComponent<DivaHumanoidAnimator>()", "anim.Configure(torso,hips,la,ra,ll,rl)", "p.animator.SetMotion(walking,false,false)", "DivaHumanoidAnimator anim=shopkeeperVisual.AddComponent<DivaHumanoidAnimator>()", "Shopkeeper head")) and all(x in humanoid for x in ("Configure(", "Quaternion.Euler(stride", "running ? 39f : 27f"))))
    results.append(require("streetlight has a harmless cartoon spring-wobble effect", all(x in world for x in ('root.AddComponent<DivaWobblePole>()', 'void Lamp(Vector3 p)')) and all(x in pole for x in ("public void Bump(Vector3 direction)", "IEnumerator Wobble", "Mathf.Sin(t * Mathf.PI * 5f)", "uprightRotation"))))
    try:
        ast.parse(blender_generator)
        generator_syntax_ok = True
    except SyntaxError:
        generator_syntax_ok = False
    results.append(require("Blender character generator has valid Python syntax", generator_syntax_ok))


    results.append(require("procedural original audio manager includes quiet looping music, CG engine and reward/shop chimes", all(x in audio for x in ("CreateOriginalAmbientMusic()", "CreateCgEngineLoop()", "CreateCoinReward()", "CreateShopBell()", "SetBikeEngine(", "PlayCoinReward()", "PlayShopBell()", "SetMusicEnabled(bool enabled)"))))
    results.append(require("player motorcycle engine is volume-driven by throttle and does not add NPC traffic loops", all(x in world for x in ("SetBikeEngine(IsRiding,vehicleThrottle&&!vehicleBrake,CurrentSpeedKmh/85f)", "SetBikeEngine(IsRiding,false,0f)")) and "npcEngineSource" not in world.lower()))
    results.append(require("settings persist separate background music and footstep toggles", all(x in game for x in ('PlayerPrefs.GetInt("diva_music_enabled",1)', "void ToggleMusic()", "FON MÜZİĞİ: AÇIK", "YÜRÜME SESİ: AÇIK")) and "PlayCoinReward()" in game and "PlayShopBell()" in game))
    results.append(require("starter motorcycle is a free CG 125 and uses CG commuter geometry", all(x in game for x in ('readonly string[] bikeNames={"CG 125"', 'PlayerPrefs.SetInt("diva_bike_owned_0",1)')) and all(x in world for x in ('"Keko CG 125"', "CG exhaust pipe", "CG chain cover"))))

    if not results or not all(results):
        print("Unity source audit failed.")
        return 1
    print(f"Unity source audit passed: {len(results)} checks. This is a static audit, not a Unity compile or device test.")
    return 0

if __name__ == "__main__":
    sys.exit(main())
