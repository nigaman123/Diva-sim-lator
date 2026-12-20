using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class DivaWorldBootstrap : MonoBehaviour
{
    Transform player; CharacterController controller; Camera cam; TouchStick stick; DivaHumanoidAnimator humanoidAnimator; KekoRiggedLocomotion riggedAnimator;
    GameObject nightHutUncleRoot; public Vector3 NightHutDoorPosition { get; private set; } public bool IsNightHutGuestAvailable { get; private set; }
    float nextVehicleBumpTime;
    string startupError; float ySpeed; bool movementEnabled=true; Transform[] roachLegs=new Transform[6]; Transform leftAntenna,rightAntenna; Quaternion leftAntennaRest,rightAntennaRest; float walkClock;
    AudioSource footstepSource; AudioClip footstepClip; float nextFootstep; bool footstepEnabled=true; CameraFollow cameraFollow; Light sunLight;
    Material grass,road,tile,tile2,stone,glass,wall1,wall2,wall3,roof,wood,green,bark,pink,metal,gold,shopPoster,roachShell,roachUnder,roachLeg,roachGold,roachWhite,radioScreen;
    float worldTimeMinutes=480f; int worldDay=1; float movementMultiplier=1f; float motorbikeInteractAfter; Transform parkedMotorbike,motorFrontWheel,motorRearWheel; bool vehicleThrottle,vehicleBrake,vehicleWheelie,vehicleTuck; GameObject throttleButton,brakeButton,wheelieButton,tuckButton; Renderer playerTopRenderer; GameObject[] playerHats=new GameObject[5]; Renderer[] playerPantsRenderers=new Renderer[5],playerShoesRenderers=new Renderer[2]; int playerPantsCount,playerShoesCount; GameObject[] playerGlasses=new GameObject[3]; int motorbikeType,motorbikePaint,motorbikeUpgrade; bool motorbikeOwned;
    public bool IsMoving { get; private set; } public bool IsRiding { get; private set; } public float CurrentSpeedKmh { get; private set; } public float CurrentMoveSpeed { get; private set; } public bool HasMotorbikeOwned { get { return motorbikeOwned; } } public int CurrentMotorbikeType { get { return motorbikeType; } } public int CurrentMotorbikePaint { get { return motorbikePaint; } } public int CurrentMotorbikeUpgrade { get { return motorbikeUpgrade; } }
    public Vector3 HomeCenter { get; private set; }
    public Vector3 HomeDoorPosition { get; private set; }
    public Vector3 HomeBedPosition { get; private set; }
    public int CurrentDay { get { return worldDay; } }
    public int CurrentHour { get { return Mathf.FloorToInt(worldTimeMinutes/60f); } }
    public int CurrentMinute { get { return Mathf.FloorToInt(worldTimeMinutes%60f); } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){ if(FindObjectOfType<DivaWorldBootstrap>()==null) new GameObject("Keko Runtime").AddComponent<DivaWorldBootstrap>(); }

    void Start(){
        try{
            Screen.orientation=ScreenOrientation.LandscapeLeft;
            RenderSettings.ambientLight=new Color(.72f,.73f,.76f);
            RenderSettings.fog=false;

            // Build the complete mixed town-and-village map. The old preview scene only
            // loaded a few isolated FBX props and never called the actual city builder.
            InitializeWorldMaterials();
            BuildCity();
            SpawnTownNpcs();

            BuildPlayer();
            BuildCamera();
            BuildUI();
        }catch(Exception e){
            startupError=e.GetType().Name+": "+e.Message;
            Debug.LogError(startupError+"\\n"+e.StackTrace);
        }
    }
    void BuildImportedVillage()
    {
        GameObject LoadAsset(string path, Vector3 position, float scale, float yaw)
        {
            GameObject prefab=Resources.Load<GameObject>(path);
            if(prefab==null)return null;
            GameObject instance=Instantiate(prefab);
            instance.transform.position=position;
            instance.transform.rotation=Quaternion.Euler(0f,yaw,0f);
            instance.transform.localScale=Vector3.one*scale;
            return instance;
        }

        // Main lanes and side streets. The houses, trees and street props below are
        // imported FBX assets, not primitive stand-ins.
        Material lane=M(new Color(.22f,.23f,.24f));
        GameObject mainRoad=GameObject.CreatePrimitive(PrimitiveType.Cube);
        mainRoad.name="Village asphalt road";
        mainRoad.transform.position=new Vector3(0f,.015f,0f);
        mainRoad.transform.localScale=new Vector3(10f,.12f,78f);
        mainRoad.GetComponent<Renderer>().sharedMaterial=lane;
        GameObject crossRoad=GameObject.CreatePrimitive(PrimitiveType.Cube);
        crossRoad.name="Village cross street";
        crossRoad.transform.position=new Vector3(0f,.016f,0f);
        crossRoad.transform.localScale=new Vector3(72f,.12f,9f);
        crossRoad.GetComponent<Renderer>().sharedMaterial=lane;

        string[] houses={"building-type-a","building-type-b","building-type-c","building-type-d",
                         "building-type-e","building-type-f","building-type-g","building-type-h"};
        Vector3[] housePositions={
            new Vector3(-18f,0f,-25f),new Vector3(18f,0f,-25f),
            new Vector3(-18f,0f,-8f),new Vector3(18f,0f,-8f),
            new Vector3(-18f,0f,10f),new Vector3(18f,0f,10f),
            new Vector3(-18f,0f,27f),new Vector3(18f,0f,27f)
        };
        int loaded=0;
        for(int i=0;i<houses.Length;i++)
        {
            GameObject house=LoadAsset("Environment/City/"+houses[i],housePositions[i],1f,(i%2==0)?90f:270f);
            if(house!=null)loaded++;
        }

        string[] props={"tree-large","tree-small","fence","planter"};
        Vector3[] treePositions={
            new Vector3(-10f,0f,-29f),new Vector3(10f,0f,-29f),
            new Vector3(-10f,0f,-12f),new Vector3(10f,0f,-12f),
            new Vector3(-10f,0f,13f),new Vector3(10f,0f,13f),
            new Vector3(-10f,0f,30f),new Vector3(10f,0f,30f)
        };
        for(int i=0;i<treePositions.Length;i++)
        {
            LoadAsset("Environment/City/"+props[i%props.Length],treePositions[i],1f,(i*37)%360);
        }

        if(loaded==0)
            Debug.LogError("CC0 village FBX assets were not imported. Check the environment download step in the Android workflow.");
        else
            Debug.Log("Imported village environment loaded: "+loaded+" FBX buildings plus street props.");
    }

    static Shader ResolveDivaShader(){
        Shader s=Resources.Load<Shader>("DivaFallback");
        if(s==null)s=Shader.Find("Standard");
        if(s==null)s=Shader.Find("Universal Render Pipeline/Lit");
        if(s==null)s=Shader.Find("Unlit/Color");
        if(s==null)s=Shader.Find("Sprites/Default");
        if(s==null)throw new InvalidOperationException("DivaFallback shader bulunamadi. Assets/Resources/DivaFallback.shader dosyasini kontrol edin.");
        return s;
    }
    Material M(Color c,float smooth=.15f){
        Material m=new Material(ResolveDivaShader());
        m.color=c;
        if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",smooth);
        return m;
    }
    GameObject B(string n,Vector3 p,Vector3 s,Material m,Transform parent=null){
        GameObject o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=n;o.transform.SetParent(parent,false);
        o.transform.position=p;o.transform.localScale=s;o.GetComponent<Renderer>().sharedMaterial=m;return o;
    }
    GameObject BVisual(string n,Vector3 p,Vector3 s,Material m){
        GameObject o=B(n,p,s,m);
        Collider collider=o.GetComponent<Collider>();
        if(collider!=null)Destroy(collider);
        return o;
    }
    GameObject S(string n,Vector3 p,Vector3 s,Material m){
        GameObject o=GameObject.CreatePrimitive(PrimitiveType.Sphere);o.name=n;o.transform.position=p;o.transform.localScale=s;o.GetComponent<Renderer>().sharedMaterial=m;return o;
    }
    GameObject C(string n,Vector3 p,Vector3 s,Material m,Quaternion q){
        GameObject o=GameObject.CreatePrimitive(PrimitiveType.Cylinder);o.name=n;o.transform.position=p;o.transform.localScale=s;o.transform.rotation=q;o.GetComponent<Renderer>().sharedMaterial=m;return o;
    }
    void InitializeWorldMaterials(){
        grass=M(new Color(.24f,.39f,.20f));
        road=M(new Color(.16f,.17f,.18f),.08f);
        tile=M(new Color(.55f,.54f,.49f));
        tile2=M(new Color(.42f,.43f,.40f));
        stone=M(new Color(.48f,.48f,.45f));
        glass=M(new Color(.20f,.37f,.43f),.72f);
        wall1=M(new Color(.76f,.62f,.48f));
        wall2=M(new Color(.69f,.54f,.43f));
        wall3=M(new Color(.79f,.72f,.59f));
        roof=M(new Color(.30f,.17f,.13f));
        wood=M(new Color(.35f,.22f,.14f));
        green=M(new Color(.22f,.42f,.18f));
        bark=M(new Color(.35f,.25f,.16f));
        pink=M(new Color(.68f,.36f,.40f));
        metal=M(new Color(.25f,.28f,.30f),.55f);
        gold=M(new Color(.72f,.53f,.19f),.35f);
        shopPoster=null;
    }
    void BuildCity(){
        // Continuous collider floor: the player can cross every road and sidewalk without falling through.
        B("Continuous ground",new Vector3(0,-.28f,45),new Vector3(180,.5f,340),grass);
        B("Town square",new Vector3(0,-.005f,0),new Vector3(48,.12f,66),tile);
        for(int z=-32;z<=32;z+=2)B("Paving joint",new Vector3(0,.061f,z),new Vector3(47,.012f,.035f),tile2);
        for(int x=-23;x<=23;x+=2)B("Paving joint",new Vector3(x,.062f,0),new Vector3(.035f,.012f,64),tile2);
        B("North road",new Vector3(0,.015f,39),new Vector3(120,.16f,12),road);
        B("South road",new Vector3(0,.015f,-39),new Vector3(120,.16f,12),road);
        B("East road",new Vector3(32,.015f,0),new Vector3(12,.16f,66),road);
        B("West road",new Vector3(-32,.015f,0),new Vector3(12,.16f,66),road);
        for(int x=-54;x<=54;x+=12){RoadMark(new Vector3(x,.105f,39),new Vector3(4,.025f,.16f));RoadMark(new Vector3(x,.105f,-39),new Vector3(4,.025f,.16f));}
        for(int z=-27;z<=27;z+=12){RoadMark(new Vector3(32,.105f,z),new Vector3(.16f,.025f,4));RoadMark(new Vector3(-32,.105f,z),new Vector3(.16f,.025f,4));}
        for(int stripe=-4;stripe<=4;stripe++) {
            RoadMark(new Vector3(32+stripe*.72f,.11f,0),new Vector3(.38f,.025f,5.2f));
            RoadMark(new Vector3(-32+stripe*.72f,.11f,0),new Vector3(.38f,.025f,5.2f));
        }
        B("North curb",new Vector3(0,.12f,32.7f),new Vector3(49,.22f,.35f),stone);
        B("South curb",new Vector3(0,.12f,-32.7f),new Vector3(49,.22f,.35f),stone);
        B("East curb",new Vector3(24.7f,.12f,0),new Vector3(.35f,.22f,66),stone);
        B("West curb",new Vector3(-24.7f,.12f,0),new Vector3(.35f,.22f,66),stone);
        Material[] walls={wall1,wall2,wall3,wall1};
        // Shop buildings sit outside the road lanes (roads end at |x|=38; shops begin at |x|=39.5).
        for(int side=-1;side<=1;side+=2)for(int i=0;i<5;i++)Shop(new Vector3(side*44,0,-26+i*13),side,walls[(i+(side==1?1:0))%4],i+(side==1?5:0));
        for(int z=-25;z<=25;z+=10){
            Tree(new Vector3(-17,0,z));Tree(new Vector3(17,0,z+3));
            Bench(new Vector3(-11,0,z+3),0);Bench(new Vector3(11,0,z-2),180);
            Lamp(new Vector3(-21,0,z-3));Lamp(new Vector3(21,0,z+2));
        }
        Fountain(new Vector3(0,0,13)); BuildFountainPlazaDecor(); Bicycle(new Vector3(5,0,-5));
        int savedBike=PlayerPrefs.GetInt("diva_bike_selected",-1);
        motorbikeType=Mathf.Clamp(savedBike,0,4);
        motorbikePaint=Mathf.Clamp(PlayerPrefs.GetInt("diva_bike_paint",0),0,5);
        motorbikeUpgrade=Mathf.Clamp(PlayerPrefs.GetInt("diva_bike_upgrade",0),0,3);
        motorbikeOwned=savedBike>=0&&PlayerPrefs.GetInt("diva_bike_owned_"+savedBike,0)==1;
        BuildMotorbike(new Vector3(9,.12f,-9),motorbikeType,motorbikePaint,motorbikeUpgrade,motorbikeOwned,motorbikeOwned);
        StreetBin(new Vector3(-19,0,-29));StreetBin(new Vector3(19,0,29));StreetBin(new Vector3(19,0,-29));
        BuildHome();
        BuildOuterDistrict(); BuildForest(); BuildNightHut(); BuildVillageDistrict(); BuildImportedModularDistrict(); BuildImportedStreetProps(); BuildWorldBoundaries();
        RenderSettings.ambientLight=new Color(.72f,.73f,.76f);RenderSettings.fog=true;
        RenderSettings.fogColor=new Color(.55f,.68f,.78f);RenderSettings.fogMode=FogMode.Linear;
        RenderSettings.fogStartDistance=70;RenderSettings.fogEndDistance=145;
        GameObject sun=new GameObject("Afternoon sun");sunLight=sun.AddComponent<Light>();
        sunLight.type=LightType.Directional;sunLight.intensity=1.25f;sun.transform.rotation=Quaternion.Euler(48,-32,0);DivaGraphicsProfile.ApplyLighting(sunLight);
    }
    void SpawnTownNpcs()
    {
        GameObject malePrefab=Resources.Load<GameObject>("Characters/People/NPC_00");
        GameObject femalePrefab=Resources.Load<GameObject>("Characters/People/NPC_01");
        if(malePrefab==null)
            throw new InvalidOperationException("Town NPC male prefab is missing. The character build preprocessor must create Characters/People/NPC_00.");
        if(femalePrefab==null)
            Debug.LogWarning("Female town NPC prefab is missing; the bundled male humanoid will be used for all town pedestrians.");

        Vector3[] positions={
            new Vector3(-17f,0f,-22f),new Vector3(-9f,0f,-22f),new Vector3(9f,0f,-22f),new Vector3(17f,0f,-22f),
            new Vector3(-17f,0f,-7f),new Vector3(-9f,0f,-7f),new Vector3(9f,0f,-7f),new Vector3(17f,0f,-7f),
            new Vector3(-17f,0f,25f),new Vector3(17f,0f,25f)
        };
        for(int i=0;i<positions.Length;i++)
        {
            GameObject source=(femalePrefab!=null && i%3==1)?femalePrefab:malePrefab;
            GameObject npc=Instantiate(source,positions[i],Quaternion.Euler(0f,(i*47f)%360f,0f));
            npc.name="Town pedestrian "+(i+1).ToString("00");
            Animator animator=npc.GetComponentInChildren<Animator>(true);
            if(animator==null || animator.avatar==null || !animator.avatar.isHuman)
            {
                Destroy(npc);
                throw new InvalidOperationException("Town NPC "+(i+1)+" has no valid Humanoid Avatar. Check the imported FBX rig.");
            }
            animator.applyRootMotion=false;
            if(animator.runtimeAnimatorController==null)animator.enabled=false;
            Renderer[] renderers=npc.GetComponentsInChildren<Renderer>(true);
            bool found=false;
            Bounds bounds=new Bounds(npc.transform.position,Vector3.zero);
            foreach(Renderer renderer in renderers)
            {
                if(renderer==null || !renderer.enabled)continue;
                if(!found){bounds=renderer.bounds;found=true;}else bounds.Encapsulate(renderer.bounds);
            }
            if(!found || bounds.size.y<.1f)
            {
                Destroy(npc);
                throw new InvalidOperationException("Town NPC "+(i+1)+" has no visible model mesh.");
            }
            float scale=Mathf.Clamp(1.72f/bounds.size.y,.1f,8f);
            Vector3 offset=bounds.center-npc.transform.position;
            float feetOffset=bounds.min.y-npc.transform.position.y;
            npc.transform.localScale=Vector3.one*scale;
            npc.transform.position+=new Vector3(-offset.x*scale,-feetOffset*scale,-offset.z*scale);
            KekoRiggedLocomotion motion=npc.GetComponent<KekoRiggedLocomotion>();
            if(motion==null)motion=npc.AddComponent<KekoRiggedLocomotion>();
            motion.Initialize(animator,false);
            KekoTownNpc walker=npc.AddComponent<KekoTownNpc>();
            walker.Configure(npc.transform.position,i*.37f,.62f+(i%3)*.08f);
        }
        Debug.Log("Town pedestrians spawned: "+positions.Length+" imported Humanoid NPCs.");
    }

    void BuildImportedStreetProps()
    {
        // Add real imported meshes around the town and village fringe instead of relying
        // only on primitive trees, planters and path decoration.
        Vector3[] treePositions={
            new Vector3(-68f,0f,30f),new Vector3(-68f,0f,52f),new Vector3(-68f,0f,74f),
            new Vector3(68f,0f,30f),new Vector3(68f,0f,52f),new Vector3(68f,0f,74f),
            new Vector3(-29f,0f,25f),new Vector3(29f,0f,25f)
        };
        for(int i=0;i<treePositions.Length;i++)
            TryBuildCityAsset(i%3==0?"tree-large":"tree-small",treePositions[i],
                i%3==0?new Vector3(3.6f,7.5f,3.6f):new Vector3(2.6f,5.2f,2.6f),
                (i*41)%360,"Imported Kenney street tree "+i,false);
        Vector3[] planterPositions={
            new Vector3(-20f,0f,-20f),new Vector3(20f,0f,-20f),
            new Vector3(-20f,0f,20f),new Vector3(20f,0f,20f)
        };
        for(int i=0;i<planterPositions.Length;i++)
            TryBuildCityAsset("planter",planterPositions[i],new Vector3(2.2f,1.1f,1.8f),
                i*90,"Imported Kenney plaza planter "+i,false);
        TryBuildCityAsset("path-stones-long",new Vector3(-8f,.04f,77f),
            new Vector3(5.5f,.25f,12f),0f,"Imported Kenney village path stones",false);
        TryBuildCityAsset("fence-1x4",new Vector3(-72f,0f,164f),
            new Vector3(8f,1.5f,.35f),0f,"Imported Kenney village fence west",false);
        TryBuildCityAsset("fence-1x4",new Vector3(-48f,0f,164f),
            new Vector3(8f,1.5f,.35f),0f,"Imported Kenney village fence east",false);
    }

    void StreetBin(Vector3 p){
        Material bin=M(new Color(.17f,.2f,.23f));
        C("Street rubbish bin",p+Vector3.up*.48f,new Vector3(.72f,.48f,.72f),bin,Quaternion.identity);
        C("Street bin lid",p+Vector3.up*.98f,new Vector3(.82f,.12f,.82f),metal,Quaternion.identity);
        B("Street bin slot",p+new Vector3(0,.75f,.37f),new Vector3(.38f,.18f,.045f),wood);
        B("Street bin foot",p+new Vector3(0,.08f,0),new Vector3(.92f,.14f,.92f),metal);
    }
    void BuildHome(){
        HomeCenter=new Vector3(0,0,53f);
        HomeDoorPosition=HomeCenter+new Vector3(0,.12f,-7.35f);
        HomeBedPosition=HomeCenter+new Vector3(-3f,.12f,.25f);
        B("Fakir home garden patio",HomeCenter+new Vector3(0,.02f,-8.1f),new Vector3(19,.12f,4.2f),tile2);
        B("Fakir home foundation",HomeCenter+new Vector3(0,-.1f,0),new Vector3(15.4f,.16f,13.8f),stone);
        B("Fakir home floor",HomeCenter+new Vector3(0,.02f,0),new Vector3(14.2f,.12f,12.8f),wood);
        Material homeWall=M(new Color(.83f,.72f,.59f));Material trim=M(new Color(.39f,.23f,.17f));
        B("Home left wall",HomeCenter+new Vector3(-7.05f,2.75f,0),new Vector3(.35f,5.5f,13.4f),homeWall);
        B("Home right wall",HomeCenter+new Vector3(7.05f,2.75f,0),new Vector3(.35f,5.5f,13.4f),homeWall);
        B("Home rear wall",HomeCenter+new Vector3(0,2.75f,6.55f),new Vector3(14.4f,5.5f,.35f),homeWall);
        B("Home front left wall",HomeCenter+new Vector3(-4.9f,2.75f,-6.55f),new Vector3(4.3f,5.5f,.35f),homeWall);
        B("Home front right wall",HomeCenter+new Vector3(4.9f,2.75f,-6.55f),new Vector3(4.3f,5.5f,.35f),homeWall);
        B("Home entrance lintel",HomeCenter+new Vector3(0,5.05f,-6.55f),new Vector3(5.5f,.55f,.4f),trim);
        B("Home roof",HomeCenter+new Vector3(0,5.65f,0),new Vector3(15.3f,.55f,14f),roof);
        B("Home front porch",HomeCenter+new Vector3(0,.16f,-7.65f),new Vector3(6.4f,.22f,2.2f),stone);
        B("Home welcome mat",HomeCenter+new Vector3(0,.29f,-7.35f),new Vector3(2.4f,.08f,1.3f),pink);
        B("Home door left frame",HomeCenter+new Vector3(-2.45f,1.55f,-6.45f),new Vector3(.22f,3.1f,.22f),trim);
        B("Home door right frame",HomeCenter+new Vector3(2.45f,1.55f,-6.45f),new Vector3(.22f,3.1f,.22f),trim);
        B("Home door panel",HomeCenter+new Vector3(1.9f,1.35f,-6.42f),new Vector3(.12f,2.65f,1f),wood);
        S("Home door handle",HomeCenter+new Vector3(1.55f,1.45f,-6.3f),new Vector3(.13f,.13f,.13f),gold);
        for(int side=-1;side<=1;side+=2){
            B("Home front window",HomeCenter+new Vector3(side*4.7f,2.9f,-6.32f),new Vector3(2.3f,1.7f,.08f),glass);
            B("Home window crossbar",HomeCenter+new Vector3(side*4.7f,2.9f,-6.22f),new Vector3(.09f,1.8f,.08f),trim);
            B("Home window sill",HomeCenter+new Vector3(side*4.7f,2.0f,-6.25f),new Vector3(2.55f,.14f,.3f),stone);
            B("Home side window",HomeCenter+new Vector3(side*6.83f,2.8f,1.7f),new Vector3(.08f,1.7f,2.2f),glass);
        }
        B("Fakir home sign",HomeCenter+new Vector3(0,4.55f,-6.78f),new Vector3(3.8f,.62f,.12f),pink);
        GameObject sign=new GameObject("FAKİR EV sign");sign.transform.position=HomeCenter+new Vector3(0,4.55f,-6.68f);
        sign.transform.rotation=Quaternion.Euler(0f,180f,0f);sign.transform.localScale=new Vector3(-1f,1f,1f);
        TextMesh signText=sign.AddComponent<TextMesh>();signText.text="FAKİR EV";signText.font=Resources.GetBuiltinResource<Font>("Arial.ttf");signText.fontSize=40;signText.characterSize=.22f;signText.anchor=TextAnchor.MiddleCenter;signText.alignment=TextAlignment.Center;signText.color=Color.white;
        B("Bedroom bed frame",HomeBedPosition+new Vector3(0,.28f,0),new Vector3(3.2f,.42f,2.4f),trim);
        B("Bedroom mattress",HomeBedPosition+new Vector3(0,.62f,0),new Vector3(3.05f,.36f,2.25f),roachWhite);
        B("Bedroom blanket",HomeBedPosition+new Vector3(0,.83f,-.45f),new Vector3(3.08f,.12f,1.35f),pink);
        B("Bedroom pillow",HomeBedPosition+new Vector3(0,.86f,.78f),new Vector3(1.15f,.22f,.58f),stone);
        B("Bedroom bedside table",HomeCenter+new Vector3(-5f,.62f,1.4f),new Vector3(1.4f,1.2f,1.1f),wood);
        B("Bedroom dresser",HomeCenter+new Vector3(5f,1.1f,3.2f),new Vector3(1.5f,2.2f,1.4f),trim);
        B("Home wall picture frame",HomeCenter+new Vector3(0,3.2f,6.31f),new Vector3(2.7f,1.6f,.12f),gold);
        B("Home wall picture",HomeCenter+new Vector3(0,3.2f,6.22f),new Vector3(2.45f,1.35f,.08f),green);
        for(int side=-1;side<=1;side+=2){
            S("Home garden bush",HomeCenter+new Vector3(side*7.8f,.85f,-8.8f),new Vector3(1.6f,1.45f,1.5f),green);
            C("Home porch column",HomeCenter+new Vector3(side*2.9f,1.55f,-8.05f),new Vector3(.2f,1.55f,.2f),stone,Quaternion.identity);
        }
        B("Home mailbox post",HomeCenter+new Vector3(6.2f,.65f,-9.2f),new Vector3(.18f,1.3f,.18f),metal);
        B("Home mailbox",HomeCenter+new Vector3(6.2f,1.25f,-9.2f),new Vector3(.75f,.48f,.52f),pink);
    }
    void BuildOuterDistrict(){
        // Extend the playable neighbourhood beyond the central square with two residential streets.
        B("Outer north residential road",new Vector3(0,.012f,48f),new Vector3(120,.15f,2f),road);
        B("Outer south residential road",new Vector3(0,.012f,-46f),new Vector3(120,.15f,6f),road);
        for(int x=-54;x<=54;x+=12){
            RoadMark(new Vector3(x,.105f,48f),new Vector3(4,.025f,.14f));
            RoadMark(new Vector3(x,.105f,-46f),new Vector3(4,.025f,.14f));
        }
        Material[] facades={wall1,wall2,wall3};
        int buildingNumber=1;
        for(int side=-1;side<=1;side+=2){
            float[] blockPositions={-42f,-21f,21f,42f,53f};
            for(int i=0;i<blockPositions.Length;i++){
                float x=blockPositions[i];
                BuildResidentialBlock(new Vector3(x,0,side*54f),side,facades[(i+(side==1?1:0))%facades.Length],buildingNumber++);
            }
        }
        for(int x=-32;x<=32;x+=21){
            // Place trees and lamps in the gaps between apartment blocks, not inside building colliders.
            Tree(new Vector3(x,0,50.5f));
            Tree(new Vector3(x,0,-50.5f));
            Lamp(new Vector3(x,0,49.4f));
            Lamp(new Vector3(x,0,-49.4f));
        }
    }
    void BuildForest(){
        // A walkable forest trail continues beyond the residential edge.
        B("Forest entrance trail",new Vector3(0,.018f,73f),new Vector3(5.8f,.12f,14f),tile2);
        B("Forest dirt trail",new Vector3(0,.018f,96f),new Vector3(4.6f,.12f,42f),bark);
        BVisual("Forest trail left edge",new Vector3(-2.55f,.09f,96f),new Vector3(.16f,.08f,42f),stone);
        BVisual("Forest trail right edge",new Vector3(2.55f,.09f,96f),new Vector3(.16f,.08f,42f),stone);
        for(int row=0;row<4;row++){
            float z=79f+row*11.5f;
            for(int col=0;col<7;col++){
                float x=-72f+col*24f+(row%2==0?0f:5f);
                if(Mathf.Abs(x)<10f)continue;
                ForestTree(new Vector3(x,0,z),.82f+(col%3)*.12f);
            }
        }
        for(int i=0;i<18;i++){
            float x=-76f+(i%9)*19f;
            float z=75f+(i/9)*37f;
            ForestBush(new Vector3(x,0,z),.85f+(i%3)*.18f);
        }
        for(int i=0;i<10;i++){
            float x=-68f+(i%5)*34f;
            float z=84f+(i/5)*24f;
            GameObject rock=S("Forest mossy rock",new Vector3(x,.35f,z),new Vector3(1.2f+(i%3)*.35f,.7f,1.05f),stone);
            rock.transform.rotation=Quaternion.Euler(0,i*31f,0);
            Collider rockCollider=rock.GetComponent<Collider>();if(rockCollider!=null)Destroy(rockCollider);
        }
        // Small clearings and trail markers make the forest feel like a place, not a hard map edge.
        for(int i=0;i<5;i++){
            float z=79f+i*8.5f;
            BVisual("Forest trail marker",new Vector3(4.2f,.65f,z),new Vector3(.12f,1.3f,.12f),wood);
            BVisual("Forest trail marker cap",new Vector3(4.2f,1.28f,z),new Vector3(.34f,.18f,.34f),gold);
        }
    }
    void BuildNightHut(){
        // Hidden forest cabin with two adult shamans, a friendly dog, and a visitor who appears only after 23:00.
        Vector3 center=new Vector3(-55f,0f,112f);
        NightHutDoorPosition=new Vector3(-55f,.12f,107.72f);
        Material darkWood=M(new Color(.19f,.12f,.08f));
        Material hutWall=M(new Color(.32f,.25f,.18f));
        Material hutRoof=M(new Color(.13f,.12f,.11f));
        Material candle=M(new Color(.98f,.56f,.14f),.35f);
        B("Hidden hut stone foundation",center+new Vector3(0,.06f,0),new Vector3(9f,.22f,9.4f),stone);
        B("Hidden hut wooden floor",center+new Vector3(0,.2f,0),new Vector3(8.5f,.12f,8.8f),wood);
        B("Hidden hut left wall",center+new Vector3(-4.15f,1.7f,0),new Vector3(.3f,3.2f,8.6f),hutWall);
        B("Hidden hut right wall",center+new Vector3(4.15f,1.7f,0),new Vector3(.3f,3.2f,8.6f),hutWall);
        B("Hidden hut rear wall",center+new Vector3(0,1.7f,4.15f),new Vector3(8.6f,3.2f,.3f),hutWall);
        B("Hidden hut front left",center+new Vector3(-2.95f,1.7f,-4.15f),new Vector3(2.4f,3.2f,.3f),hutWall);
        B("Hidden hut front right",center+new Vector3(2.95f,1.7f,-4.15f),new Vector3(2.4f,3.2f,.3f),hutWall);
        BVisual("Hidden hut door lintel",center+new Vector3(0,3.2f,-4.15f),new Vector3(3.6f,.22f,.36f),darkWood);
        BVisual("Hidden hut porch",center+new Vector3(0,.17f,-5.1f),new Vector3(3.4f,.2f,1.8f),stone);
        GameObject roofLeft=BVisual("Hidden hut roof left",center+new Vector3(0,3.95f,-2.05f),new Vector3(9.3f,.34f,5.5f),hutRoof);
        roofLeft.transform.rotation=Quaternion.Euler(-19f,0,0);
        GameObject roofRight=BVisual("Hidden hut roof right",center+new Vector3(0,3.95f,2.05f),new Vector3(9.3f,.34f,5.5f),hutRoof);
        roofRight.transform.rotation=Quaternion.Euler(19f,0,0);
        BVisual("Hidden hut roof ridge",center+new Vector3(0,4.75f,0),new Vector3(9.4f,.18f,.3f),darkWood);
        BVisual("Hidden hut hanging lantern",center+new Vector3(0,2.8f,0),new Vector3(.26f,.42f,.26f),candle);
        for(int side=-1;side<=1;side+=2){
            BVisual("Hidden hut front candle",center+new Vector3(side*2.1f,1.05f,-3.65f),new Vector3(.18f,.65f,.18f),gold);
            S("Hidden hut candle glow",center+new Vector3(side*2.1f,1.5f,-3.65f),new Vector3(.22f,.3f,.22f),candle);
        }
        BuildHutAdult("Forest shaman elder",center+new Vector3(-1.8f,.2f,1.05f),new Color(.19f,.27f,.22f),new Color(.63f,.45f,.31f),new Color(.16f,.13f,.1f),true);
        BuildHutAdult("Forest shaman keeper",center+new Vector3(1.8f,.2f,1.05f),new Color(.2f,.22f,.34f),new Color(.73f,.54f,.39f),new Color(.24f,.19f,.14f),false);
        BuildHutDog(center+new Vector3(0,.22f,-1.65f));
        nightHutUncleRoot=BuildHutAdult("Night visitor uncle",center+new Vector3(0,.2f,2.75f),new Color(.26f,.22f,.18f),new Color(.73f,.53f,.38f),new Color(.48f,.46f,.4f),false);
        nightHutUncleRoot.SetActive(false);
        Tree(new Vector3(-46f,0,108f));Tree(new Vector3(-66f,0,116f));
        ForestBush(new Vector3(-48f,0,117f),1.1f);ForestBush(new Vector3(-65f,0,106f),1.2f);
        BVisual("Hidden hut trail marker",new Vector3(-55f,.42f,102f),new Vector3(.12f,.84f,.12f),wood);
        BVisual("Hidden hut marker cap",new Vector3(-55f,.9f,102f),new Vector3(.32f,.18f,.32f),gold);
    }
    GameObject BuildHutAdult(string name,Vector3 position,Color clothing,Color skinColor,Color hairColor,bool hood){
        GameObject root=new GameObject(name);root.transform.position=position;
        Material clothes=M(clothing),skin=M(skinColor),hair=M(hairColor),trousers=M(new Color(.09f,.085f,.08f));
        Transform torso=HumanPivot(root.transform,name+" torso",new Vector3(0,1.02f,0));
        HumanPart(torso,name+" robe",PrimitiveType.Capsule,new Vector3(0,.08f,0),new Vector3(.35f,.47f,.24f),clothes);
        HumanPart(torso,name+" collar",PrimitiveType.Cube,new Vector3(0,.38f,.12f),new Vector3(.24f,.09f,.035f),gold);
        HumanPart(torso,name+" head",PrimitiveType.Sphere,new Vector3(0,.69f,.01f),new Vector3(.29f,.35f,.28f),skin);
        HumanPart(torso,name+" hair",PrimitiveType.Sphere,new Vector3(0,.84f,-.025f),new Vector3(.3f,.14f,.28f),hair);
        if(hood)HumanPart(torso,name+" hood",PrimitiveType.Sphere,new Vector3(0,.78f,-.09f),new Vector3(.35f,.27f,.31f),clothes);
        for(int side=-1;side<=1;side+=2){
            HumanPart(torso,name+" eye",PrimitiveType.Sphere,new Vector3(side*.075f,.69f,.14f),new Vector3(.025f,.035f,.02f),hair);
            Transform arm=HumanPivot(torso,name+" arm "+side,new Vector3(side*.23f,.3f,0));
            HumanPart(arm,name+" sleeve",PrimitiveType.Capsule,new Vector3(0,-.2f,0),new Vector3(.09f,.23f,.1f),clothes);
            HumanPart(arm,name+" hand",PrimitiveType.Sphere,new Vector3(0,-.43f,.02f),new Vector3(.075f,.08f,.07f),skin);
        }
        Transform hips=HumanPivot(root.transform,name+" hips",new Vector3(0,.78f,0));
        HumanPart(hips,name+" trousers",PrimitiveType.Capsule,new Vector3(0,-.12f,0),new Vector3(.29f,.27f,.2f),trousers);
        for(int side=-1;side<=1;side+=2)
            HumanPart(hips,name+" shoe",PrimitiveType.Cube,new Vector3(side*.13f,-.61f,.08f),new Vector3(.18f,.1f,.3f),hair);
        return root;
    }
    void BuildHutDog(Vector3 position){
        GameObject dog=new GameObject("Friendly forest dog");dog.transform.position=position;
        Material fur=M(new Color(.42f,.25f,.13f)),darkFur=M(new Color(.16f,.11f,.08f)),eye=M(new Color(.035f,.025f,.02f));
        HumanPart(dog.transform,"Dog body",PrimitiveType.Capsule,new Vector3(0,.42f,0),new Vector3(.34f,.4f,.7f),fur);
        HumanPart(dog.transform,"Dog head",PrimitiveType.Sphere,new Vector3(0,.72f,.5f),new Vector3(.36f,.34f,.36f),fur);
        HumanPart(dog.transform,"Dog muzzle",PrimitiveType.Sphere,new Vector3(0,.62f,.79f),new Vector3(.2f,.16f,.24f),darkFur);
        HumanPart(dog.transform,"Dog nose",PrimitiveType.Sphere,new Vector3(0,.65f,.99f),new Vector3(.08f,.07f,.07f),eye);
        for(int side=-1;side<=1;side+=2){
            HumanPart(dog.transform,"Dog ear",PrimitiveType.Capsule,new Vector3(side*.22f,.94f,.44f),new Vector3(.12f,.22f,.12f),darkFur);
            HumanPart(dog.transform,"Dog eye",PrimitiveType.Sphere,new Vector3(side*.13f,.78f,.76f),new Vector3(.035f,.045f,.025f),eye);
            HumanPart(dog.transform,"Dog leg",PrimitiveType.Capsule,new Vector3(side*.19f,.17f,.24f),new Vector3(.12f,.3f,.12f),fur);
            HumanPart(dog.transform,"Dog rear leg",PrimitiveType.Capsule,new Vector3(side*.19f,.17f,-.27f),new Vector3(.12f,.3f,.12f),fur);
        }
        HumanPart(dog.transform,"Dog tail",PrimitiveType.Capsule,new Vector3(0,.62f,-.47f),new Vector3(.08f,.3f,.08f),darkFur);
    }
    void BuildVillageDistrict(){
        // A separate rural edge district, connected to the forest trail and still inside the playable ground.
        B("Village gravel connector",new Vector3(0,.015f,132f),new Vector3(6.2f,.14f,32f),bark);
        B("Village square paving",new Vector3(0,.025f,165f),new Vector3(48f,.16f,28f),tile2);
        BVisual("Village square center stone",new Vector3(0,.115f,165f),new Vector3(12f,.035f,12f),stone);

        Material villageWall=M(new Color(.76f,.61f,.43f));
        Material villageWall2=M(new Color(.66f,.47f,.34f));
        Material villageRoof=M(new Color(.32f,.16f,.11f));
        Material villageTrim=M(new Color(.27f,.17f,.11f));
        BuildVillageHouse(new Vector3(-30f,0,153f),"KÖY KAHVEHANESİ",villageWall,villageRoof,villageTrim);
        BuildVillageHouse(new Vector3(25f,0,153f),"KÖY EVİ",villageWall2,villageRoof,villageTrim);
        BuildVillageHouse(new Vector3(25f,0,176f),"KÖY EVİ",villageWall,villageRoof,villageTrim);
        BuildVillageHouse(new Vector3(-25f,0,178f),"KÖY DEPOSU",villageWall2,villageRoof,villageTrim);

        // Field rows, fences and hay bales make the town edge read as a small Anatolian village.
        B("Village field soil",new Vector3(52f,.01f,166f),new Vector3(25f,.16f,38f),bark);
        for(int row=0;row<8;row++){
            float x=42f+row*2.65f;
            BVisual("Village crop row",new Vector3(x,.22f,166f),new Vector3(.16f,.34f,30f),green);
            for(int plant=0;plant<7;plant++){
                float z=152f+plant*4.4f+(row%2)*.5f;
                GameObject crop=S("Village crop plant",new Vector3(x,.48f,z),new Vector3(.34f,.58f,.34f),plant%2==0?green:wall3);
                Collider cropCollider=crop.GetComponent<Collider>();if(cropCollider!=null)Destroy(cropCollider);
            }
        }
        for(int x=39;x<=67;x+=4){
            BVisual("Village fence post",new Vector3(x,.62f,145f),new Vector3(.16f,1.24f,.16f),wood);
            BVisual("Village fence rail",new Vector3(x+2f,.45f,145f),new Vector3(4f,.12f,.12f),villageTrim);
            BVisual("Village fence upper rail",new Vector3(x+2f,.92f,145f),new Vector3(4f,.12f,.12f),villageTrim);
            BVisual("Village field fence post",new Vector3(x,.62f,187f),new Vector3(.16f,1.24f,.16f),wood);
            BVisual("Village field fence rail",new Vector3(x+2f,.45f,187f),new Vector3(4f,.12f,.12f),villageTrim);
            BVisual("Village field fence upper rail",new Vector3(x+2f,.92f,187f),new Vector3(4f,.12f,.12f),villageTrim);
        }
        for(int i=0;i<5;i++){
            GameObject bale=C("Village hay bale",new Vector3(37f+i*2.2f,.56f,181f),new Vector3(1.15f,.75f,1.15f),gold,Quaternion.identity);
            // Decorative hay props should not obstruct the player.
            Collider baleCollider=bale.GetComponent<Collider>();if(baleCollider!=null)Destroy(baleCollider);
        }
        Tree(new Vector3(-45f,0,145f));Tree(new Vector3(-45f,0,174f));
        Tree(new Vector3(34f,0,143f));Tree(new Vector3(72f,0,160f));Tree(new Vector3(72f,0,180f));
        Bench(new Vector3(-5f,0,166f),90f);Lamp(new Vector3(0f,0,151f));Lamp(new Vector3(0f,0,179f));

        GameObject villageSign=BVisual("Village entrance sign board",new Vector3(0f,2.3f,146f),new Vector3(5.4f,.9f,.18f),villageTrim);
        GameObject signText=new GameObject("Village entrance sign text");
        signText.transform.position=new Vector3(0f,2.3f,145.88f);
        signText.transform.rotation=Quaternion.Euler(0f,180f,0f);
        signText.transform.localScale=new Vector3(-1f,1f,1f);
        TextMesh label=signText.AddComponent<TextMesh>();
        label.text="KÖYÜMÜZE HOŞ GELDİN";label.font=Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.fontSize=30;label.characterSize=.15f;label.anchor=TextAnchor.MiddleCenter;
        label.alignment=TextAlignment.Center;label.color=Color.white;
    }
    void BuildVillageHouse(Vector3 p,string sign,Material wall,Material roofMaterial,Material trim){
        B("Village house foundation",p+new Vector3(0,.06f,0),new Vector3(10f,.24f,10.2f),stone);
        B("Village house rear wall",p+new Vector3(-4.65f,1.75f,0),new Vector3(.3f,3.5f,9.6f),wall);
        B("Village house side wall A",p+new Vector3(0,1.75f,-4.65f),new Vector3(9.6f,3.5f,.3f),wall);
        B("Village house side wall B",p+new Vector3(0,1.75f,4.65f),new Vector3(9.6f,3.5f,.3f),wall);
        // East-facing facade has a real doorway gap matching the village kahvehane trigger.
        B("Village facade left pier",p+new Vector3(4.65f,1.75f,-4.05f),new Vector3(.3f,3.5f,1.5f),wall);
        B("Village facade center pier",p+new Vector3(4.65f,1.75f,-.55f),new Vector3(.3f,3.5f,2.4f),wall);
        B("Village facade right pier",p+new Vector3(4.65f,1.75f,3.85f),new Vector3(.3f,3.5f,2.1f),wall);
        BVisual("Village facade lintel",p+new Vector3(4.65f,3.38f,-2.55f),new Vector3(.34f,.26f,1.55f),trim);
        BVisual("Village front window",p+new Vector3(4.82f,2.05f,1.5f),new Vector3(.07f,1.45f,2.35f),glass);
        BVisual("Village window frame vertical",p+new Vector3(4.87f,2.05f,1.5f),new Vector3(.08f,1.52f,.08f),trim);
        BVisual("Village window frame horizontal",p+new Vector3(4.87f,2.05f,1.5f),new Vector3(.08f,.08f,2.42f),trim);
        BVisual("Village door panel",p+new Vector3(4.82f,1.35f,-2.55f),new Vector3(.1f,2.65f,1.34f),wood);
        BVisual("Village door handle",p+new Vector3(4.9f,1.42f,-2.95f),new Vector3(.08f,.12f,.08f),gold);
        BVisual("Village porch",p+new Vector3(5.1f,.16f,-2.55f),new Vector3(1.5f,.22f,2.35f),stone);
        GameObject roofLeft=BVisual("Village gable roof left",p+new Vector3(0,4.18f,-2.15f),new Vector3(10.1f,.34f,5.5f),roofMaterial);
        roofLeft.transform.rotation=Quaternion.Euler(-18f,0,0);
        GameObject roofRight=BVisual("Village gable roof right",p+new Vector3(0,4.18f,2.15f),new Vector3(10.1f,.34f,5.5f),roofMaterial);
        roofRight.transform.rotation=Quaternion.Euler(18f,0,0);
        BVisual("Village roof ridge",p+new Vector3(0,5.02f,0),new Vector3(10.25f,.18f,.28f),trim);
        BVisual("Village chimney",p+new Vector3(-3.3f,4.72f,2.6f),new Vector3(.8f,1.1f,.8f),trim);
        GameObject signBoard=BVisual("Village shop sign board "+sign,p+new Vector3(4.94f,3.95f,1.5f),new Vector3(.18f,.68f,4.2f),trim);
        GameObject signObject=new GameObject("Village sign text "+sign);
        signObject.transform.position=p+new Vector3(5.05f,3.95f,1.5f);
        signObject.transform.rotation=Quaternion.Euler(0,90f,0);
        TextMesh signLabel=signObject.AddComponent<TextMesh>();
        signLabel.text=sign;signLabel.font=Resources.GetBuiltinResource<Font>("Arial.ttf");
        signLabel.fontSize=28;signLabel.characterSize=.14f;signLabel.anchor=TextAnchor.MiddleCenter;
        signLabel.alignment=TextAlignment.Center;signLabel.color=Color.white;
        if(sign=="KÖY KAHVEHANESİ"){
            for(int i=0;i<2;i++){
                BVisual("Village cafe outdoor table",p+new Vector3(6.4f,.65f,-.2f+i*2.1f),new Vector3(1.3f,.14f,1.15f),wood);
                for(int side=-1;side<=1;side+=2)
                    BVisual("Village cafe chair",p+new Vector3(6.1f,.42f,-.2f+i*2.1f+side*.78f),new Vector3(.48f,.75f,.48f),trim);
            }
            BVisual("Village tea kettle",p+new Vector3(5.35f,1.08f,2.8f),new Vector3(.34f,.45f,.34f),metal);
        }
    }
    void ForestTree(Vector3 p,float scale){
        C("Forest tree trunk",p+Vector3.up*(1.45f*scale),new Vector3(.42f*scale,1.45f*scale,.42f*scale),bark,Quaternion.identity);
        GameObject crown=S("Forest broad canopy",p+Vector3.up*(3.05f*scale),new Vector3(2.65f*scale,2.5f*scale,2.65f*scale),green);
        GameObject crown2=S("Forest upper canopy",p+new Vector3(.42f*scale,3.75f*scale,0),new Vector3(1.8f*scale,1.8f*scale,1.8f*scale),green);
        GameObject low=S("Forest low foliage",p+new Vector3(-.55f*scale,2.45f*scale,.15f),new Vector3(1.65f*scale,1.45f*scale,1.65f*scale),green);
        foreach(GameObject leaf in new[]{crown,crown2,low}){Collider c=leaf.GetComponent<Collider>();if(c!=null)Destroy(c);}
    }
    void ForestBush(Vector3 p,float scale){
        GameObject a=S("Forest shrub",p+Vector3.up*(.55f*scale),new Vector3(1.25f,1.05f,1.25f)*scale,green);
        GameObject b=S("Forest shrub cluster",p+new Vector3(.55f*scale,.38f*scale,.1f),new Vector3(.9f, .82f, .9f)*scale,green);
        Collider ca=a.GetComponent<Collider>();if(ca!=null)Destroy(ca);
        Collider cb=b.GetComponent<Collider>();if(cb!=null)Destroy(cb);
    }
    void BuildImportedModularDistrict()
    {
        // Use the downloaded Kenney modular FBX sample buildings as actual scene assets.
        // Towers extend the dense town edge; sample houses create a distinct rural fringe.
        string[] towers={"building-sample-tower-a","building-sample-tower-b","building-sample-tower-c","building-sample-tower-d"};
        Vector3[] towerPositions={
            new Vector3(-65f,0f,-24f),new Vector3(-65f,0f,8f),
            new Vector3(65f,0f,-24f),new Vector3(65f,0f,8f)
        };
        for(int i=0;i<towers.Length;i++)
            PlaceImportedBuilding("Environment/Modular/"+towers[i],towerPositions[i],25f,18f,18f);

        string[] houses={"building-sample-house-a","building-sample-house-b","building-sample-house-c"};
        Vector3[] housePositions={
            new Vector3(-61f,0f,151f),new Vector3(-61f,0f,174f),new Vector3(-43f,0f,188f)
        };
        for(int i=0;i<houses.Length;i++)
            PlaceImportedBuilding("Environment/Modular/"+houses[i],housePositions[i],7.5f,11f,11f);
    }

    void PlaceImportedBuilding(string resourcePath,Vector3 position,float targetHeight,float maxWidth,float maxDepth)
    {
        GameObject prefab=Resources.Load<GameObject>(resourcePath);
        if(prefab==null)
        {
            Debug.LogWarning("Optional modular building asset missing: "+resourcePath);
            return;
        }
        GameObject instance=Instantiate(prefab);
        instance.name="Imported "+prefab.name;
        instance.transform.position=position;
        instance.transform.rotation=Quaternion.identity;
        Renderer[] renderers=instance.GetComponentsInChildren<Renderer>(true);
        bool found=false;
        Bounds bounds=new Bounds(instance.transform.position,Vector3.zero);
        foreach(Renderer renderer in renderers)
        {
            if(renderer==null||!renderer.enabled)continue;
            if(!found){bounds=renderer.bounds;found=true;}else bounds.Encapsulate(renderer.bounds);
        }
        if(!found||bounds.size.y<.1f)
        {
            Destroy(instance);
            Debug.LogWarning("Modular building has no visible mesh bounds: "+resourcePath);
            return;
        }
        float horizontal=Mathf.Max(bounds.size.x,bounds.size.z);
        float scale=Mathf.Min(targetHeight/bounds.size.y,Mathf.Min(maxWidth/Mathf.Max(.1f,bounds.size.x),maxDepth/Mathf.Max(.1f,bounds.size.z)));
        scale=Mathf.Clamp(scale,.1f,4f);
        instance.transform.localScale=Vector3.one*scale;
        instance.transform.position=position-new Vector3(bounds.center.x-instance.transform.position.x, bounds.min.y-instance.transform.position.y, bounds.center.z-instance.transform.position.z)*scale;
        Debug.Log("Loaded imported modular building: "+resourcePath+" at scale "+scale);
    }

    void BuildWorldBoundaries(){
        // Invisible collider walls stop the player after the forest without blocking the forest itself.
        GameObject west=B("Invisible west world boundary",new Vector3(-84f,4f,20f),new Vector3(1f,8f,220f),grass);
        GameObject east=B("Invisible east world boundary",new Vector3(84f,4f,20f),new Vector3(1f,8f,220f),grass);
        GameObject south=B("Invisible south world boundary",new Vector3(0,4f,-84f),new Vector3(168f,8f,1f),grass);
        GameObject north=B("Invisible village world boundary",new Vector3(0,4f,198f),new Vector3(168f,8f,1f),grass);
        foreach(GameObject wall in new[]{west,east,south,north}){Renderer r=wall.GetComponent<Renderer>();if(r!=null)r.enabled=false;}
    }
    void BuildFountainPlazaDecor(){
        C("Fountain plaza stone ring",new Vector3(0,.045f,13f),new Vector3(11.2f,.08f,11.2f),stone,Quaternion.identity);
        for(int i=0;i<8;i++){
            float a=i*Mathf.PI/4f;
            Vector3 p=new Vector3(Mathf.Cos(a)*8.3f,.1f,13f+Mathf.Sin(a)*8.3f);
            BVisual("Fountain plaza paving tile",p,new Vector3(1.25f,.12f,1.25f),tile2);
            GameObject planter=BVisual("Fountain flower planter",p+new Vector3(0,.28f,0),new Vector3(1.15f,.52f,1.15f),wood);
            for(int f=0;f<3;f++){
                Vector3 fp=p+new Vector3(Mathf.Cos(f*2.1f)*.28f,.7f,Mathf.Sin(f*2.1f)*.28f);
                GameObject flower=S("Fountain plaza flower",fp,new Vector3(.28f,.36f,.28f),f%2==0?pink:gold);
                Collider fc=flower.GetComponent<Collider>();if(fc!=null)Destroy(fc);
            }
        }
        for(int side=-1;side<=1;side+=2){
            BVisual("Fountain plaza low wall",new Vector3(side*13f,.32f,13f),new Vector3(.55f,.64f,16f),stone);
            for(int i=0;i<3;i++){
                GameObject shrub=S("Fountain plaza shrub",new Vector3(side*13f,.85f,7f+i*6f),new Vector3(1.4f,1.25f,1.4f),green);
                Collider c=shrub.GetComponent<Collider>();if(c!=null)Destroy(c);
            }
        }
        for(int i=0;i<6;i++){
            float x=-7.5f+i*3f;
            BVisual("Fountain plaza short bollard",new Vector3(x,.42f,23.5f),new Vector3(.22f,.84f,.22f),metal);
            S("Fountain bollard cap",new Vector3(x,.88f,23.5f),new Vector3(.28f,.18f,.28f),gold);
        }
    }
    bool TryBuildCityAsset(string assetName,Vector3 center,Vector3 targetSize,float yaw,string instanceName,bool addCollider=true,string resourceFolder="Environment/City"){
        GameObject prefab=Resources.Load<GameObject>(resourceFolder+"/"+assetName);
        if(prefab==null)return false;
        GameObject instance=Instantiate(prefab);
        instance.name=instanceName;
        instance.transform.rotation=Quaternion.Euler(0,yaw,0);
        instance.transform.position=Vector3.zero;
        Renderer[] renderers=instance.GetComponentsInChildren<Renderer>(true);
        if(renderers==null||renderers.Length==0){Destroy(instance);return false;}
        Bounds bounds=renderers[0].bounds;
        for(int i=1;i<renderers.Length;i++)bounds.Encapsulate(renderers[i].bounds);
        Vector3 size=bounds.size;
        if(size.x<.001f||size.y<.001f||size.z<.001f){Destroy(instance);return false;}
        float fit=Mathf.Min(targetSize.x/size.x,targetSize.y/size.y,targetSize.z/size.z);
        instance.transform.localScale=Vector3.one*fit;
        bounds=renderers[0].bounds;
        for(int i=1;i<renderers.Length;i++)bounds.Encapsulate(renderers[i].bounds);
        instance.transform.position+=new Vector3(center.x-bounds.center.x,center.y-bounds.min.y,center.z-bounds.center.z);
        if(addCollider){
            BoxCollider box=instance.GetComponent<BoxCollider>();
            if(box==null)box=instance.AddComponent<BoxCollider>();
            Vector3 worldCenter=center+Vector3.up*(targetSize.y*.5f);
            Vector3 scale=instance.transform.lossyScale;
            box.center=instance.transform.InverseTransformPoint(worldCenter);
            box.size=new Vector3(targetSize.x/Mathf.Max(.001f,Mathf.Abs(scale.x)),targetSize.y/Mathf.Max(.001f,Mathf.Abs(scale.y)),targetSize.z/Mathf.Max(.001f,Mathf.Abs(scale.z)));
        }
        return true;
    }
    void BuildResidentialBlock(Vector3 center,int side,Material facade,int number){
        float frontZ=center.z-side*4.3f;
        char model=(char)('a'+((number-1)%21));
        bool builtModular=false;
        if(number%6==0){
            char sample=(char)('a'+((number/6)%3));
            builtModular=TryBuildCityAsset("building-sample-house-"+sample,center,new Vector3(9.2f,10.5f,8.6f),side==1?180f:0f,"Kenney modular sample house "+number,true,"Environment/Modular");
        }
        if(builtModular||TryBuildCityAsset("building-type-"+model,center,new Vector3(9.2f,10.5f,8.6f),side==1?180f:0f,"Kenney suburban building "+number,true)){
            GameObject assetSign=new GameObject("Apartment number sign "+number);
            assetSign.transform.position=new Vector3(center.x,2.45f,frontZ-side*.22f);
            assetSign.transform.rotation=Quaternion.Euler(0,side==1?180f:0f,0);
            if(side==1)assetSign.transform.localScale=new Vector3(-1f,1f,1f);
            TextMesh assetLabel=assetSign.AddComponent<TextMesh>();
            assetLabel.text="NO "+number;assetLabel.font=Resources.GetBuiltinResource<Font>("Arial.ttf");
            assetLabel.fontSize=30;assetLabel.characterSize=.16f;assetLabel.anchor=TextAnchor.MiddleCenter;
            assetLabel.alignment=TextAlignment.Center;assetLabel.color=Color.white;
            return;
        }
        B("Outer apartment block "+number,center+Vector3.up*5.25f,new Vector3(9.2f,10.5f,8.6f),facade);
        B("Apartment ground floor plinth "+number,center+new Vector3(0,.42f,0),new Vector3(9.35f,.84f,8.72f),stone);
        BVisual("Apartment roof trim "+number,center+Vector3.up*10.62f,new Vector3(9.55f,.25f,8.95f),roof);
        B("Apartment entrance door "+number,new Vector3(center.x,1.25f,frontZ),new Vector3(1.35f,2.45f,.12f),wood);
        BVisual("Apartment door glass "+number,new Vector3(center.x,1.72f,frontZ-side*.07f),new Vector3(.62f,1.1f,.025f),glass);
        B("Apartment door step "+number,new Vector3(center.x,.12f,frontZ-side*.48f),new Vector3(2.1f,.24f,.9f),stone);
        for(int floor=0;floor<3;floor++){
            float y=3.1f+floor*3.05f;
            for(int window=-1;window<=1;window+=2){
                float wx=center.x+window*2.65f;
                BVisual("Apartment window frame "+number,new Vector3(wx,y,frontZ),new Vector3(1.72f,1.55f,.13f),metal);
                BVisual("Apartment window glass "+number,new Vector3(wx,y,frontZ-side*.08f),new Vector3(1.48f,1.3f,.035f),glass);
                BVisual("Apartment balcony slab "+number,new Vector3(wx,y-.95f,frontZ-side*.58f),new Vector3(2.05f,.14f,1.15f),stone);
                BVisual("Apartment balcony rail "+number,new Vector3(wx,y-.43f,frontZ-side*1.12f),new Vector3(2.05f,.78f,.1f),metal);
                BVisual("Apartment balcony side rail "+number,new Vector3(wx-window*.98f,y-.43f,frontZ-side*.58f),new Vector3(.1f,.78f,1.1f),metal);
                BVisual("Apartment flower box "+number,new Vector3(wx,y-.79f,frontZ-side*.8f),new Vector3(.8f,.22f,.25f),wood);
                GameObject plant=S("Apartment balcony plant "+number,new Vector3(wx,y-.62f,frontZ-side*.8f),new Vector3(.42f,.38f,.4f),green);
                Collider plantCollider=plant.GetComponent<Collider>();if(plantCollider!=null)Destroy(plantCollider);
            }
        }
        BVisual("Apartment rooftop water tank "+number,center+new Vector3(2.8f,11.35f,1.7f),new Vector3(1.65f,1.2f,1.65f),metal);
        GameObject dish=C("Apartment satellite dish "+number,center+new Vector3(-2.8f,11.2f,1.4f),new Vector3(1.15f,.12f,1.15f),stone,Quaternion.Euler(18f,0,0));
        Collider dishCollider=dish.GetComponent<Collider>();if(dishCollider!=null)Destroy(dishCollider);
        BVisual("Apartment air conditioner "+number,new Vector3(center.x-3.4f,2.8f,frontZ-side*.3f),new Vector3(.9f,.55f,.48f),stone);
        GameObject sign=new GameObject("Apartment number sign "+number);
        sign.transform.position=new Vector3(center.x,2.45f,frontZ-side*.16f);
        sign.transform.rotation=Quaternion.Euler(0,side==1?180f:0f,0);
        if(side==1)sign.transform.localScale=new Vector3(-1f,1f,1f);
        TextMesh label=sign.AddComponent<TextMesh>();
        label.text="NO "+number;label.font=Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.fontSize=30;label.characterSize=.16f;label.anchor=TextAnchor.MiddleCenter;
        label.alignment=TextAlignment.Center;label.color=Color.white;
    }
    void RoadMark(Vector3 p,Vector3 scale){var mark=B("Road marking",p,scale,stone);Destroy(mark.GetComponent<Collider>());}
    void Shop(Vector3 p,int side,Material wall,int index){
        float inward=-side,fx=p.x+inward*4.56f;
        // Upper floors are solid; the ground floor is built from separate walls so the doorway is genuinely open.
        // Five apartment levels above each ground-floor shop.
        B("Upper apartment floors",p+Vector3.up*11.25f,new Vector3(9,15.3f,10),wall);
        B("Flat roof",p+Vector3.up*19.02f,new Vector3(9.2f,.34f,10.2f),roof);
        for(int cornerX=-1;cornerX<=1;cornerX+=2)for(int cornerZ=-1;cornerZ<=1;cornerZ+=2)
            B("Apartment facade corner column",p+new Vector3(cornerX*4.42f,11.25f,cornerZ*4.92f),new Vector3(.22f,15.1f,.22f),stone);
        B("Shop rear wall",new Vector3(p.x+side*4.35f,1.8f,p.z),new Vector3(.3f,3.6f,9.6f),wall);
        B("Shop side wall A",new Vector3(p.x,1.8f,p.z-4.85f),new Vector3(8.7f,3.6f,.3f),wall);
        B("Shop side wall B",new Vector3(p.x,1.8f,p.z+4.85f),new Vector3(8.7f,3.6f,.3f),wall);
        // Front wall segments leave a 1.5m entrance opening at the door.
        B("Shopfront left pier",new Vector3(fx,1.8f,p.z-4.15f),new Vector3(.3f,3.6f,1.7f),wall);
        B("Shopfront right pier lower",new Vector3(fx,1.8f,p.z-.65f),new Vector3(.3f,3.6f,2.3f),wall);
        B("Shopfront right pier upper",new Vector3(fx,1.8f,p.z+3.85f),new Vector3(.3f,3.6f,2.3f),wall);
        B("Shop window header",new Vector3(fx,3.42f,p.z+1.6f),new Vector3(.3f,.36f,2.25f),wall);
        B("Shop window sill",new Vector3(fx,.12f,p.z+1.6f),new Vector3(.3f,.24f,2.25f),wall);
        B("Shopfront lintel",new Vector3(fx,3.45f,p.z-2.55f),new Vector3(.3f,.3f,1.55f),wall);
        // Opaque 2D-style display panels prevent seeing through the shop windows.
        var display=B("Opaque shop display panel",new Vector3(fx+inward*.04f,1.75f,p.z+1.6f),new Vector3(.12f,2.75f,2.2f),MakeShopPoster(index));
        Destroy(display.GetComponent<Collider>());
        var door=B("Shop door leaf",new Vector3(fx+inward*.12f,1.48f,p.z-2.55f),new Vector3(.12f,2.8f,1.42f),wood);
        Destroy(door.GetComponent<Collider>());
        Material accent=M(StoreAccent(index));
        B("Shop awning",new Vector3(fx+inward*.65f,3.55f,p.z),new Vector3(1.25f,.28f,8.2f),accent);
        B("Shop identity panel",new Vector3(fx+inward*.24f,4.02f,p.z+1.5f),new Vector3(.22f,.72f,4.15f),accent);
        GameObject nameObject=new GameObject("Shop name — "+StoreName(index));
        nameObject.transform.position=new Vector3(fx+inward*.38f,4.02f,p.z+1.5f);
        nameObject.transform.rotation=Quaternion.Euler(0,side==-1?90f:-90f,0);
        TextMesh shopText=nameObject.AddComponent<TextMesh>();
        shopText.text=StoreName(index);shopText.font=Resources.GetBuiltinResource<Font>("Arial.ttf");
        shopText.fontSize=34;shopText.characterSize=.24f;shopText.anchor=TextAnchor.MiddleCenter;shopText.alignment=TextAlignment.Center;shopText.color=Color.white;
        nameObject.GetComponent<MeshRenderer>().sortingOrder=3;
        for(int floor=0;floor<5;floor++)for(int w=-1;w<=1;w++){
            float floorY=4.48f+floor*2.9f;
            float windowZ=p.z+w*2.8f, balconyY=floorY;
            var win=B("Apartment window",new Vector3(fx,5.2f+floor*2.9f,windowZ),new Vector3(.15f,1.45f,1.7f),glass);
            Destroy(win.GetComponent<Collider>());
            B("Window sill",new Vector3(fx+inward*.12f,4.43f+floor*2.9f,windowZ),new Vector3(.28f,.12f,1.9f),stone);
            B("Apartment balcony slab",new Vector3(fx+inward*.72f,balconyY,windowZ),new Vector3(1.55f,.14f,2.12f),stone);
            B("Apartment balcony front rail",new Vector3(fx+inward*1.42f,balconyY+.46f,windowZ),new Vector3(.12f,.78f,2.12f),metal);
            B("Apartment balcony side rail A",new Vector3(fx+inward*.72f,balconyY+.46f,windowZ-1.02f),new Vector3(1.5f,.78f,.1f),metal);
            B("Apartment balcony side rail B",new Vector3(fx+inward*.72f,balconyY+.46f,windowZ+1.02f),new Vector3(1.5f,.78f,.1f),metal);
            B("Balcony flower box",new Vector3(fx+inward*1.12f,balconyY+.14f,windowZ),new Vector3(.42f,.28f,.86f),wood);
            S("Balcony flowers",new Vector3(fx+inward*1.14f,balconyY+.42f,windowZ),new Vector3(.62f,.36f,.9f),pink);
        }
    }
    string StoreName(int index){
        string[] names={"BAKKAL","BERBER","ÇAY OCAĞI","KAHVEHANE","MARKET","BUTİK","KUAFÖR","AKSESUARCI","FIRIN","TAMİRCİ"};
        return names[Mathf.Clamp(index,0,9)];
    }
    Color StoreAccent(int index){
        Color[] colors={new Color(.78f,.24f,.12f),new Color(.18f,.48f,.65f),new Color(.8f,.56f,.18f),new Color(.35f,.48f,.37f),new Color(.7f,.22f,.32f),new Color(.46f,.26f,.65f),new Color(.18f,.57f,.5f),new Color(.85f,.46f,.18f),new Color(.75f,.3f,.12f),new Color(.28f,.38f,.62f)};
        return colors[Mathf.Clamp(index,0,9)];
    }
    Material MakeShopPoster(int index)
    {
        // Each storefront gets its own 2D illustrated interior image, not a see-through hole.
        const int width=192,height=128;
        var tex=new Texture2D(width,height,TextureFormat.RGBA32,false);
        Color[] backgrounds={new Color(.88f,.79f,.62f),new Color(.72f,.79f,.82f),new Color(.89f,.76f,.48f),new Color(.73f,.68f,.55f),new Color(.86f,.83f,.72f),new Color(.79f,.72f,.82f),new Color(.78f,.83f,.79f),new Color(.87f,.76f,.59f),new Color(.91f,.79f,.62f),new Color(.68f,.73f,.77f)};
        Color[] accents={new Color(.8f,.18f,.16f),new Color(.18f,.42f,.62f),new Color(.82f,.58f,.18f),new Color(.37f,.45f,.34f),new Color(.76f,.2f,.26f),new Color(.48f,.3f,.63f),new Color(.2f,.53f,.45f),new Color(.83f,.42f,.16f),new Color(.72f,.25f,.12f),new Color(.26f,.39f,.55f)};
        Color bg=backgrounds[Mathf.Clamp(index,0,9)],accent=accents[Mathf.Clamp(index,0,9)];
        Color shelf=new Color(.27f,.19f,.14f),shadow=new Color(.17f,.15f,.14f);
        for(int y=0;y<height;y++)for(int x=0;x<width;x++){
            float shade=.86f+.14f*(float)y/height;
            tex.SetPixel(x,y,bg*shade);
        }
        PosterRect(tex,0,0,width,15,shadow);
        PosterRect(tex,10,20,172,6,shelf);
        PosterRect(tex,10,65,172,6,shelf);
        PosterRect(tex,10,108,172,6,shelf);
        // A counter and warm ceiling lights make the display read like a shop interior.
        PosterRect(tex,18,17,156,3,new Color(.96f,.88f,.67f));
        PosterRect(tex,76,18,40,8,accent);
        for(int row=0;row<3;row++)for(int col=0;col<7;col++){
            int x=17+col*24,y=27+row*43;
            int h=20+((col+row+index)%3)*5;
            Color item=((col+row)%2==0)?accent:new Color(.25f,.48f,.57f);
            if(index==2||index==3){ // tea house / kahvehane: cups and a samovar
                PosterRect(tex,x+5,y,12,11,new Color(.94f,.92f,.84f));
                PosterRect(tex,x+8,y+11,6,8,new Color(.48f,.22f,.12f));
                PosterRect(tex,x+3,y+19,16,3,shadow);
            }else if(index==8){ // bakery: bread loaves
                PosterRect(tex,x+2,y+5,19,13,new Color(.72f,.42f,.16f));
                PosterRect(tex,x+6,y+10,3,2,new Color(.96f,.78f,.43f));
                PosterRect(tex,x+13,y+10,3,2,new Color(.96f,.78f,.43f));
            }else if(index==1||index==6){ // barber / hairdresser
                PosterRect(tex,x+2,y,19,22,new Color(.68f,.78f,.82f));
                PosterRect(tex,x+5,y+3,13,15,new Color(.3f,.25f,.22f));
                PosterRect(tex,x+1,y+22,21,3,accent);
            }else if(index==9){ // repair shop
                PosterRect(tex,x+2,y+4,19,18,new Color(.43f,.48f,.52f));
            }else{
                PosterRect(tex,x+3,y,18,h,item);
                PosterRect(tex,x+6,y+4,12,3,new Color(.96f,.9f,.72f));
                PosterRect(tex,x+6,y+10,9,2,shadow);
            }
        }
        tex.Apply(false,true);
        var material=new Material(ResolveDivaShader());
        if(material.HasProperty("_MainTex"))material.mainTexture=tex;
        if(material.HasProperty("_BaseMap"))material.SetTexture("_BaseMap",tex);
        material.color=Color.white;
        return material;
    }
    void PosterRect(Texture2D tex,int x,int y,int width,int height,Color color)
    {
        for(int px=Mathf.Max(0,x);px<Mathf.Min(tex.width,x+width);px++)
            for(int py=Mathf.Max(0,y);py<Mathf.Min(tex.height,y+height);py++)
                tex.SetPixel(px,py,color);
    }
    void BuildMotorbike(Vector3 position,int type,int paint,int upgrade,bool owned,bool preview){
        GameObject root=new GameObject("Keko rideable motorbike");
        root.transform.position=position;
        parkedMotorbike=root.transform;
        Color[] paints={new Color(.88f,.12f,.24f),new Color(.12f,.36f,.85f),new Color(.95f,.66f,.12f),new Color(.12f,.62f,.38f),new Color(.12f,.12f,.15f),new Color(.91f,.91f,.9f)};
        Material bikePaint=M(paints[Mathf.Clamp(paint,0,5)],.48f);
        float wheelRadius=type==1?.52f:type==0?.43f:type==3?.48f:.43f;
        float forkHeight=type==3?1.12f:type==1?1.02f:.68f;
        string[] bikeNames={"Keko CG 125","Keko Enduro","Keko Naked","Keko Chopper","Keko Sport"};
        root.name=bikeNames[Mathf.Clamp(type,0,4)];
        root.SetActive(owned||preview);

        motorRearWheel=MotorbikePart(root.transform,"Rear tyre",PrimitiveType.Cylinder,new Vector3(0,wheelRadius,-.88f),new Vector3(.18f,wheelRadius*2f,wheelRadius*2f),metal,Quaternion.Euler(0,0,90)).transform;
        motorFrontWheel=MotorbikePart(root.transform,"Front tyre",PrimitiveType.Cylinder,new Vector3(0,wheelRadius,1.0f),new Vector3(.18f,wheelRadius*2f,wheelRadius*2f),metal,Quaternion.Euler(0,0,90)).transform;
        MotorbikePart(root.transform,"Rear wheel hub",PrimitiveType.Cylinder,new Vector3(0,wheelRadius,-.88f),new Vector3(.2f,wheelRadius*.72f,wheelRadius*.72f),gold,Quaternion.Euler(0,0,90));
        MotorbikePart(root.transform,"Front wheel hub",PrimitiveType.Cylinder,new Vector3(0,wheelRadius,1.0f),new Vector3(.2f,wheelRadius*.72f,wheelRadius*.72f),gold,Quaternion.Euler(0,0,90));
        MotorbikePart(root.transform,"Motor engine",PrimitiveType.Cube,new Vector3(0,.78f,-.08f),new Vector3(.72f,.55f,.82f),metal,Quaternion.identity);
        MotorbikePart(root.transform,"Painted fuel tank",PrimitiveType.Sphere,new Vector3(0,type==3?1.02f:1.14f,.18f),new Vector3(type==0?.72f:.78f,type==3?.4f:.52f,type==3?1.08f:.95f),bikePaint,Quaternion.identity);
        MotorbikePart(root.transform,"Motorbike seat",PrimitiveType.Cube,new Vector3(0,type==3?1.13f:1.28f,-.55f),new Vector3(type==3?.8f:.72f,.18f,type==1?1.15f:.9f),wood,Quaternion.identity);
        MotorbikePart(root.transform,"Front mudguard",PrimitiveType.Cube,new Vector3(0,wheelRadius+.36f,1.08f),new Vector3(.52f,.12f,type==1?1.12f:.82f),bikePaint,Quaternion.identity);
        MotorbikePart(root.transform,"Rear mudguard",PrimitiveType.Cube,new Vector3(0,.87f,-1.0f),new Vector3(.58f,.12f,.72f),metal,Quaternion.identity);
        MotorbikePart(root.transform,"Front fork left",PrimitiveType.Cylinder,new Vector3(-.2f,forkHeight,.77f),new Vector3(.09f,forkHeight,.09f),metal,Quaternion.Euler(type==3?-28f:-17f,0,0));
        MotorbikePart(root.transform,"Front fork right",PrimitiveType.Cylinder,new Vector3(.2f,forkHeight,.77f),new Vector3(.09f,forkHeight,.09f),metal,Quaternion.Euler(type==3?-28f:-17f,0,0));
        MotorbikePart(root.transform,"Handlebar",PrimitiveType.Cube,new Vector3(0,type==3?1.72f:1.48f,.7f),new Vector3(type==3?1.35f:1.15f,.09f,.13f),metal,Quaternion.identity);
        if(type==0){
            MotorbikePart(root.transform,"CG side cover left",PrimitiveType.Cube,new Vector3(-.37f,.86f,-.18f),new Vector3(.16f,.34f,.54f),bikePaint,Quaternion.identity);
            MotorbikePart(root.transform,"CG side cover right",PrimitiveType.Cube,new Vector3(.37f,.86f,-.18f),new Vector3(.16f,.34f,.54f),bikePaint,Quaternion.identity);
            MotorbikePart(root.transform,"CG exhaust pipe",PrimitiveType.Cylinder,new Vector3(-.4f,.55f,-.48f),new Vector3(.13f,.82f,.13f),metal,Quaternion.Euler(82f,0,0));
            MotorbikePart(root.transform,"CG exhaust end",PrimitiveType.Cylinder,new Vector3(-.4f,.62f,-.88f),new Vector3(.15f,.18f,.15f),stone,Quaternion.Euler(82f,0,0));
            MotorbikePart(root.transform,"CG engine cooling fins",PrimitiveType.Cube,new Vector3(-.39f,.81f,-.05f),new Vector3(.08f,.38f,.5f),stone,Quaternion.identity);
            MotorbikePart(root.transform,"CG chain cover",PrimitiveType.Cube,new Vector3(-.25f,.47f,-.72f),new Vector3(.08f,.2f,.58f),metal,Quaternion.identity);
            MotorbikePart(root.transform,"CG front number plate",PrimitiveType.Cube,new Vector3(0,1.65f,.78f),new Vector3(.46f,.28f,.08f),stone,Quaternion.identity);
        }
        else if(type==1)MotorbikePart(root.transform,"Enduro high beak",PrimitiveType.Cube,new Vector3(0,1.15f,1.18f),new Vector3(.72f,.13f,.7f),bikePaint,Quaternion.Euler(-12,0,0));
        else if(type==2)MotorbikePart(root.transform,"Naked side panels",PrimitiveType.Cube,new Vector3(0,.95f,-.12f),new Vector3(.95f,.34f,.62f),bikePaint,Quaternion.identity);
        else if(type==3){
            MotorbikePart(root.transform,"Chopper low tank",PrimitiveType.Sphere,new Vector3(0,1.0f,.05f),new Vector3(.68f,.36f,1.15f),bikePaint,Quaternion.identity);
            MotorbikePart(root.transform,"Chopper extended fork brace",PrimitiveType.Cylinder,new Vector3(0,.92f,1.12f),new Vector3(.09f,.95f,.09f),metal,Quaternion.Euler(-28,0,0));
        }else{
            MotorbikePart(root.transform,"Sport left fairing",PrimitiveType.Cube,new Vector3(-.35f,.95f,.35f),new Vector3(.26f,.58f,.72f),bikePaint,Quaternion.Euler(0,0,-12));
            MotorbikePart(root.transform,"Sport right fairing",PrimitiveType.Cube,new Vector3(.35f,.95f,.35f),new Vector3(.26f,.58f,.72f),bikePaint,Quaternion.Euler(0,0,12));
        }
        MotorbikePart(root.transform,"Headlamp",PrimitiveType.Sphere,new Vector3(0,1.38f,.92f),new Vector3(.38f,.34f,.2f),gold,Quaternion.identity);
        MotorbikePart(root.transform,"Tail lamp",PrimitiveType.Sphere,new Vector3(0,1.08f,-1.02f),new Vector3(.28f,.18f,.12f),bikePaint,Quaternion.identity);
        MotorbikePart(root.transform,"Front left indicator",PrimitiveType.Sphere,new Vector3(-.4f,1.22f,.9f),new Vector3(.13f,.1f,.12f),gold,Quaternion.identity);
        MotorbikePart(root.transform,"Front right indicator",PrimitiveType.Sphere,new Vector3(.4f,1.22f,.9f),new Vector3(.13f,.1f,.12f),gold,Quaternion.identity);
        MotorbikePart(root.transform,"Rear left indicator",PrimitiveType.Sphere,new Vector3(-.35f,1.05f,-.92f),new Vector3(.12f,.09f,.1f),gold,Quaternion.identity);
        MotorbikePart(root.transform,"Rear right indicator",PrimitiveType.Sphere,new Vector3(.35f,1.05f,-.92f),new Vector3(.12f,.09f,.1f),gold,Quaternion.identity);
        MotorbikePart(root.transform,"Front brake disc left",PrimitiveType.Cylinder,new Vector3(-.115f,wheelRadius,1.0f),new Vector3(.035f,wheelRadius*1.55f,wheelRadius*1.55f),stone,Quaternion.Euler(0,0,90));
        MotorbikePart(root.transform,"Front brake disc right",PrimitiveType.Cylinder,new Vector3(.115f,wheelRadius,1.0f),new Vector3(.035f,wheelRadius*1.55f,wheelRadius*1.55f),stone,Quaternion.Euler(0,0,90));
        MotorbikePart(root.transform,"Rear brake disc",PrimitiveType.Cylinder,new Vector3(-.115f,wheelRadius,-.88f),new Vector3(.035f,wheelRadius*1.4f,wheelRadius*1.4f),stone,Quaternion.Euler(0,0,90));
        MotorbikePart(root.transform,"Left foot peg",PrimitiveType.Cylinder,new Vector3(-.48f,.55f,-.12f),new Vector3(.08f,.26f,.08f),metal,Quaternion.Euler(0,0,90));
        MotorbikePart(root.transform,"Right foot peg",PrimitiveType.Cylinder,new Vector3(.48f,.55f,-.12f),new Vector3(.08f,.26f,.08f),metal,Quaternion.Euler(0,0,90));
        MotorbikePart(root.transform,"Engine cooling fin one",PrimitiveType.Cube,new Vector3(.37f,.79f,-.08f),new Vector3(.035f,.42f,.68f),stone,Quaternion.identity);
        MotorbikePart(root.transform,"Engine cooling fin two",PrimitiveType.Cube,new Vector3(-.37f,.79f,-.08f),new Vector3(.035f,.42f,.68f),stone,Quaternion.identity);
        MotorbikePart(root.transform,"Instrument cluster",PrimitiveType.Cube,new Vector3(0,1.54f,.62f),new Vector3(.42f,.18f,.23f),metal,Quaternion.identity);
        MotorbikePart(root.transform,"Speedometer glass",PrimitiveType.Cube,new Vector3(0,1.62f,.72f),new Vector3(.31f,.09f,.025f),radioScreen,Quaternion.identity);
        MotorbikePart(root.transform,"Left handle grip",PrimitiveType.Cylinder,new Vector3(-.62f,type==3?1.72f:1.48f,.7f),new Vector3(.07f,.18f,.07f),wood,Quaternion.Euler(0,0,90));
        MotorbikePart(root.transform,"Right handle grip",PrimitiveType.Cylinder,new Vector3(.62f,type==3?1.72f:1.48f,.7f),new Vector3(.07f,.18f,.07f),wood,Quaternion.Euler(0,0,90));
        MotorbikePart(root.transform,"Chain guard",PrimitiveType.Cube,new Vector3(.24f,.52f,-.52f),new Vector3(.12f,.09f,.66f),metal,Quaternion.identity);
        MotorbikePart(root.transform,"Exhaust",PrimitiveType.Cylinder,new Vector3(.43f,.52f,-.58f),new Vector3(.13f,.7f,.13f),metal,Quaternion.Euler(90,0,90));
        if(upgrade>0){
            MotorbikePart(root.transform,"Performance exhaust tip",PrimitiveType.Cylinder,new Vector3(.48f,.59f,-.62f),new Vector3(.16f,.38f,.16f),gold,Quaternion.Euler(90,0,90));
            MotorbikePart(root.transform,"Engine guard",PrimitiveType.Cube,new Vector3(0,.66f,-.05f),new Vector3(.92f,.12f,.95f),metal,Quaternion.identity);
        }
        MotorbikePart(root.transform,"Left mirror stem",PrimitiveType.Cylinder,new Vector3(-.42f,1.68f,.66f),new Vector3(.04f,.42f,.04f),metal,Quaternion.Euler(0,0,-18));
        MotorbikePart(root.transform,"Right mirror stem",PrimitiveType.Cylinder,new Vector3(.42f,1.68f,.66f),new Vector3(.04f,.42f,.04f),metal,Quaternion.Euler(0,0,18));
        MotorbikePart(root.transform,"Left mirror",PrimitiveType.Sphere,new Vector3(-.46f,1.9f,.66f),new Vector3(.26f,.17f,.12f),glass,Quaternion.identity);
        MotorbikePart(root.transform,"Right mirror",PrimitiveType.Sphere,new Vector3(.46f,1.9f,.66f),new Vector3(.26f,.17f,.12f),glass,Quaternion.identity);
    }
    GameObject MotorbikePart(Transform parent,string name,PrimitiveType type,Vector3 localPosition,Vector3 scale,Material material,Quaternion rotation){
        GameObject part=GameObject.CreatePrimitive(type);part.name=name;part.transform.SetParent(parent,false);
        part.transform.localPosition=localPosition;part.transform.localScale=scale;part.transform.localRotation=rotation;
        Renderer renderer=part.GetComponent<Renderer>();if(renderer)renderer.sharedMaterial=material;
        Collider collider=part.GetComponent<Collider>();if(collider)Destroy(collider);return part;
    }
    public void ConfigureGarageMotorbike(int type,int paint,int upgrade,bool owned,bool showPreview){
        if(IsRiding&&player!=null)DismountMotorbike(player);
        if(parkedMotorbike!=null)Destroy(parkedMotorbike.gameObject);
        motorbikeType=Mathf.Clamp(type,0,4);
        motorbikePaint=Mathf.Clamp(paint,0,5);
        motorbikeUpgrade=Mathf.Clamp(upgrade,0,3);
        motorbikeOwned=owned;
        BuildMotorbike(new Vector3(9,.12f,-9),motorbikeType,motorbikePaint,motorbikeUpgrade,owned,showPreview);
    }
    public bool IsNearMotorbike(Vector3 position){return motorbikeOwned&&!IsRiding&&Time.time>=motorbikeInteractAfter&&parkedMotorbike!=null&&Vector3.Distance(position,parkedMotorbike.position)<3.8f;}
    public bool MountMotorbike(Transform rider){
        if(rider==null||!IsNearMotorbike(rider.position))return false;
        parkedMotorbike.SetParent(rider,false);parkedMotorbike.localPosition=new Vector3(0,-.12f,0);parkedMotorbike.localRotation=Quaternion.identity;
        IsRiding=true;vehicleThrottle=false;vehicleBrake=false;SetVehiclePedalsVisible(true);motorbikeInteractAfter=Time.time+.65f;if(DivaAudioManager.Instance!=null)DivaAudioManager.Instance.SetBikeEngine(true,false,0f);CameraFollow follow=FindObjectOfType<CameraFollow>();if(follow!=null)follow.SetRideMode(true);return true;
    }
    public void DismountMotorbike(Transform rider){
        if(!IsRiding||parkedMotorbike==null)return;
        vehicleWheelie=false;vehicleTuck=false;
        Vector3 dropPosition=rider!=null?rider.position+rider.right*1.6f:parkedMotorbike.position;
        float heading=rider!=null?rider.eulerAngles.y:parkedMotorbike.eulerAngles.y;
        parkedMotorbike.SetParent(null,true);parkedMotorbike.position=new Vector3(dropPosition.x,.12f,dropPosition.z);parkedMotorbike.rotation=Quaternion.Euler(0,heading,0);
        IsRiding=false;CurrentSpeedKmh=0f;if(DivaAudioManager.Instance!=null)DivaAudioManager.Instance.SetBikeEngine(false,false,0f);SetVehiclePedalsVisible(false);motorbikeInteractAfter=Time.time+1.5f;CameraFollow follow=FindObjectOfType<CameraFollow>();if(follow!=null)follow.SetRideMode(false);
    }
    void Tree(Vector3 p){
        if(TryBuildCityAsset("tree-large",p,new Vector3(4.8f,5.5f,4.8f),0f,"Kenney low-poly tree",false))return;
        C("Mature tree trunk",p+Vector3.up*1.55f,new Vector3(.48f,1.55f,.48f),bark,Quaternion.identity);
        for(int side=-1;side<=1;side+=2){
            C("Tree branch",p+new Vector3(side*.48f,2.65f,.02f),new Vector3(.18f,.82f,.18f),bark,Quaternion.Euler(0,0,side*-28));
            S("Rounded leaf cluster",p+new Vector3(side*.72f,3.15f,.02f),new Vector3(2.05f,2.15f,2.05f),green);
        }
        S("Tree central canopy",p+Vector3.up*3.35f,new Vector3(2.7f,2.75f,2.7f),green);
        S("Tree upper foliage",p+new Vector3(-.35f,4.15f,.22f),new Vector3(1.75f,1.75f,1.75f),green);
        S("Tree lower foliage",p+new Vector3(.25f,2.75f,-.48f),new Vector3(1.85f,1.7f,1.85f),green);
    }
    void Bench(Vector3 p,float angle){
        GameObject root=new GameObject("Wooden park bench");root.transform.position=p;root.transform.rotation=Quaternion.Euler(0,angle,0);
        B("Seat",p+Vector3.up*.65f,new Vector3(2.5f,.16f,.65f),wood,root.transform);
        B("Backrest",p+new Vector3(0,1.15f,.28f),new Vector3(2.5f,.85f,.14f),wood,root.transform);
        for(int x=-1;x<=1;x+=2)B("Leg",p+new Vector3(x,.32f,0),new Vector3(.13f,.65f,.5f),metal,root.transform);
    }
    void Lamp(Vector3 p){
        GameObject root=new GameObject("Falling streetlight pole");
        root.transform.position=p;
        GameObject pole=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name="Streetlight pole body";pole.transform.SetParent(root.transform,false);
        pole.transform.localPosition=new Vector3(0,3f,0);pole.transform.localScale=new Vector3(.12f,3f,.12f);
        pole.GetComponent<Renderer>().sharedMaterial=metal;
        GameObject arm=GameObject.CreatePrimitive(PrimitiveType.Cube);
        arm.name="Streetlight arm";arm.transform.SetParent(root.transform,false);
        arm.transform.localPosition=new Vector3(0,5.8f,.65f);arm.transform.localScale=new Vector3(.12f,.12f,1.35f);
        arm.GetComponent<Renderer>().sharedMaterial=metal;
        GameObject lamp=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        lamp.name="Streetlight lamp";lamp.transform.SetParent(root.transform,false);
        lamp.transform.localPosition=new Vector3(0,5.65f,1.25f);lamp.transform.localScale=new Vector3(.48f,.22f,.48f);
        lamp.GetComponent<Renderer>().sharedMaterial=gold;
        root.AddComponent<DivaWobblePole>();
    }
    void Fountain(Vector3 p){
        C("Fountain base",p+Vector3.up*.28f,new Vector3(8.5f,.28f,8.5f),stone,Quaternion.identity);
        C("Fountain basin",p+Vector3.up*.62f,new Vector3(7.4f,.45f,7.4f),tile2,Quaternion.identity);
        C("Water",p+Vector3.up*.88f,new Vector3(6.7f,.08f,6.7f),glass,Quaternion.identity);
        C("Fountain centerpiece",p+Vector3.up*1.4f,new Vector3(1.25f,.9f,1.25f),stone,Quaternion.identity);
        S("Water spray",p+Vector3.up*2.35f,new Vector3(.65f,1.5f,.65f),glass);
    }
    void Bicycle(Vector3 p){
        for(int i=-1;i<=1;i+=2)C("Parked bicycle wheel",p+new Vector3(0,.8f,i*.9f),new Vector3(.13f,1.36f,1.36f),metal,Quaternion.Euler(0,0,90));
        C("Bicycle frame",p+new Vector3(0,.8f,0),new Vector3(.09f,1.2f,.09f),pink,Quaternion.Euler(0,0,90));
        B("Bicycle saddle",p+new Vector3(0,1.15f,-.05f),new Vector3(.48f,.12f,.25f),wood);
        C("Bicycle handlebar",p+new Vector3(0,1.55f,.82f),new Vector3(.08f,.65f,.08f),metal,Quaternion.identity);
    }
    GameObject RoachPart(Transform parent,string n,PrimitiveType type,Vector3 pos,Vector3 scale,Material material)
    {
        GameObject o=GameObject.CreatePrimitive(type);o.name=n;o.transform.SetParent(parent,false);
        o.transform.localPosition=pos;o.transform.localScale=scale;
        Renderer r=o.GetComponent<Renderer>();if(r)r.sharedMaterial=material;
        Collider col=o.GetComponent<Collider>();if(col)Destroy(col);return o;
    }
    Transform RoachRod(Transform parent,string n,Vector3 a,Vector3 b,float radius,Material material)
    {
        Vector3 delta=b-a;GameObject rod=RoachPart(parent,n,PrimitiveType.Cylinder,(a+b)*.5f,new Vector3(radius,delta.magnitude*.5f,radius),material);
        rod.transform.localRotation=Quaternion.FromToRotation(Vector3.up,delta.normalized);return rod.transform;
    }
    GameObject HumanPart(Transform parent,string name,PrimitiveType type,Vector3 localPosition,Vector3 scale,Material material){
        GameObject part=GameObject.CreatePrimitive(type);part.name=name;part.transform.SetParent(parent,false);
        part.transform.localPosition=localPosition;part.transform.localScale=scale;
        Renderer renderer=part.GetComponent<Renderer>();if(renderer)renderer.sharedMaterial=material;
        Collider collider=part.GetComponent<Collider>();if(collider)Destroy(collider);return part;
    }
    Transform HumanPivot(Transform parent,string name,Vector3 localPosition){
        GameObject pivot=new GameObject(name);pivot.transform.SetParent(parent,false);pivot.transform.localPosition=localPosition;return pivot.transform;
    }
    GameObject HumanHat(Transform parent,string name,Material material,int style){
        GameObject root=new GameObject(name);root.transform.SetParent(parent,false);root.transform.localPosition=new Vector3(0,.84f,-.025f);
        if(style<=2){HumanPart(root.transform,"Hat crown",PrimitiveType.Sphere,new Vector3(0,.07f,0),new Vector3(.36f,.17f,.34f),material);HumanPart(root.transform,"Hat visor",PrimitiveType.Cylinder,new Vector3(0,.015f,.16f),new Vector3(.25f,.025f,.19f),material);}
        else if(style==3){HumanPart(root.transform,"Beanie dome",PrimitiveType.Sphere,new Vector3(0,.08f,0),new Vector3(.34f,.2f,.33f),material);HumanPart(root.transform,"Beanie cuff",PrimitiveType.Cylinder,new Vector3(0,.015f,0),new Vector3(.34f,.055f,.33f),material);}
        else{HumanPart(root.transform,"Bucket hat crown",PrimitiveType.Cylinder,new Vector3(0,.09f,0),new Vector3(.29f,.1f,.29f),material);HumanPart(root.transform,"Bucket hat brim",PrimitiveType.Cylinder,new Vector3(0,.035f,0),new Vector3(.43f,.035f,.42f),material);}
        return root;
    }
    GameObject HumanGlasses(Transform parent,string name,Material frame){
        GameObject root=new GameObject(name);root.transform.SetParent(parent,false);root.transform.localPosition=new Vector3(0,.7f,.158f);
        for(int side=-1;side<=1;side+=2)HumanPart(root.transform,"Glasses lens frame",PrimitiveType.Cube,new Vector3(side*.095f,0,0),new Vector3(.13f,.095f,.035f),frame);
        HumanPart(root.transform,"Glasses bridge",PrimitiveType.Cube,Vector3.zero,new Vector3(.075f,.025f,.025f),frame);
        for(int side=-1;side<=1;side+=2)HumanPart(root.transform,"Glasses arm",PrimitiveType.Cube,new Vector3(side*.19f,-.005f,-.065f),new Vector3(.12f,.025f,.025f),frame);
        return root;
    }
    void BuildPlayer(){
        GameObject root=new GameObject("Keko character");
        root.transform.position=new Vector3(0,.06f,0);
        player=root.transform;

        controller=root.AddComponent<CharacterController>();
        controller.height=1.84f;
        controller.radius=.32f;
        controller.center=new Vector3(0,.92f,0);
        controller.stepOffset=.3f;
        controller.skinWidth=.025f;
        controller.minMoveDistance=0f;

        // The visible character must come from the imported Quaternius FBX prefab.
        // No procedural or primitive human is used as a fallback.
        TryLoadCustomPlayerModel(root.transform);

        footstepClip=CreateFootstepClip();
        footstepSource=root.AddComponent<AudioSource>();
        footstepSource.playOnAwake=false;
        footstepSource.loop=false;
        footstepSource.spatialBlend=.25f;
        footstepSource.volume=.22f;

        DivaCollisionRelay collisionRelay=root.AddComponent<DivaCollisionRelay>();
        collisionRelay.Owner=this;
    }
    // Load the imported humanoid player prefab. Missing assets are reported clearly; no cube-person fallback is created.
    void TryLoadCustomPlayerModel(Transform host)
    {
        GameObject prefab=Resources.Load<GameObject>("Characters/KekoPlayer");
        if(prefab==null)
            throw new InvalidOperationException("KekoPlayer prefab is missing. The character build preprocessor did not create it.");

        GameObject instance=Instantiate(prefab,host,false);
        instance.name="Custom Keko Player Model";
        instance.transform.localPosition=Vector3.zero;
        instance.transform.localRotation=Quaternion.identity;
        instance.transform.localScale=Vector3.one;

        Renderer[] renderers=instance.GetComponentsInChildren<Renderer>(true);
        bool foundBounds=false;
        Bounds bounds=new Bounds(host.position,Vector3.zero);
        for(int i=0;i<renderers.Length;i++)
        {
            Renderer renderer=renderers[i];
            if(renderer==null||!renderer.enabled)continue;
            if(!foundBounds){bounds=renderer.bounds;foundBounds=true;}
            else bounds.Encapsulate(renderer.bounds);
        }

        if(!foundBounds||bounds.size.y<.05f)
        {
            Destroy(instance);
            throw new InvalidOperationException("KekoPlayer FBX has no visible renderer mesh; refusing to start with an invisible player.");
        }

        float scale=Mathf.Clamp(1.78f/bounds.size.y,.1f,10f);
        Vector3 offset=bounds.center-host.position;
        float feetOffset=bounds.min.y-host.position.y;
        instance.transform.localScale=Vector3.one*scale;
        instance.transform.localPosition=new Vector3(-offset.x*scale,-feetOffset*scale,-offset.z*scale);

        // Disable only the built-in character renderers; keep the player controller and gameplay scripts.
        Renderer[] hostRenderers=host.GetComponentsInChildren<Renderer>(true);
        for(int i=0;i<hostRenderers.Length;i++)
        {
            Renderer renderer=hostRenderers[i];
            if(renderer==null)continue;
            bool belongsToCustomModel=renderer.transform==instance.transform||renderer.transform.IsChildOf(instance.transform);
            if(!belongsToCustomModel)renderer.enabled=false;
        }

        if(humanoidAnimator!=null)humanoidAnimator.enabled=false;
        Animator customAnimator=instance.GetComponentInChildren<Animator>(true);
        if(customAnimator==null || customAnimator.avatar==null || !customAnimator.avatar.isHuman)
            throw new InvalidOperationException("KekoPlayer has no valid Humanoid Animator Avatar. Check the FBX import rig settings.");
        customAnimator.applyRootMotion=false;
        if(customAnimator.runtimeAnimatorController==null)customAnimator.enabled=false;
        riggedAnimator=instance.GetComponent<KekoRiggedLocomotion>();
        if(riggedAnimator==null)riggedAnimator=instance.AddComponent<KekoRiggedLocomotion>();
        riggedAnimator.Initialize(customAnimator);
        if(riggedAnimator==null || !riggedAnimator.enabled)
            throw new InvalidOperationException("Keko player Humanoid locomotion could not initialize.");
        Debug.Log("Custom Keko player model and Humanoid locomotion loaded from Resources/Characters/KekoPlayer.");
    }

    AudioClip CreateFootstepClip(){
        const int rate=22050, samples=3072;float[] data=new float[samples];System.Random random=new System.Random(17);
        for(int i=0;i<samples;i++){
            float t=(float)i/samples;float envelope=Mathf.Pow(1f-t,3.5f);
            float noise=(float)(random.NextDouble()*2.0-1.0);
            float thump=Mathf.Sin(2f*Mathf.PI*(82f-28f*t)*i/rate);
            data[i]=(noise*.58f+thump*.42f)*envelope*.34f;
        }
        AudioClip clip=AudioClip.Create("Keko soft footstep",samples,1,rate,false);clip.SetData(data,0);return clip;
    }
    public void SetFootstepsEnabled(bool enabled){footstepEnabled=enabled;if(!enabled&&footstepSource!=null)footstepSource.Stop();}
    public void SetMovementEnabled(bool enabled){
        movementEnabled=enabled;
        if(stick!=null){
            if(!enabled)stick.ResetInput();
            stick.gameObject.SetActive(enabled);
        }
        if(!enabled)IsMoving=false;
    }
    public void SetMovementMultiplier(float multiplier){movementMultiplier=Mathf.Clamp(multiplier,.65f,1f);}
    public void ApplyGraphicsPreset(){DivaGraphicsProfile.ApplyLighting(sunLight);DivaGraphicsProfile.ApplyCamera(cam);}
    public void PlayVictoryDance(){if(humanoidAnimator!=null)humanoidAnimator.PlayVictoryDance();}
    public Vector3 PublicBenchPosition { get { return new Vector3(11f,.12f,13f); } }
    public bool IsNearPublicBench(Vector3 position){return Vector3.Distance(new Vector3(position.x,0,position.z),new Vector3(PublicBenchPosition.x,0,PublicBenchPosition.z))<2.8f;}
    // Imported character appearance is intentionally left untouched. No procedural
    // clothing, hats, glasses, or accessory overlays are attached to the player.
    public void ApplyPlayerLook(int top,int pants,int shoes,int hat,int glasses){ }

    void BuildCamera(){
        GameObject go=new GameObject("Main Camera");go.tag="MainCamera";cam=go.AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.Skybox;cam.nearClipPlane=.1f;cam.farClipPlane=220;cam.fieldOfView=58;DivaGraphicsProfile.ApplyCamera(cam);
        go.AddComponent<AudioListener>();cameraFollow=go.AddComponent<CameraFollow>();cameraFollow.target=player;cameraFollow.Snap();
    }
    void BuildUI(){
        if(FindObjectOfType<EventSystem>()==null)new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
        GameObject co=new GameObject("Mobile HUD",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        Canvas c=co.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;
        CanvasScaler cs=co.GetComponent<CanvasScaler>();cs.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution=new Vector2(1280,720);cs.matchWidthOrHeight=.5f;
        Texture2D t=new Texture2D(64,64,TextureFormat.RGBA32,false);
        for(int y=0;y<64;y++)for(int x=0;x<64;x++){float dx=x-31.5f,dy=y-31.5f;t.SetPixel(x,y,dx*dx+dy*dy<31*31?Color.white:Color.clear);}
        t.Apply();Sprite circle=Sprite.Create(t,new Rect(0,0,64,64),new Vector2(.5f,.5f),64);
        GameObject b=new GameObject("Movement joystick",typeof(Image));b.transform.SetParent(co.transform,false);
        RectTransform r=b.GetComponent<RectTransform>();r.anchorMin=Vector2.zero;r.anchorMax=Vector2.zero;r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(164,148);r.sizeDelta=new Vector2(166,166);
        Image im=b.GetComponent<Image>();im.sprite=circle;im.color=new Color(.04f,.05f,.07f,.42f);
        GameObject h=new GameObject("Joystick thumb",typeof(Image));h.transform.SetParent(b.transform,false);
        RectTransform hr=h.GetComponent<RectTransform>();hr.anchorMin=hr.anchorMax=new Vector2(.5f,.5f);
        hr.pivot=new Vector2(.5f,.5f);hr.sizeDelta=new Vector2(64,64);
        Image hi=h.GetComponent<Image>();hi.sprite=circle;hi.color=new Color(.92f,.92f,.96f,.9f);
        stick=b.AddComponent<TouchStick>();stick.handle=hr;
        throttleButton=CreatePedal(co.transform,"GAZ",new Vector2(1,0),new Vector2(-132,142),new Color(.18f,.62f,.34f));
        wheelieButton=CreatePedal(co.transform,"ÖN KALDIR",new Vector2(1,0),new Vector2(-270,142),new Color(.76f,.48f,.12f));
        tuckButton=CreatePedal(co.transform,"YATARAK",new Vector2(1,0),new Vector2(-270,62),new Color(.16f,.4f,.72f));
        brakeButton=CreatePedal(co.transform,"FREN",new Vector2(1,0),new Vector2(-132,62),new Color(.78f,.24f,.28f));
        throttleButton.SetActive(false);brakeButton.SetActive(false);wheelieButton.SetActive(false);tuckButton.SetActive(false);
        KekoTasbihInventory inventory=co.AddComponent<KekoTasbihInventory>();
        inventory.Initialize(player);
        CreateActionButton(co.transform,"YUMRUK",new Vector2(1f,0f),new Vector2(-430f,145f),false);
        CreateActionButton(co.transform,"TEKME",new Vector2(1f,0f),new Vector2(-590f,145f),true);
    }
    void CreateActionButton(Transform parent,string label,Vector2 anchor,Vector2 position,bool kick)
    {
        GameObject buttonObject=new GameObject(label+" solo animation button",typeof(Image),typeof(Button));
        buttonObject.transform.SetParent(parent,false);
        RectTransform rect=buttonObject.GetComponent<RectTransform>();
        rect.anchorMin=rect.anchorMax=anchor;rect.pivot=new Vector2(.5f,.5f);
        rect.anchoredPosition=position;rect.sizeDelta=new Vector2(142f,76f);
        Image image=buttonObject.GetComponent<Image>();
        if(KekoUiAssetLibrary.ButtonSprite!=null){image.sprite=KekoUiAssetLibrary.ButtonSprite;image.type=Image.Type.Sliced;}
        image.color=kick?new Color(.68f,.34f,.16f,.92f):new Color(.18f,.35f,.62f,.92f);
        Button button=buttonObject.GetComponent<Button>();button.targetGraphic=image;
        button.onClick.AddListener(()=>{if(riggedAnimator!=null)riggedAnimator.PlayNonContactAction(kick);});
        GameObject labelObject=new GameObject(label+" label",typeof(Text));labelObject.transform.SetParent(buttonObject.transform,false);
        RectTransform labelRect=labelObject.GetComponent<RectTransform>();labelRect.anchorMin=Vector2.zero;labelRect.anchorMax=Vector2.one;
        labelRect.offsetMin=Vector2.zero;labelRect.offsetMax=Vector2.zero;
        Text text=labelObject.GetComponent<Text>();text.text=label;text.alignment=TextAnchor.MiddleCenter;
        text.font=Resources.GetBuiltinResource<Font>("Arial.ttf");text.fontSize=20;text.fontStyle=FontStyle.Bold;
        text.color=Color.white;text.raycastTarget=false;
    }
    GameObject CreatePedal(Transform parent,string label,Vector2 anchor,Vector2 position,Color color){
        GameObject button=new GameObject(label+" pedal",typeof(Image));button.transform.SetParent(parent,false);
        RectTransform rect=button.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=anchor;rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=position;rect.sizeDelta=new Vector2(label.Length>6?148:118,82);
        Image image=button.GetComponent<Image>();if(KekoUiAssetLibrary.ButtonSprite!=null){image.sprite=KekoUiAssetLibrary.ButtonSprite;image.type=Image.Type.Sliced;}image.color=new Color(color.r,color.g,color.b,.88f);
        GameObject textObject=new GameObject(label+" label",typeof(Text));textObject.transform.SetParent(button.transform,false);
        RectTransform textRect=textObject.GetComponent<RectTransform>();textRect.anchorMin=Vector2.zero;textRect.anchorMax=Vector2.one;textRect.offsetMin=Vector2.zero;textRect.offsetMax=Vector2.zero;
        Text text=textObject.GetComponent<Text>();text.text=label;text.alignment=TextAnchor.MiddleCenter;text.font=Resources.GetBuiltinResource<Font>("Arial.ttf");text.fontSize=label.Length>6?17:24;text.fontStyle=FontStyle.Bold;text.color=Color.white;text.raycastTarget=false;
        VehiclePedalButton pedal=button.AddComponent<VehiclePedalButton>();pedal.onPressed=value=>{if(label=="GAZ")vehicleThrottle=value;else if(label=="FREN")vehicleBrake=value;else if(label=="ÖN KALDIR"){vehicleWheelie=value;if(value)vehicleTuck=false;}else if(label=="YATARAK"){vehicleTuck=value;if(value)vehicleWheelie=false;}};
        return button;
    }
    public void SetVehiclePedalsVisible(bool visible){
        if(throttleButton)throttleButton.SetActive(visible);if(brakeButton)brakeButton.SetActive(visible);if(wheelieButton)wheelieButton.SetActive(visible);if(tuckButton)tuckButton.SetActive(visible);
        if(!visible){vehicleThrottle=false;vehicleBrake=false;vehicleWheelie=false;vehicleTuck=false;}
    }
    void UpdateDayNight(){
        if(sunLight==null)return;
        worldTimeMinutes+=Time.deltaTime*4f;
        while(worldTimeMinutes>=1440f){worldTimeMinutes-=1440f;worldDay=Mathf.Min(1000000,worldDay+1);SaveWorldClock();}
        bool nightGuest=CurrentHour>=23 || CurrentHour<5;
        IsNightHutGuestAvailable=nightGuest;
        if(nightHutUncleRoot!=null && nightHutUncleRoot.activeSelf!=nightGuest)nightHutUncleRoot.SetActive(nightGuest);
        float cycle=worldTimeMinutes/1440f;
        float sunHeight=Mathf.Sin((cycle-.25f)*Mathf.PI*2f);
        float daylight=Mathf.Clamp01((sunHeight+.08f)/.95f);
        sunLight.intensity=Mathf.Lerp(.12f,1.25f,daylight);
        sunLight.transform.rotation=Quaternion.Euler(18f+sunHeight*52f,-32f,0);
        RenderSettings.ambientLight=Color.Lerp(new Color(.16f,.18f,.28f),new Color(.72f,.73f,.76f),daylight);
        RenderSettings.fogColor=Color.Lerp(new Color(.1f,.13f,.22f),new Color(.55f,.68f,.78f),daylight);
    }
    void SaveWorldClock(){PlayerPrefs.SetInt("diva_world_day",worldDay);PlayerPrefs.SetFloat("diva_world_time",worldTimeMinutes);PlayerPrefs.Save();}
    public void AdvanceWorldTimeHours(float hours){
        if(float.IsNaN(hours)||float.IsInfinity(hours)||hours<=0f)return;
        float total=worldTimeMinutes+Mathf.Clamp(hours,0f,24f)*60f;
        int days=Mathf.FloorToInt(total/1440f);worldDay=Mathf.Clamp(worldDay+days,1,1000000);worldTimeMinutes=Mathf.Repeat(total,1440f);
        SaveWorldClock();UpdateDayNight();
    }
    void OnApplicationPause(bool paused){if(paused)SaveWorldClock();}
    void OnApplicationQuit(){SaveWorldClock();}
    void Update(){
        UpdateDayNight();

        if(controller==null||stick==null||cam==null)return;
        if(!movementEnabled){
            IsMoving=false;CurrentSpeedKmh=0f;CurrentMoveSpeed=0f;
            if(DivaAudioManager.Instance!=null)DivaAudioManager.Instance.SetBikeEngine(IsRiding,false,0f);
            if(cameraFollow!=null)cameraFollow.SetMoving(false);
            if(controller.isGrounded)ySpeed=-1.5f;else ySpeed-=22*Time.deltaTime;
            controller.Move(Vector3.up*ySpeed*Time.deltaTime);
            return;
        }
        Vector2 v=stick.Value;float inputStrength=Mathf.Clamp01(v.magnitude);Vector3 f=cam.transform.forward;f.y=0;f.Normalize();
        Vector3 r=cam.transform.right;r.y=0;r.Normalize();Vector3 move=r*v.x+f*v.y;if(move.sqrMagnitude>1)move.Normalize();
        float baseSpeed=4.6f;
        if(IsRiding){
            baseSpeed=10f+motorbikeType*1.3f+motorbikeUpgrade*1.5f+(vehicleTuck?7f:0f);
            if(parkedMotorbike!=null)parkedMotorbike.localRotation=Quaternion.Slerp(parkedMotorbike.localRotation,Quaternion.Euler(vehicleWheelie?-17f:vehicleTuck?9f:0f,0,0),Time.deltaTime*7f);
            if(vehicleThrottle&&!vehicleBrake){player.Rotate(0f,v.x*92f*Time.deltaTime,0f);move=player.forward;}
            else move=Vector3.zero;
            if(vehicleBrake)baseSpeed=0f;
            if(vehicleThrottle&&!vehicleBrake){float wheelSpin=baseSpeed*Time.deltaTime*95f;if(motorFrontWheel!=null)motorFrontWheel.Rotate(Vector3.right,wheelSpin,Space.Self);if(motorRearWheel!=null)motorRearWheel.Rotate(Vector3.right,wheelSpin,Space.Self);}
            CurrentSpeedKmh=vehicleThrottle&&!vehicleBrake?baseSpeed*3.6f:0f;
        }else CurrentSpeedKmh=0f;
        if(DivaAudioManager.Instance!=null)DivaAudioManager.Instance.SetBikeEngine(IsRiding,vehicleThrottle&&!vehicleBrake,CurrentSpeedKmh/85f);
        bool walking=move.sqrMagnitude>.025f;IsMoving=walking;CurrentMoveSpeed=walking&&!IsRiding?baseSpeed*movementMultiplier*inputStrength:0f;
        if(cameraFollow!=null)cameraFollow.SetMovementDirection(move,v.y);
        if(walking){player.rotation=Quaternion.Slerp(player.rotation,Quaternion.LookRotation(move),Time.deltaTime*11);walkClock+=Time.deltaTime*10f;
            if(footstepEnabled&&footstepSource!=null&&footstepClip!=null&&Time.time>=nextFootstep){footstepSource.pitch=.94f+Mathf.PingPong(Time.time*.13f,.12f);footstepSource.PlayOneShot(footstepClip);nextFootstep=Time.time+.38f;}
        }
        else walkClock=Mathf.Lerp(walkClock,0,Time.deltaTime*5f);
        if(humanoidAnimator!=null){humanoidAnimator.SetMotion(walking&&!IsRiding,CurrentMoveSpeed>=3.7f,IsRiding);humanoidAnimator.SetVehicleTrick(vehicleTuck,vehicleWheelie);}
        if(riggedAnimator!=null)riggedAnimator.SetMotion(walking&&!IsRiding,CurrentMoveSpeed>=3.7f,IsRiding,vehicleTuck,vehicleWheelie);
        if(controller.isGrounded)ySpeed=-1.5f;else ySpeed-=22*Time.deltaTime;
        controller.Move((move*(baseSpeed*movementMultiplier)+Vector3.up*ySpeed)*Time.deltaTime);
    }
    public void HandleControllerCollision(ControllerColliderHit hit){
        if(!IsRiding||hit==null||hit.collider==null||hit.normal.y>.55f||Time.time<nextVehicleBumpTime)return;
        DivaWobblePole pole=hit.collider.GetComponentInParent<DivaWobblePole>();
        if(pole==null)return;
        nextVehicleBumpTime=Time.time+1.2f;
        pole.Bump(player!=null?player.forward:Vector3.forward);
        CurrentSpeedKmh=Mathf.Max(0f,CurrentSpeedKmh-4f);
        Debug.Log("Keko Simulator: playful arcade bump.");
    }
    void OnGUI(){if(string.IsNullOrEmpty(startupError))return;GUI.color=new Color(.08f,.08f,.1f,.96f);GUI.Box(new Rect(12,12,Screen.width-24,Screen.height-24),"");GUI.color=Color.white;GUI.Label(new Rect(28,28,Screen.width-56,Screen.height-56),startupError);}
}
public class CameraFollow:MonoBehaviour{
    static readonly RaycastHit[] cameraHits=new RaycastHit[24];
    public Transform target;
    float yaw=0f,pitch=8f,distance=4.2f;
    const float DefaultPitch=8f,DefaultDistance=4.2f,CameraReturnDelay=6f;
    float savedYaw,savedPitch,savedDistance,cinematicUntil,lastOrbitInputTime;
    bool indoor,cinematic,mouseOrbit,menuOverview,firstPerson,resumeFirstPersonAfterCinematic,playerMoving,movingTowardCamera;
    GameObject firstPersonHands; Renderer[] hiddenHeadRenderers; bool[] hiddenHeadStates; int hiddenHeadCount;
    public bool IsFirstPerson { get { return firstPerson; } }
    int orbitFinger=int.MinValue;Vector2 lastPointer;
    public void SetMenuOverview(bool enabled){
        menuOverview=enabled;
        cinematic=false;
        if(enabled){
            transform.position=new Vector3(0f,30f,-39f);
            transform.rotation=Quaternion.LookRotation(new Vector3(0f,0f,15f)-transform.position,Vector3.up);
        }else{
            yaw=0f;pitch=DefaultPitch;distance=DefaultDistance;
            Snap();
        }
    }
    void Update(){
        if(cinematic&&Time.time>=cinematicUntil){cinematic=false;yaw=savedYaw;pitch=savedPitch;distance=savedDistance;if(resumeFirstPersonAfterCinematic){resumeFirstPersonAfterCinematic=false;SetFirstPerson(true);}}
        if(cinematic||menuOverview)return;
        if(Input.touchCount>=2){
            Touch first=Input.GetTouch(0),second=Input.GetTouch(1);
            bool firstOverUI=EventSystem.current!=null&&EventSystem.current.IsPointerOverGameObject(first.fingerId);
            bool secondOverUI=EventSystem.current!=null&&EventSystem.current.IsPointerOverGameObject(second.fingerId);
            // A pinch is a camera gesture only when both fingers are outside the HUD.
            // This prevents a joystick finger plus a camera finger from unexpectedly zooming.
            if(!firstOverUI&&!secondOverUI){
                float previous=Vector2.Distance(first.position-first.deltaPosition,second.position-second.deltaPosition);
                float current=Vector2.Distance(first.position,second.position);
                float minimum=indoor?2.2f:2.8f,maximum=indoor?5.2f:8f;
                if(Mathf.Abs(current-previous)>.5f)lastOrbitInputTime=Time.time;
                distance=Mathf.Clamp(distance-(current-previous)*.012f,minimum,maximum);
                orbitFinger=int.MinValue;
                return;
            }
        }
        if(Input.touchCount>0){
            for(int i=0;i<Input.touchCount;i++){
                Touch touch=Input.GetTouch(i);
                if(touch.phase==TouchPhase.Began&&orbitFinger==int.MinValue&&
                    (EventSystem.current==null||!EventSystem.current.IsPointerOverGameObject(touch.fingerId))){
                    orbitFinger=touch.fingerId;lastPointer=touch.position;
                }else if(touch.fingerId==orbitFinger){
                    if(touch.phase==TouchPhase.Moved){ApplyOrbit(touch.position-lastPointer);lastPointer=touch.position;}
                    if(touch.phase==TouchPhase.Ended||touch.phase==TouchPhase.Canceled)orbitFinger=int.MinValue;
                }
            }
        }else{
            if(Input.GetMouseButtonDown(0)&&
                (EventSystem.current==null||!EventSystem.current.IsPointerOverGameObject())){mouseOrbit=true;lastPointer=Input.mousePosition;}
            if(Input.GetMouseButton(0)&&mouseOrbit){Vector2 now=Input.mousePosition;ApplyOrbit(now-lastPointer);lastPointer=now;}
            if(Input.GetMouseButtonUp(0))mouseOrbit=false;
        }
    }
    void ApplyOrbit(Vector2 delta){
        // Match the camera's orbit to the user's drag direction: dragging right
        // rotates the view right instead of making the camera feel reversed.
        lastOrbitInputTime=Time.time;
        yaw=Mathf.Repeat(yaw+delta.x*.22f,360f);
        pitch=Mathf.Clamp(pitch+delta.y*.16f,firstPerson?-45f:-8f,firstPerson?50f:38f);
    }
    public void SetMoving(bool moving){playerMoving=moving;if(!moving)movingTowardCamera=false;}
    public void SetMovementDirection(Vector3 movement,float forwardInput){
        playerMoving=movement.sqrMagnitude>.025f;
        movingTowardCamera=playerMoving&&forwardInput>.55f;
        if(movingTowardCamera)lastOrbitInputTime=Time.time;
    }
    void RecenterWhenIdle(){
        if(cinematic||menuOverview||firstPerson||indoor||movingTowardCamera||Time.time-lastOrbitInputTime<CameraReturnDelay)return;
        yaw=Mathf.LerpAngle(yaw,0f,Time.deltaTime*1.7f);
        pitch=Mathf.Lerp(pitch,DefaultPitch,Time.deltaTime*1.7f);
        distance=Mathf.Lerp(distance,DefaultDistance,Time.deltaTime*1.7f);
    }
    public void SetFirstPerson(bool enabled){
        if(firstPerson==enabled)return;
        firstPerson=enabled;
        if(enabled){
            HidePlayerHead(true);
            BuildFirstPersonHands();
            if(firstPersonHands!=null)firstPersonHands.SetActive(true);
            yaw=0f;pitch=0f;
        }else{
            HidePlayerHead(false);
            if(firstPersonHands!=null)firstPersonHands.SetActive(false);
            yaw=0f;pitch=DefaultPitch;distance=DefaultDistance;
        }
        Snap();
    }
    void HidePlayerHead(bool hidden){
        if(target==null)return;
        if(hidden){
            Renderer[] all=target.GetComponentsInChildren<Renderer>(true);
            hiddenHeadRenderers=new Renderer[all.Length];hiddenHeadStates=new bool[all.Length];hiddenHeadCount=0;
            float headHeight=target.position.y+1.55f;
            for(int i=0;i<all.Length;i++){
                Renderer candidate=all[i];
                if(candidate==null||!candidate.enabled||candidate.bounds.center.y<headHeight)continue;
                hiddenHeadRenderers[hiddenHeadCount]=candidate;hiddenHeadStates[hiddenHeadCount]=candidate.enabled;
                hiddenHeadCount++;candidate.enabled=false;
            }
        }else{
            for(int i=0;i<hiddenHeadCount;i++)
                if(hiddenHeadRenderers[i]!=null)hiddenHeadRenderers[i].enabled=hiddenHeadStates[i];
            hiddenHeadCount=0;
        }
    }
    void BuildFirstPersonHands(){
        if(firstPersonHands!=null)return;
        firstPersonHands=new GameObject("First person visible hands");
        firstPersonHands.transform.SetParent(transform,false);
        AddHandPart("Left jacket sleeve",PrimitiveType.Capsule,new Vector3(-.29f,-.34f,.53f),new Vector3(.14f,.34f,.14f),new Color(.08f,.09f,.12f));
        AddHandPart("Right jacket sleeve",PrimitiveType.Capsule,new Vector3(.29f,-.34f,.53f),new Vector3(.14f,.34f,.14f),new Color(.08f,.09f,.12f));
        AddHandPart("Left hand",PrimitiveType.Sphere,new Vector3(-.29f,-.16f,.78f),new Vector3(.14f,.15f,.14f),new Color(.72f,.48f,.32f));
        AddHandPart("Right hand",PrimitiveType.Sphere,new Vector3(.29f,-.16f,.78f),new Vector3(.14f,.15f,.14f),new Color(.72f,.48f,.32f));
    }
    void AddHandPart(string partName,PrimitiveType type,Vector3 localPosition,Vector3 localScale,Color color){
        GameObject part=GameObject.CreatePrimitive(type);part.name=partName;part.transform.SetParent(firstPersonHands.transform,false);
        part.transform.localPosition=localPosition;part.transform.localScale=localScale;
        Collider hit=part.GetComponent<Collider>();if(hit!=null)Destroy(hit);
        Renderer renderer=part.GetComponent<Renderer>();if(renderer!=null)renderer.material.color=color;
    }
    public void SetIndoor(bool value){
        indoor=value;cinematic=false;
        if(indoor){distance=3.1f;pitch=13f;yaw=0f;}else{distance=DefaultDistance;pitch=DefaultPitch;yaw=0f;}
        Snap();
    }
    public void SetRideMode(bool riding){
        if(indoor)return;
        cinematic=false;distance=riding?5.8f:DefaultDistance;pitch=riding?10f:DefaultPitch;yaw=0f;Snap();
    }
    public void PlayCinematic(float seconds){
        if(indoor||target==null)return;
        savedYaw=yaw;savedPitch=pitch;savedDistance=distance;
        resumeFirstPersonAfterCinematic=firstPerson;
        if(firstPerson)SetFirstPerson(false);
        cinematic=true;cinematicUntil=Time.time+Mathf.Max(1f,seconds);
    }
    public void Snap(){
        if(target==null)return;
        if(firstPerson){
            transform.position=target.position+Vector3.up*1.56f+target.forward*.035f;
            transform.rotation=Quaternion.Euler(-pitch,target.eulerAngles.y+yaw,0f);
            return;
        }
        Vector3 look=target.position+Vector3.up*1.22f;transform.position=ResolveCameraPosition(look,GetDesiredPosition());transform.LookAt(look);
    }
    Vector3 ResolveCameraPosition(Vector3 look,Vector3 desired){
        Vector3 ray=desired-look;float distance=ray.magnitude;if(distance<=.01f)return desired;
        Vector3 direction=ray/distance;float nearest=distance;
        int hitCount=Physics.SphereCastNonAlloc(look,.30f,direction,cameraHits,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<hitCount;i++){
            Collider hitCollider=cameraHits[i].collider;
            if(hitCollider==null||hitCollider.transform==target||hitCollider.transform.IsChildOf(target))continue;
            if(cameraHits[i].distance>0f&&cameraHits[i].distance<nearest)nearest=cameraHits[i].distance;
        }
        return nearest<distance?look+direction*Mathf.Max(.18f,nearest-.12f):desired;
    }
    Vector3 GetDesiredPosition(){
        float y=yaw*Mathf.Deg2Rad,p=pitch*Mathf.Deg2Rad;
        Vector3 direction=new Vector3(Mathf.Sin(y)*Mathf.Cos(p),Mathf.Sin(p),-Mathf.Cos(y)*Mathf.Cos(p));
        float d=cinematic?Mathf.Lerp(distance,6.7f,.22f):distance;
        // Keep the third-person orbit in world space. TransformPoint used to rotate
        // the camera offset with the player's facing direction, making the camera spin
        // whenever the character turned while moving.
        Vector3 worldOffset=new Vector3(direction.x*d,1.72f+direction.y*d,direction.z*d);
        return target.position+worldOffset;
    }
    void LateUpdate(){
        if(target==null)return;
        if(firstPerson&&!cinematic&&!menuOverview){
            Vector3 eye=target.position+Vector3.up*1.56f+target.forward*.035f;
            Quaternion view=Quaternion.Euler(-pitch,target.eulerAngles.y+yaw,0f);
            transform.position=Vector3.Lerp(transform.position,eye,Time.deltaTime*16f);
            transform.rotation=Quaternion.Slerp(transform.rotation,view,Time.deltaTime*16f);
            if(firstPersonHands!=null){
                float sway=playerMoving?Mathf.Sin(Time.time*9f)*.022f:Mathf.Sin(Time.time*2f)*.006f;
                firstPersonHands.transform.localPosition=new Vector3(0f,-.01f+Mathf.Abs(sway)*.35f,sway);
            }
            return;
        }
        if(menuOverview){
            Vector3 menuPosition=new Vector3(0f,30f,-39f);
            Quaternion menuRotation=Quaternion.LookRotation(new Vector3(0f,0f,15f)-menuPosition,Vector3.up);
            transform.position=Vector3.Lerp(transform.position,menuPosition,Time.deltaTime*1.6f);
            transform.rotation=Quaternion.Slerp(transform.rotation,menuRotation,Time.deltaTime*1.6f);
            return;
        }
        if(cinematic){yaw+=Time.deltaTime*17f;pitch=Mathf.Lerp(pitch,18f,Time.deltaTime*1.8f);}
        else RecenterWhenIdle();
        Vector3 look=target.position+Vector3.up*1.22f;
        Vector3 safePosition=ResolveCameraPosition(look,GetDesiredPosition());
        transform.position=Vector3.Lerp(transform.position,safePosition,Time.deltaTime*(cinematic?3.8f:8f));
        transform.LookAt(look);
    }
}
public class TouchStick:MonoBehaviour,IPointerDownHandler,IDragHandler,IPointerUpHandler{
    public RectTransform handle;public Vector2 Value{get;private set;}RectTransform rect;int pointer=int.MinValue;const float Radius=51;
    void Awake(){rect=GetComponent<RectTransform>();}
    public void OnPointerDown(PointerEventData e){if(pointer!=int.MinValue)return;pointer=e.pointerId;OnDrag(e);}
    public void OnDrag(PointerEventData e){
        if(e.pointerId!=pointer)return;Vector2 local;
        if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,e.position,e.pressEventCamera,out local))return;
        Vector2 normalized=new Vector2(local.x/(rect.sizeDelta.x*.5f),local.y/(rect.sizeDelta.y*.5f));
        Value=Vector2.ClampMagnitude(normalized,1);
        float magnitude=Value.magnitude;
        if(magnitude<.12f)Value=Vector2.zero;
        else Value=Value.normalized*((magnitude-.12f)/.88f);
        handle.anchoredPosition=Value*Radius;
    }
    public void ResetInput(){pointer=int.MinValue;Value=Vector2.zero;if(handle)handle.anchoredPosition=Vector2.zero;}
    public void OnPointerUp(PointerEventData e){if(e.pointerId!=pointer)return;ResetInput();}
}
public class VehiclePedalButton:MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IPointerExitHandler{
    public System.Action<bool> onPressed;
    public void OnPointerDown(PointerEventData eventData){if(onPressed!=null)onPressed(true);}
    public void OnPointerUp(PointerEventData eventData){if(onPressed!=null)onPressed(false);}
    public void OnPointerExit(PointerEventData eventData){if(onPressed!=null)onPressed(false);}
}
