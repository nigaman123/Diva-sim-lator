using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;

// Lightweight mobile gameplay layer: shops, NPC dialogue, repeatable jobs and wallet.
public class DivaGameplaySystems : MonoBehaviour
{
    class Person { public Transform root; public string name; public int index; public Vector3 home; public float phase; public Transform[] legs; public Quaternion[] legRest; public Transform leftAntenna,rightAntenna; public DivaHumanoidAnimator animator; public Vector3[] patrolPoints; public int patrolIndex; public float moveSpeed; public bool rival; public int rivalLevel; public bool defeated; public long lastAskedUtcTicks; public DivaRiggedCharacter rigged; public bool knockedDown; public float knockedUntil; public Quaternion uprightRotation; }
    Person[] people;
    System.Collections.Generic.Dictionary<Color,Material> materialCache=new System.Collections.Generic.Dictionary<Color,Material>();
    System.Collections.Generic.Dictionary<string,Material> surfaceMaterialCache=new System.Collections.Generic.Dictionary<string,Material>();
    Transform player;
    DivaWorldBootstrap worldBootstrap;
    Canvas canvas;
    Text walletText, fameText, messageText, inventoryLabel, clockText, areaText, energyText, speedText;
    RectTransform minimapPlayerMarker,minimapDestinationMarker;
    GameObject interactButton;
    Text interactButtonLabel;
    GameObject panel;
    int money = 120, inventory = 0, waterCount = 0, snackCount = 0, bagCount = 0, fame = 0, storyChapter = 0, defeatedRivals = 0, debt = 0, activeJob = -1, jobTarget = -1, activeJobChapter = 0;
    int activeJobKind=0,activeJobReward=150,jobProgress=0,jobRequired=1; GameObject[] jobCleanupItems=new GameObject[4];
    readonly string[] bikeNames={"CG 125","Enduro","Naked","Chopper","Sport"};
    readonly int[] bikePrices={10000,20000,32000,45000,60000};
    readonly string[] paintNames={"Kırmızı","Mavi","Sarı","Yeşil","Siyah","Beyaz"};
    bool[] ownedBikes=new bool[5]; int selectedBikeType=-1,previewBikeType; int bikePaintIndex,bikeUpgradeLevel; 
    int wardrobeCategory,wardrobeIndex,lookTop,lookPants,lookShoes,lookHat,lookGlasses;
    bool[][] wardrobeOwned={new bool[5],new bool[5],new bool[5],new bool[5],new bool[3]};
    readonly string[][] wardrobeNames={
        new[]{"Siyah parlak mont","Kırmızı şişme mont","Mavi spor mont","Kahverengi deri mont","Gri kapüşonlu"},
        new[]{"Siyah bol pantolon","Koyu kot pantolon","Kargo pantolon","Gri eşofman","Kahverengi pantolon"},
        new[]{"Siyah spor ayakkabı","Beyaz sneaker","Kırmızı sneaker","Mavi sneaker","Kahverengi bot"},
        new[]{"Siyah kep","Kırmızı kep","Lacivert kep","Gri bere","Kahverengi şapka"},
        new[]{"Siyah çerçeve gözlük","Mavi spor gözlük","Altın çerçeve gözlük"}
    };
    readonly int[][] wardrobePrices={new[]{0,420,460,520,390},new[]{0,280,360,250,310},new[]{0,300,340,420,380},new[]{0,180,180,220,250},new[]{0,160,190}};
    bool insideShop, insideHome, insideNightHut, initialized,homeOwned,nightHutSealReceived; Vector3 nightHutReturnPosition; bool[] homeFurnitureOwned=new bool[3]; GameObject[] homeFurnitureObjects=new GameObject[3]; int currentShopSide; float currentShopZ; bool currentShopIsVillage; GameObject interiorRoom; Vector3 shopExitPosition,shopInteriorDoor;
    int energy=100,hunger=100,thirst=100; float energyDrainTimer,survivalDrainTimer; float nextHudRefresh; Vector3 homeReturnPosition; float nextNpcBumpCheck;
    GameObject jobMarker, destinationMarker, shopkeeperVisual; Vector3 destinationTarget; bool destinationActive;
    int currentShopIndex=-1, activeJobShopIndex=-1; Transform richUncle; GameObject[] uncleCollectibles=new GameObject[6]; bool uncleMissionActive; int uncleCollected,uncleLastMissionDay; bool motorRacePending,motorRaceActive; int motorRaceCheckpoint; float motorRaceStartedAt; GameObject motorRaceMarker; readonly Vector3[] motorRacePoints={new Vector3(0,.1f,-33),new Vector3(32,.1f,-33),new Vector3(32,.1f,33),new Vector3(-32,.1f,33),new Vector3(-32,.1f,-33),new Vector3(0,.1f,-33)}; int[] shopAffinity=new int[10]; long[] lastShopTalkTicks=new long[10]; bool footstepsEnabled=true,musicEnabled=true; int racePlayerScore=0,raceRound=0; bool raceActionPlaying; GameObject raceStageRoot; Vector3 raceReturnPosition;
    readonly string[] shopNames={"Bakkal","Berber","Çay Ocağı","Kahvehane","Market","Butik","Kuaför","Aksesuarcı","Fırın","Tamirci"};
    readonly string[] shopOwners={"Nermin","Fıstık","Ceviz","Boncuk","Karamel","Dayı Rıza","Usta Cemil","Hakan Abi","Misket","Usta Rıza"};
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { if (FindObjectOfType<DivaGameplaySystems>() == null) new GameObject("Keko Gameplay Systems").AddComponent<DivaGameplaySystems>(); }
    float messageUntil;
    string message = "";
    System.Random rng = new System.Random();
    const int NeighbourCount=12;
    string[] names = { "Muzo", "Keko Can", "Fırat", "Tako", "Şapkalı", "Memo", "Çiko", "Berk", "Rıfkı", "Seko", "Cino", "Tufan", "Kırmızı Efe", "Kırmızı Baran", "Kırmızı Volkan" };
    string[][] lines = {
        new[]{"Bugün mahalle çok hareketli!","Sana küçük bir işim var.","Dükkâna yeni ürünler geldi."},
        new[]{"Kolay gelsin!","Bir konuda yardımına ihtiyacım var.","Bugün işler biraz yoğun."},
        new[]{"Hoş geldin, nasılsın?","Şu paketi ulaştırabilir misin?","İstersen dükkâna da göz at."},
        new[]{"Mahallede herkes birbirini tanır.","Sana güvenebileceğim bir iş var.","Biraz alışveriş yapmak ister misin?"},
        new[]{"Tam zamanında geldin!","Küçük bir teslimat yapabilir misin?","Yardım edersen harçlığını kazanırsın."}
    };
    void Start()
    {
        DivaGraphicsProfile.Apply(PlayerPrefs.GetInt("diva_quality",1),false);
        musicEnabled=PlayerPrefs.GetInt("diva_music_enabled",1)==1;
        if(DivaAudioManager.Instance!=null)DivaAudioManager.Instance.SetMusicEnabled(musicEnabled);
        TryInitialize();
    }
    void TryInitialize() {
        if (initialized) return;
        player = GameObject.Find("Keko character")?.transform;
        if (player == null) return;
        worldBootstrap = FindObjectOfType<DivaWorldBootstrap>();
        var saved = DivaCloudSave.LoadLocal();
        money = Mathf.Max(0,saved.money); inventory = Mathf.Max(0,saved.inventory); waterCount=Mathf.Max(0,saved.waterCount); snackCount=Mathf.Max(0,saved.snackCount); bagCount=Mathf.Max(0,saved.bagCount); fame=Mathf.Max(0,saved.fame); storyChapter=Mathf.Clamp(saved.storyChapter,0,6); defeatedRivals=Mathf.Clamp(saved.defeatedRivals,0,3); debt=Mathf.Clamp(saved.debt,0,1000000);
        homeOwned=PlayerPrefs.GetInt("keko_home_owned",0)==1;nightHutSealReceived=PlayerPrefs.GetInt("keko_night_hut_seal",0)==1;for(int i=0;i<homeFurnitureOwned.Length;i++)homeFurnitureOwned[i]=PlayerPrefs.GetInt("keko_home_furniture_"+i,0)==1;
        energy=Mathf.Clamp(PlayerPrefs.GetInt("diva_energy",100),0,100);hunger=Mathf.Clamp(PlayerPrefs.GetInt("keko_hunger",100),0,100);thirst=Mathf.Clamp(PlayerPrefs.GetInt("keko_thirst",100),0,100);
        if(saved.shopAffinity!=null&&saved.shopAffinity.Length==10)shopAffinity=(int[])saved.shopAffinity.Clone();
        for(int i=0;i<10;i++)long.TryParse(PlayerPrefs.GetString("diva_shop_talk_ticks_"+i,"0"),out lastShopTalkTicks[i]);
        for(int i=0;i<ownedBikes.Length;i++)ownedBikes[i]=PlayerPrefs.GetInt("diva_bike_owned_"+i,0)==1;
        bool hasAnyBike=false;for(int i=0;i<ownedBikes.Length;i++)if(ownedBikes[i])hasAnyBike=true;
        if(!hasAnyBike){ownedBikes[0]=true;PlayerPrefs.SetInt("diva_bike_owned_0",1);PlayerPrefs.SetInt("diva_bike_selected",0);PlayerPrefs.Save();}
        selectedBikeType=PlayerPrefs.GetInt("diva_bike_selected",-1);
        if(selectedBikeType<0||selectedBikeType>=ownedBikes.Length||!ownedBikes[selectedBikeType]){
            selectedBikeType=-1;
            for(int i=0;i<ownedBikes.Length;i++)if(ownedBikes[i]){selectedBikeType=i;break;}
        }
        previewBikeType=selectedBikeType>=0?selectedBikeType:0;
        bikePaintIndex=Mathf.Clamp(PlayerPrefs.GetInt("diva_bike_paint",0),0,5);
        bikeUpgradeLevel=Mathf.Clamp(PlayerPrefs.GetInt("diva_bike_upgrade",0),0,3); 
        int[] lookValues=new int[5];string[] lookKeys={"top","pants","shoes","hat","glasses"};
        for(int c=0;c<5;c++){int count=wardrobeOwned[c].Length;for(int i=0;i<count;i++)wardrobeOwned[c][i]=PlayerPrefs.GetInt("keko_wardrobe_owned_"+c+"_"+i,i==0?1:0)==1;lookValues[c]=Mathf.Clamp(PlayerPrefs.GetInt("keko_look_"+lookKeys[c],0),0,c==4?3:count-1);}
        lookTop=lookValues[0];lookPants=lookValues[1];lookShoes=lookValues[2];lookHat=lookValues[3];lookGlasses=lookValues[4];
        if(worldBootstrap!=null)worldBootstrap.ApplyPlayerLook(lookTop,lookPants,lookShoes,lookHat,lookGlasses);
        if(worldBootstrap!=null)worldBootstrap.ConfigureGarageMotorbike(previewBikeType,bikePaintIndex,bikeUpgradeLevel,selectedBikeType>=0,true);
        footstepsEnabled=PlayerPrefs.GetInt("diva_footsteps_enabled",1)==1;
        musicEnabled=PlayerPrefs.GetInt("diva_music_enabled",1)==1;
        if(worldBootstrap!=null)worldBootstrap.SetFootstepsEnabled(footstepsEnabled);
        if(DivaAudioManager.Instance!=null)DivaAudioManager.Instance.SetMusicEnabled(musicEnabled);
        BuildPeople(); BuildRichUncle();
        uncleMissionActive=PlayerPrefs.GetInt("keko_uncle_active",0)==1;uncleCollected=Mathf.Clamp(PlayerPrefs.GetInt("keko_uncle_collected",0),0,6);uncleLastMissionDay=PlayerPrefs.GetInt("keko_uncle_last_day",0);if(uncleMissionActive)SpawnUncleCollectibles();
        BuildHud(); initialized = true; ShowMainMenu();
        DivaCloudSave.SyncFromCloud(data => {
            if (data == null) return;
            money = Mathf.Max(0,data.money); inventory = Mathf.Max(0,data.inventory); waterCount=Mathf.Max(0,data.waterCount); snackCount=Mathf.Max(0,data.snackCount); bagCount=Mathf.Max(0,data.bagCount); fame=Mathf.Max(0,data.fame); storyChapter=Mathf.Clamp(data.storyChapter,0,6); defeatedRivals=Mathf.Clamp(data.defeatedRivals,0,3); debt=Mathf.Clamp(data.debt,0,1000000);
            if(data.shopAffinity!=null&&data.shopAffinity.Length==10)shopAffinity=(int[])data.shopAffinity.Clone();
            if(people!=null)foreach(var person in people)if(person!=null&&person.rival)person.defeated=person.rivalLevel<=defeatedRivals;
            RefreshHud();
        });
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
    Material Mat(Color c) {
        Material cached;
        if(materialCache.TryGetValue(c,out cached) && cached!=null) return cached;
        var m=new Material(ResolveDivaShader());
        m.color=c;
        materialCache[c]=m;
        return m;
    }
    Material SurfaceMaterial(string partName,Color color)
    {
        string n=partName.ToLowerInvariant();
        DivaSurface surface;
        if(n.Contains("sneaker")||n.Contains("shoe")||n.Contains("boot"))surface=DivaSurface.Leather;
        else if(n.Contains("jacket")||n.Contains("coat")||n.Contains("shirt")||n.Contains("sleeve")||n.Contains("trouser")||n.Contains("pants")||n.Contains("backpack")||n.Contains("scarf")||n.Contains("cap")||n.Contains("hat")||n.Contains("cargo"))surface=DivaSurface.Fabric;
        else return Mat(color);
        string key=ColorUtility.ToHtmlStringRGBA(color)+"_"+(int)surface;
        Material cached;
        if(surfaceMaterialCache.TryGetValue(key,out cached)&&cached!=null)return cached;
        cached=new Material(Mat(color));
        DivaTextureFactory.Apply(cached,surface);
        surfaceMaterialCache[key]=cached;
        return cached;
    }
    GameObject Part(Transform p,string n,PrimitiveType type,Vector3 pos,Vector3 scale,Color color)
    {
        var o=GameObject.CreatePrimitive(type);o.name=n;o.transform.SetParent(p,false);o.transform.localPosition=pos;o.transform.localScale=scale;
        var r=o.GetComponent<Renderer>();if(r)r.sharedMaterial=SurfaceMaterial(n,color);var col=o.GetComponent<Collider>();if(col)Destroy(col);return o;
    }
    Transform Rod(Transform parent,string n,Vector3 a,Vector3 b,float radius,Color color)
    {
        Vector3 delta=b-a;var rod=Part(parent,n,PrimitiveType.Cylinder,(a+b)*.5f,new Vector3(radius,delta.magnitude*.5f,radius),color);
        rod.transform.localRotation=Quaternion.FromToRotation(Vector3.up,delta.normalized);return rod.transform;
    }
    void BuildRichUncle(){
        richUncle=new GameObject("Wealthy elderly uncle").transform;richUncle.position=new Vector3(-8f,.12f,-11f);
        Color skin=new Color(.72f,.5f,.36f),suit=new Color(.22f,.2f,.18f),grey=new Color(.48f,.48f,.45f),gold=new Color(.82f,.62f,.2f);
        Transform torso=new GameObject("Uncle torso").transform;torso.SetParent(richUncle,false);torso.localPosition=new Vector3(0,1.02f,0);
        Part(torso,"Uncle expensive dark coat",PrimitiveType.Capsule,new Vector3(0,.08f,0),new Vector3(.36f,.45f,.24f),suit);
        Part(torso,"Uncle shirt",PrimitiveType.Cube,new Vector3(0,.12f,.12f),new Vector3(.18f,.34f,.035f),new Color(.83f,.8f,.68f));
        Part(torso,"Uncle gold chain",PrimitiveType.Cylinder,new Vector3(0,.36f,.13f),new Vector3(.2f,.025f,.2f),gold);
        Part(torso,"Uncle head",PrimitiveType.Sphere,new Vector3(0,.68f,0),new Vector3(.31f,.36f,.29f),skin);
        Part(torso,"Uncle grey hair",PrimitiveType.Sphere,new Vector3(0,.83f,-.02f),new Vector3(.32f,.14f,.3f),grey);
        Part(torso,"Uncle moustache",PrimitiveType.Cube,new Vector3(0,.59f,.15f),new Vector3(.18f,.045f,.035f),grey);
        for(int side=-1;side<=1;side+=2){Part(torso,"Uncle eye",PrimitiveType.Sphere,new Vector3(side*.075f,.7f,.13f),new Vector3(.03f,.04f,.02f),Color.black);Part(torso,"Uncle shoe",PrimitiveType.Cube,new Vector3(side*.14f,-.7f,.08f),new Vector3(.2f,.12f,.35f),Color.black);}
        Part(richUncle,"Uncle gold walking cane",PrimitiveType.Cylinder,new Vector3(.42f,.55f,.05f),new Vector3(.045f,.55f,.045f),gold);
    }
    void OpenUncleMission(){
        if(uncleMissionActive){OpenPanel("ZENGİN DAYI","Topladığın yedek parça: "+uncleCollected+"/6. Mahalledeki işaretli parçaları bul ve bana getir.");Button(panel.transform,"DEVAM ET",new Vector2(.5f,0),new Vector2(0,92),new Vector2(240,52),ClosePanel);return;}
        int day=worldBootstrap!=null?worldBootstrap.CurrentDay:1;
        int daysLeft=Mathf.Max(0,2-(day-uncleLastMissionDay));
        if(uncleLastMissionDay>0&&daysLeft>0){OpenPanel("ZENGİN DAYI","“İki günde bir yeni iş çıkar. "+daysLeft+" oyun günü sonra tekrar gel.”");return;}
        OpenPanel("ZENGİN DAYI","“Mahallede kaybolmuş yedek parçaları bulup getir. Bulduğun her parça için 50 TL vereceğim.”\n\nToplanacak parça: 6. En fazla ödül: 300 TL.");
        Button(panel.transform,"GÖREVİ KABUL ET",new Vector2(.5f,0),new Vector2(0,92),new Vector2(280,54),StartUncleMission);
    }
    void StartUncleMission(){
        uncleMissionActive=true;uncleCollected=0;uncleLastMissionDay=worldBootstrap!=null?worldBootstrap.CurrentDay:1;
        PlayerPrefs.SetInt("keko_uncle_active",1);PlayerPrefs.SetInt("keko_uncle_collected",0);PlayerPrefs.SetInt("keko_uncle_last_day",uncleLastMissionDay);PlayerPrefs.Save();
        SpawnUncleCollectibles();ClosePanel();Show("Dayının görevi başladı! Haritadaki parlak yedek parçaları topla.");
    }
    void SpawnUncleCollectibles(){
        Vector3[] points={new Vector3(-18,.3f,-20),new Vector3(18,.3f,-20),new Vector3(-18,.3f,20),new Vector3(18,.3f,20),new Vector3(0,.3f,-29),new Vector3(0,.3f,30)};
        for(int i=0;i<uncleCollectibles.Length;i++){
            if(uncleCollectibles[i]!=null)Destroy(uncleCollectibles[i]);uncleCollectibles[i]=null;
            if(i<uncleCollected)continue;
            GameObject item=Part(null,"Lost motorcycle spare part "+(i+1),PrimitiveType.Sphere,points[i],new Vector3(.5f,.35f,.5f),new Color(1f,.68f,.08f));
            item.transform.localScale=new Vector3(.5f,.35f,.5f);uncleCollectibles[i]=item;
        }
    }
    bool TryCollectUncleItem(){
        if(!uncleMissionActive)return false;
        int found=-1;float best=2.1f;
        for(int i=0;i<uncleCollectibles.Length;i++){GameObject item=uncleCollectibles[i];if(item==null)continue;float d=Vector3.Distance(player.position,item.transform.position);if(d<best){best=d;found=i;}}
        if(found<0)return false;
        Destroy(uncleCollectibles[found]);uncleCollectibles[found]=null;uncleCollected++;
        PlayerPrefs.SetInt("keko_uncle_collected",uncleCollected);PlayerPrefs.Save();
        if(uncleCollected>=6){
            uncleMissionActive=false;int reward=uncleCollected*50;money+=reward;fame+=12;
            PlayerPrefs.SetInt("keko_uncle_active",0);SaveProgress();
            OpenPanel("DAYININ GÖREVİ BİTTİ","6 yedek parçanın tamamını getirdin. Kazancın: "+reward+" TL. Yeni iş için iki oyun günü sonra tekrar uğra.");
        }else OpenPanel("PARÇA BULUNDU!","Toplanan: "+uncleCollected+"/6. Dayı her parça için 50 TL ödeyecek.");
        return true;
    }
    void BuildPeople(){
        Vector3[] spots={new Vector3(-14,0,-18),new Vector3(14,0,-4),new Vector3(-14,0,19),new Vector3(14,0,26),new Vector3(0,0,-25),new Vector3(-6,0,-4),new Vector3(6,0,17),new Vector3(0,0,-31),new Vector3(-10,0,29),new Vector3(10,0,-29),new Vector3(-4,0,-28),new Vector3(4,0,29),new Vector3(-8,0,7),new Vector3(9,0,5),new Vector3(0,0,28)};
        Color[] tops={new Color(.94f,.91f,.82f),new Color(.16f,.39f,.68f),new Color(.12f,.48f,.32f),new Color(.72f,.18f,.31f),new Color(.91f,.53f,.12f),new Color(.15f,.58f,.75f),new Color(.43f,.28f,.68f),new Color(.29f,.63f,.47f),new Color(.8f,.24f,.44f),new Color(.22f,.25f,.34f),new Color(.68f,.13f,.12f),new Color(.4f,.64f,.78f),new Color(.62f,.38f,.72f),new Color(.15f,.43f,.34f),new Color(.86f,.39f,.16f)};
        Color[] hairs={new Color(.12f,.07f,.045f),new Color(.24f,.12f,.06f),new Color(.07f,.065f,.06f),new Color(.34f,.12f,.08f),new Color(.18f,.12f,.08f),new Color(.08f,.06f,.05f),new Color(.28f,.16f,.1f),new Color(.12f,.1f,.08f),new Color(.46f,.2f,.08f),new Color(.08f,.07f,.06f),new Color(.22f,.045f,.035f),new Color(.16f,.1f,.08f),new Color(.34f,.16f,.12f),new Color(.1f,.08f,.06f),new Color(.3f,.11f,.06f)};
        Color[] skins={new Color(.82f,.59f,.43f),new Color(.62f,.39f,.27f),new Color(.9f,.69f,.52f),new Color(.72f,.48f,.34f),new Color(.54f,.34f,.25f),new Color(.86f,.62f,.46f),new Color(.66f,.43f,.32f),new Color(.92f,.72f,.56f),new Color(.76f,.49f,.35f),new Color(.58f,.37f,.27f),new Color(.84f,.58f,.42f),new Color(.7f,.45f,.32f),new Color(.9f,.67f,.5f),new Color(.61f,.4f,.29f),new Color(.8f,.54f,.39f)};
        Color trouser=new Color(.09f,.11f,.15f),shoe=new Color(.055f,.05f,.045f),white=new Color(.96f,.94f,.88f),gold=new Color(.83f,.62f,.25f);
        Color[] capColors={new Color(.008f,.008f,.01f),new Color(.07f,.12f,.24f),new Color(.58f,.045f,.055f),new Color(.25f,.25f,.27f),new Color(.39f,.26f,.12f)};
        people=new Person[spots.Length];
        for(int i=0;i<spots.Length;i++){
            bool rival=i>=NeighbourCount;Transform root=new GameObject((rival?"Red crew ":"Black crew ")+names[i]).transform;root.position=rival?new Vector3(-31f,0f,-18f+(i-NeighbourCount)*3.2f):spots[i];
            bool kekoStyle=i<7;
            Color top=rival?new Color(.68f,.035f,.045f):(kekoStyle?new Color(.018f,.02f,.025f):tops[i]),skin=skins[i],hair=hairs[i];
            Color capColor=rival?new Color(.62f,.025f,.035f):capColors[i%capColors.Length];
            Transform torso=new GameObject("NPC torso pivot").transform;torso.SetParent(root,false);torso.localPosition=new Vector3(0,1.02f,0);
            if(kekoStyle){
                Part(torso,"Black sports tracksuit",PrimitiveType.Capsule,new Vector3(0,.08f,0),new Vector3(.32f,.43f,.22f),top);
                for(int stripe=0;stripe<3;stripe++){
                    float x=-.19f+stripe*.025f;
                    Part(torso,"White sports chest stripe",PrimitiveType.Cube,new Vector3(x,.08f,.115f),new Vector3(.012f,.38f,.012f),white);
                    Part(torso,"White sports sleeve stripe",PrimitiveType.Cube,new Vector3(-.27f,-.02f,.075f),new Vector3(.12f,.012f,.012f),white);
                }
                Part(torso,"Sports jacket zipper",PrimitiveType.Cube,new Vector3(0,.1f,.12f),new Vector3(.012f,.4f,.015f),white);
            }else{
                Part(torso,"Tailored jacket",PrimitiveType.Capsule,new Vector3(0,.08f,0),new Vector3(.32f,.43f,.22f),top);
            Part(torso,"Jacket lapel",PrimitiveType.Cube,new Vector3(0,.34f,.105f),new Vector3(.22f,.13f,.035f),white);
            Part(torso,"Jacket buttons",PrimitiveType.Sphere,new Vector3(0,.1f,.116f),new Vector3(.025f,.16f,.018f),gold);
            Part(torso,"Left chest pocket",PrimitiveType.Cube,new Vector3(-.19f,.12f,.11f),new Vector3(.085f,.13f,.025f),trouser);
            Part(torso,"Right chest pocket",PrimitiveType.Cube,new Vector3(.19f,.12f,.11f),new Vector3(.085f,.13f,.025f),trouser);
            Part(torso,"Pocket stitching",PrimitiveType.Cube,new Vector3(-.19f,.19f,.128f),new Vector3(.095f,.018f,.025f),gold);
            Part(torso,"Jacket zipper",PrimitiveType.Cube,new Vector3(0,.11f,.12f),new Vector3(.014f,.42f,.018f),gold);
            Part(torso,"Jacket lower hem",PrimitiveType.Cube,new Vector3(0,-.105f,.015f),new Vector3(.29f,.035f,.22f),gold);
            }
            Part(torso,"Neck",PrimitiveType.Cylinder,new Vector3(0,.43f,0),new Vector3(.085f,.11f,.085f),skin);
            Part(torso,"Human face",PrimitiveType.Sphere,new Vector3(0,.68f,.012f),new Vector3(.285f,.34f,.27f),skin);
            Part(torso,"Close cropped buzz cut",PrimitiveType.Sphere,new Vector3(0,.81f,-.018f),new Vector3(.3f,.13f,.285f),hair);
            Part(torso,"Coloured baseball cap crown",PrimitiveType.Sphere,new Vector3(0,.88f,-.018f),new Vector3(.315f,.17f,.3f),capColor);
            Part(torso,"Coloured cap visor",PrimitiveType.Cylinder,new Vector3(0,.81f,.105f),new Vector3(.22f,.025f,.16f),capColor);
            Part(torso,"Cap front badge",PrimitiveType.Cube,new Vector3(0,.875f,.277f),new Vector3(.075f,.045f,.018f),gold);
            Part(torso,"Hair back",PrimitiveType.Sphere,new Vector3(0,.61f,-.105f),new Vector3(.29f,.28f,.17f),hair);
            for(int side=-1;side<=1;side+=2){Part(torso,"Side hair",PrimitiveType.Sphere,new Vector3(side*.135f,.68f,.025f),new Vector3(.08f,.2f,.13f),hair);Part(torso,"Ear",PrimitiveType.Sphere,new Vector3(side*.145f,.66f,.01f),new Vector3(.055f,.085f,.06f),skin);Part(torso,"Eye",PrimitiveType.Sphere,new Vector3(side*.067f,.69f,.13f),new Vector3(.027f,.037f,.018f),new Color(.025f,.02f,.018f));Part(torso,"Eyebrow",PrimitiveType.Cube,new Vector3(side*.068f,.745f,.13f),new Vector3(.065f,.014f,.018f),hair);}
            Part(torso,"Nose",PrimitiveType.Sphere,new Vector3(0,.625f,.15f),new Vector3(.035f,.055f,.04f),skin);
            if(kekoStyle)Part(torso,"Single cheek mole",PrimitiveType.Sphere,new Vector3(-.105f,.61f,.151f),new Vector3(.024f,.024f,.012f),new Color(.018f,.012f,.01f));
            else Part(torso,"Cheek black spots",PrimitiveType.Sphere,new Vector3(-.105f,.61f,.145f),new Vector3(.04f,.027f,.018f),new Color(.025f,.018f,.015f));
            if(!kekoStyle)Part(torso,"Cheek second spot",PrimitiveType.Sphere,new Vector3(-.065f,.585f,.15f),new Vector3(.018f,.018f,.012f),new Color(.025f,.018f,.015f));
            // Extra face marks make the whole crew read as the same rough, shaved-head keko gang.
            if(!kekoStyle)Part(torso,"Right cheek black spot 1",PrimitiveType.Sphere,new Vector3(.105f,.61f,.145f),new Vector3(.026f,.023f,.016f),new Color(.025f,.018f,.015f));
            if(!kekoStyle)Part(torso,"Right cheek black spot 2",PrimitiveType.Sphere,new Vector3(.145f,.582f,.135f),new Vector3(.018f,.018f,.014f),new Color(.025f,.018f,.015f));
            if(!kekoStyle)Part(torso,"Left cheek black spot 3",PrimitiveType.Sphere,new Vector3(-.145f,.575f,.14f),new Vector3(.018f,.02f,.014f),new Color(.025f,.018f,.015f));
            if(!kekoStyle)Part(torso,"Chin stubble",PrimitiveType.Sphere,new Vector3(.035f,.535f,.135f),new Vector3(.045f,.018f,.012f),new Color(.025f,.018f,.015f));
            Part(torso,"Uneven keko eyebrow left",PrimitiveType.Cube,new Vector3(-.067f,.75f,.14f),new Vector3(.085f,.024f,.025f),hair);
            Part(torso,"Uneven keko eyebrow right",PrimitiveType.Cube,new Vector3(.07f,.745f,.14f),new Vector3(.095f,.03f,.025f),hair);
            Part(torso,"Crooked keko mouth",PrimitiveType.Cube,new Vector3(.018f,.56f,.16f),new Vector3(.085f,.016f,.02f),new Color(.025f,.018f,.015f));
            Transform hips=new GameObject("NPC hips pivot").transform;hips.SetParent(root,false);hips.localPosition=new Vector3(0,.78f,0);
            Part(hips,"Trousers",PrimitiveType.Capsule,new Vector3(0,-.12f,0),new Vector3(.3f,.28f,.2f),trouser);
            Part(hips,"Belt",PrimitiveType.Cube,new Vector3(0,.015f,.005f),new Vector3(.31f,.04f,.205f),gold);
            Part(hips,"Belt buckle",PrimitiveType.Cube,new Vector3(0,.015f,.112f),new Vector3(.065f,.055f,.02f),white);
            Transform la=new GameObject("NPC left arm pivot").transform;la.SetParent(torso,false);la.localPosition=new Vector3(-.22f,.31f,0);
            Transform ra=new GameObject("NPC right arm pivot").transform;ra.SetParent(torso,false);ra.localPosition=new Vector3(.22f,.31f,0);
            foreach(Transform arm in new Transform[]{la,ra}){
                Part(arm,"Sleeve",PrimitiveType.Capsule,new Vector3(0,-.19f,0),new Vector3(.095f,.23f,.1f),top);
                Part(arm,"Sleeve seam",PrimitiveType.Cube,new Vector3(0,-.31f,.075f),new Vector3(.12f,.025f,.025f),kekoStyle?white:gold);
                Part(arm,"Forearm",PrimitiveType.Capsule,new Vector3(0,-.43f,.012f),new Vector3(.075f,.2f,.08f),top);
                if(kekoStyle)for(int stripe=0;stripe<3;stripe++)
                    Part(arm,"Tracksuit sleeve triple stripe",PrimitiveType.Cube,new Vector3(-.065f+stripe*.065f,-.19f,.087f),new Vector3(.018f,.29f,.014f),white);
                Part(arm,"Hand",PrimitiveType.Sphere,new Vector3(0,-.59f,.02f),new Vector3(.075f,.09f,.07f),skin);
                Part(arm,"Cuff",PrimitiveType.Cylinder,new Vector3(0,-.39f,.01f),new Vector3(.078f,.035f,.078f),kekoStyle?white:gold);
            }
            Transform ll=new GameObject("NPC left leg pivot").transform;ll.SetParent(hips,false);ll.localPosition=new Vector3(-.13f,-.02f,0);
            Transform rl=new GameObject("NPC right leg pivot").transform;rl.SetParent(hips,false);rl.localPosition=new Vector3(.13f,-.02f,0);
            foreach(Transform leg in new Transform[]{ll,rl}){
                Part(leg,"Trouser leg",PrimitiveType.Capsule,new Vector3(0,-.22f,0),new Vector3(.12f,.27f,.13f),trouser);
                if(!kekoStyle)Part(leg,"Cargo knee panel",PrimitiveType.Cube,new Vector3(0,-.24f,.12f),new Vector3(.15f,.1f,.025f),top);
                else for(int stripe=0;stripe<3;stripe++)
                    Part(leg,"Tracksuit trouser triple stripe",PrimitiveType.Cube,new Vector3(-.075f+stripe*.075f,-.24f,.112f),new Vector3(.018f,.43f,.014f),white);
                Part(leg,"Lower leg",PrimitiveType.Capsule,new Vector3(0,-.49f,.01f),new Vector3(.09f,.23f,.1f),trouser);
                Part(leg,"Sneaker",PrimitiveType.Capsule,new Vector3(0,-.69f,.07f),new Vector3(.13f,.09f,.2f),shoe);
                Part(leg,"Sneaker sole",PrimitiveType.Cube,new Vector3(0,-.76f,.08f),new Vector3(.25f,.035f,.34f),white);
                for(int lace=0;lace<3;lace++)Part(leg,"Sneaker lace",PrimitiveType.Cube,new Vector3(0,-.665f+lace*.035f,.17f),new Vector3(.095f,.012f,.016f),white);
            }
            if(!kekoStyle){
                Part(root,"Backpack",PrimitiveType.Cube,new Vector3(0,1.15f,-.17f),new Vector3(.34f,.4f,.13f),trouser);
                Part(torso,"Left backpack strap",PrimitiveType.Cube,new Vector3(-.19f,.16f,.125f),new Vector3(.05f,.44f,.025f),trouser);
                Part(torso,"Right backpack strap",PrimitiveType.Cube,new Vector3(.19f,.16f,.125f),new Vector3(.05f,.44f,.025f),trouser);
            }
            if(rival){Part(torso,"Red crew chest stripe",PrimitiveType.Cube,new Vector3(0,.12f,.125f),new Vector3(.38f,.09f,.025f),new Color(.9f,.12f,.12f));}
            else if(!kekoStyle&&i%3==0)Part(torso,"Neighbour scarf",PrimitiveType.Cube,new Vector3(0,.34f,.13f),new Vector3(.27f,.07f,.035f),white);
            else if(!kekoStyle&&i%3==1)Part(torso,"Neighbour badge",PrimitiveType.Sphere,new Vector3(.18f,.17f,.1f),new Vector3(.075f,.075f,.035f),gold);
            else if(!kekoStyle)Part(torso,"Neighbour pocket",PrimitiveType.Cube,new Vector3(-.12f,.04f,.12f),new Vector3(.09f,.1f,.025f),white);
            DivaHumanoidAnimator anim=root.gameObject.AddComponent<DivaHumanoidAnimator>();anim.Configure(torso,hips,la,ra,ll,rl);
            if(kekoStyle){
                Renderer[] npcRenderers=root.GetComponentsInChildren<Renderer>(true);
                for(int rendererIndex=0;rendererIndex<npcRenderers.Length;rendererIndex++)
                    if(npcRenderers[rendererIndex]!=null)npcRenderers[rendererIndex].shadowCastingMode=ShadowCastingMode.Off;
            }
            Vector3[] patrol={spots[i]+new Vector3(2.45f,0,-.25f),spots[i]+new Vector3(2.15f,0,2.25f),spots[i]+new Vector3(-.3f,0,3.15f),spots[i]+new Vector3(-2.45f,0,1.85f),spots[i]+new Vector3(-2.1f,0,-.75f),spots[i]};
            int level=rival?i-(NeighbourCount-1):0;long ticks=0L;long.TryParse(PlayerPrefs.GetString("diva_npc_ask_ticks_"+i,"0"),out ticks);
            people[i]=new Person{root=root,name=names[i],index=i,home=spots[i],phase=i*1.7f,patrolPoints=patrol,patrolIndex=0,moveSpeed=1.05f+(i%4)*.13f,rival=rival,rivalLevel=level,defeated=rival&&level<=defeatedRivals,animator=anim,uprightRotation=root.rotation,lastAskedUtcTicks=ticks};
            // Use imported Low Poly Animated People models when the user has installed the selected pack.
            // Keep the detailed procedural NPC as a safe fallback when no prefab is present.
            KekoHumanModelLibrary.AttachNpc(root,i);
        }
    }
    void BuildHud()
    {
        if(FindObjectOfType<EventSystem>()==null)new GameObject("Keko EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
        var go=new GameObject("Keko Gameplay HUD",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,720);
        walletText=Label(go.transform,"₺ "+money,new Vector2(1,1),new Vector2(-28,-28),new Vector2(240,52),30,TextAnchor.MiddleRight);
        fameText=Label(go.transform,"Şöhret: "+fame,new Vector2(1,1),new Vector2(-28,-78),new Vector2(240,42),22,TextAnchor.MiddleRight);
        areaText=Label(go.transform,"MEYDAN",new Vector2(0,1),new Vector2(28,-94),new Vector2(220,34),18,TextAnchor.MiddleLeft);
        clockText=Label(go.transform,"GÜN 1 • 08:00",new Vector2(0,1),new Vector2(28,-126),new Vector2(230,30),16,TextAnchor.MiddleLeft);
        energyText=Label(go.transform,"ENERJİ: "+energy,new Vector2(0,1),new Vector2(28,-158),new Vector2(230,30),16,TextAnchor.MiddleLeft);
        BuildMinimap(go.transform);
        messageText=Label(go.transform,"",new Vector2(.5f,1),new Vector2(0,-112),new Vector2(850,56),23,TextAnchor.MiddleCenter);
        Button(go.transform,"DEFTER",new Vector2(0,1),new Vector2(28,-28),new Vector2(170,58),OpenNotebook);
        Button(go.transform,"MENÜ",new Vector2(1,1),new Vector2(-145,-132),new Vector2(180,54),OpenMenu);
        speedText=Label(go.transform,"",new Vector2(1,0),new Vector2(-205,295),new Vector2(260,38),20,TextAnchor.MiddleRight);
        Button(go.transform,"YOLDAN GEÇENE PARA SOR",new Vector2(1,0),new Vector2(-205,225),new Vector2(330,62),AskForMoney);
        interactButton=CreateInteractionButton(go.transform);
        Button(go.transform,"HARİTA",new Vector2(1,0),new Vector2(-130,48),new Vector2(210,58),OpenMap);
        panel=new GameObject("Dialog panel");panel.transform.SetParent(go.transform,false);var img=panel.AddComponent<Image>();img.color=new Color(.055f,.06f,.09f,.65f);
        var rt=panel.GetComponent<RectTransform>();rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=Vector2.zero;rt.offsetMax=Vector2.zero;
        panel.SetActive(false);RefreshHud();
    }
    GameObject CreateInteractionButton(Transform parent){
        GameObject g=new GameObject("Yaklaşınca beliren etkileşim",typeof(Image),typeof(Button));
        g.transform.SetParent(parent,false);
        RectTransform r=g.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(1,0);r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(-126,142);r.sizeDelta=new Vector2(196,60);
        Image image=g.GetComponent<Image>();image.color=new Color(.08f,.42f,.68f,.97f);
        Outline outline=g.AddComponent<Outline>();outline.effectColor=new Color(.35f,.82f,1f,.95f);outline.effectDistance=new Vector2(1.5f,-1.5f);
        interactButtonLabel=Label(g.transform,"YAKLAŞ",new Vector2(.5f,.5f),Vector2.zero,new Vector2(184,54),18,TextAnchor.MiddleCenter);
        Button button=g.GetComponent<Button>();button.onClick.AddListener(Interact);
        g.SetActive(false);return g;
    }
    void UpdateInteractionPrompt(){
        if(interactButton==null||player==null)return;
        if(panel!=null&&panel.activeSelf){interactButton.SetActive(false);return;}
        string prompt=null;
        if(insideShop){
            if(Vector3.Distance(player.position,shopInteriorDoor)<2.75f)prompt="DÜKKÂNDAN ÇIK";
            else if(shopkeeperVisual!=null&&Vector3.Distance(player.position,shopkeeperVisual.transform.position)<3.5f)prompt="ESNAFLA KONUŞ";
        }else if(insideNightHut){
            if(worldBootstrap!=null&&Vector3.Distance(player.position,worldBootstrap.NightHutDoorPosition)<3.1f)prompt="KULÜBEDEN ÇIK";
            else if(worldBootstrap!=null&&worldBootstrap.IsNightHutGuestAvailable&&Vector3.Distance(player.position,new Vector3(-55f,.2f,114.75f))<3.8f)prompt="GECE DAYISIYLA KONUŞ";
            else prompt="ŞAMANLARLA KONUŞ";
        }else if(insideHome){
            if(worldBootstrap!=null&&Vector3.Distance(player.position,worldBootstrap.HomeBedPosition)<2.8f)prompt="UYU / DİNLEN";
            else if(worldBootstrap!=null&&Vector3.Distance(player.position,worldBootstrap.HomeDoorPosition)<2.8f)prompt="DIŞARI ÇIK";
        }else if(worldBootstrap!=null&&worldBootstrap.IsRiding)prompt="MOTORDAN İN";
        else if(richUncle!=null&&Vector3.Distance(player.position,richUncle.position)<3.2f)prompt="GÖREV AL";
        else if(worldBootstrap!=null&&worldBootstrap.IsNearPublicBench(player.position))prompt="BANKTA DİNLEN";
        else if(Vector3.Distance(new Vector3(player.position.x,0,player.position.z),new Vector3(0,0,13))<4f)prompt="ÇEŞMEDEN SU İÇ";
        else if(worldBootstrap!=null&&worldBootstrap.IsNearMotorbike(player.position))prompt="MOTORA BİN";
        else if(worldBootstrap!=null&&Vector3.Distance(player.position,worldBootstrap.HomeDoorPosition)<3.6f)prompt=homeOwned?"EVE GİR":"EVİ SATIN AL";
        else if(worldBootstrap!=null&&Vector3.Distance(player.position,worldBootstrap.NightHutDoorPosition)<3.6f)prompt="GİZLİ KULÜBEYE GİR";
        else{
            float best=4.7f;Person nearest=null;
            if(people!=null)foreach(Person person in people){
                if(person==null||person.root==null)continue;
                float d=Vector3.Distance(player.position,person.root.position);
                if(d<best){best=d;nearest=person;}
            }
            if(nearest!=null)prompt="KONUŞ: "+nearest.name;
            else{
                float[] sx={-44f,44f};
                for(int side=0;side<2;side++)for(int index=0;index<5;index++){
                    float z=-26f+index*13f;
                    Vector3 door=new Vector3(sx[side]+(side==0?4.68f:-4.68f),0,z-2.55f);
                    if(Vector3.Distance(player.position,door)<3.6f)prompt="DÜKKÂNA GİR";
                }
                Vector3 villageDoor=new Vector3(-25.44f,0,150.45f);
                if(string.IsNullOrEmpty(prompt)&&Vector3.Distance(player.position,villageDoor)<3.6f)
                    prompt="KÖY KAHVEHANESİNE GİR";
            }
        }
        interactButton.SetActive(!string.IsNullOrEmpty(prompt));
        if(interactButtonLabel!=null&&prompt!=null)interactButtonLabel.text="◆  "+prompt;
    }
    void BuildMinimap(Transform parent){
        const int size=128;
        Texture2D texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
        Color grass=new Color(.17f,.32f,.2f),forest=new Color(.09f,.2f,.13f);
        Color road=new Color(.19f,.21f,.23f),plaza=new Color(.58f,.53f,.44f);
        Color block=new Color(.68f,.65f,.57f),village=new Color(.47f,.39f,.28f);
        for(int y=0;y<size;y++)for(int x=0;x<size;x++){
            Color c=y>78?forest:grass;
            bool roads=Mathf.Abs(x-64)<=2||Mathf.Abs(x-40)<=1||Mathf.Abs(x-88)<=1||
                Mathf.Abs(y-20)<=2||Mathf.Abs(y-38)<=2||Mathf.Abs(y-56)<=2||Mathf.Abs(y-60)<=1;
            if(roads)c=road;
            if(x>43&&x<85&&y>27&&y<69)c=plaza;
            if(y>103&&x>46&&x<82)c=village;
            if(y>28&&y<69&&x>25&&x<103&&((x%13)<6)&&((y%13)<7))c=block;
            if(y>80&&y<100&&x>20&&x<108&&((x/9+y/7)%4==0))c=forest;
            texture.SetPixel(x,y,c);
        }
        // Main roads connect the square, outer residences, forest trail and village.
        for(int x=27;x<102;x++)for(int w=-1;w<=1;w++){
            texture.SetPixel(x,38+w,road);
            texture.SetPixel(x,56+w,road);
        }
        for(int y=38;y<116;y++)for(int w=-1;w<=1;w++)texture.SetPixel(64+w,y,road);
        // Store markers on both sides of the market street.
        for(int side=-1;side<=1;side+=2)for(int i=0;i<5;i++){
            int cx=64+side*34,cy=26+i*8;
            for(int y=-2;y<=2;y++)for(int x=-2;x<=2;x++)
                if(x*x+y*y<=5)texture.SetPixel(Mathf.Clamp(cx+x,0,127),Mathf.Clamp(cy+y,0,127),new Color(.94f,.67f,.28f));
        }
        // The village square and its houses.
        for(int x=48;x<81;x+=7)for(int y=106;y<121;y+=6)
            texture.SetPixel(x,y,new Color(.78f,.65f,.48f));
        // Distinct forest clearing for the hidden hut.
        for(int y=83;y<91;y++)for(int x=20;x<40;x++)texture.SetPixel(x,y,new Color(.33f,.34f,.2f));
        texture.Apply(false,true);
        GameObject map=new GameObject("Right-side top-down neighbourhood map",typeof(Image));
        map.transform.SetParent(parent,false);
        RectTransform mapRect=map.GetComponent<RectTransform>();
        mapRect.anchorMin=mapRect.anchorMax=new Vector2(1,1);mapRect.pivot=new Vector2(.5f,.5f);
        mapRect.anchoredPosition=new Vector2(-110,-205);mapRect.sizeDelta=new Vector2(164,164);
        Image mapImage=map.GetComponent<Image>();
        mapImage.sprite=Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100);
        mapImage.color=Color.white;mapImage.raycastTarget=false;
        Outline outline=map.AddComponent<Outline>();outline.effectColor=new Color(.75f,.7f,.56f,.9f);outline.effectDistance=new Vector2(2,-2);
        Text arrow=Label(map.transform,"▲",new Vector2(.5f,.5f),Vector2.zero,new Vector2(28,28),22,TextAnchor.MiddleCenter);
        arrow.color=new Color(1f,.94f,.62f);minimapPlayerMarker=arrow.rectTransform;
        Text destination=Label(map.transform,"◆",new Vector2(.5f,.5f),Vector2.zero,new Vector2(22,22),20,TextAnchor.MiddleCenter);
        destination.color=new Color(1f,.78f,.16f);minimapDestinationMarker=destination.rectTransform;
        destination.gameObject.SetActive(false);
    }
    void BuildDestinationShortcuts(Transform parent){
        string[] labels={"BAKKAL","BERBER","ÇAY OCAĞI","KAHVEHANE","MARKET","BUTİK","KUAFÖR","AKSESUARCI","FIRIN","TAMİRCİ","KÖY KAHVESİ"};
        for(int i=0;i<labels.Length;i++){
            int index=i;
            Button(parent,labels[i],new Vector2(1,1),new Vector2(-110,-300-i*26),new Vector2(164,23),()=>SetDestinationShortcut(index));
        }
    }
    void SetDestinationShortcut(int index){
        Vector3[] locations={
            new Vector3(-44f,0f,-26f),new Vector3(-44f,0f,-13f),new Vector3(-44f,0f,0f),
            new Vector3(-44f,0f,13f),new Vector3(-44f,0f,26f),new Vector3(44f,0f,-26f),
            new Vector3(44f,0f,-13f),new Vector3(44f,0f,0f),new Vector3(44f,0f,13f),
            new Vector3(44f,0f,26f),new Vector3(-30f,0f,153f)
        };
        string[] labels={"Bakkal","Berber","Çay Ocağı","Kahvehane","Market","Butik","Kuaför","Aksesuarcı","Fırın","Tamirci","Köy kahvehanesi"};
        if(index<0||index>=locations.Length)return;
        SetDestinationTarget(locations[index],labels[index]);
    }
    void SetDestinationTarget(Vector3 target,string label){
        if(insideShop||insideHome||insideNightHut){Show("İç mekândayken haritada hedef seçemezsin.");return;}
        destinationTarget=new Vector3(target.x,0f,target.z);destinationActive=true;
        if(destinationMarker!=null)Destroy(destinationMarker);
        destinationMarker=new GameObject("Player map destination marker");destinationMarker.transform.position=destinationTarget+Vector3.up*.04f;
        GameObject ring=GameObject.CreatePrimitive(PrimitiveType.Cylinder);ring.name="Destination ring";
        ring.transform.SetParent(destinationMarker.transform,false);ring.transform.localPosition=new Vector3(0,.08f,0);
        ring.transform.localScale=new Vector3(.62f,.055f,.62f);ring.GetComponent<Renderer>().sharedMaterial=Mat(new Color(1f,.72f,.08f));
        Destroy(ring.GetComponent<Collider>());
        Show(label+" haritada işaretlendi. Sarı işareti takip et.");
    }
    void UpdateHudLocation(){
        if(player==null)return;
        if(worldBootstrap==null)worldBootstrap=FindObjectOfType<DivaWorldBootstrap>();
        int day=worldBootstrap!=null?worldBootstrap.CurrentDay:1;
        int hour=worldBootstrap!=null?worldBootstrap.CurrentHour:8;
        int minute=worldBootstrap!=null?worldBootstrap.CurrentMinute:0;
        if(clockText)clockText.text="GÜN "+day+" • "+hour.ToString("00")+":"+minute.ToString("00");
        if(areaText){string area=Mathf.Abs(player.position.x)>35f?"ÇARŞI":player.position.z>17f?"MEYDAN":player.position.z< -17f?"MAHALLE":"MEYDAN";areaText.text=area;}
        Vector2 mapPosition=new Vector2(Mathf.Clamp((player.position.x+84f)/168f,0f,1f)-.5f,Mathf.Clamp((player.position.z+84f)/282f,0f,1f)-.5f);
        if(minimapPlayerMarker){
            minimapPlayerMarker.anchoredPosition=new Vector2(mapPosition.x*140f,mapPosition.y*140f);
            minimapPlayerMarker.localRotation=Quaternion.Euler(0,0,-player.eulerAngles.y);
        }
        if(minimapDestinationMarker){
            minimapDestinationMarker.gameObject.SetActive(destinationActive);
            if(destinationActive){
                Vector2 destinationPosition=new Vector2(Mathf.Clamp((destinationTarget.x+84f)/168f,0f,1f)-.5f,Mathf.Clamp((destinationTarget.z+84f)/282f,0f,1f)-.5f);
                minimapDestinationMarker.anchoredPosition=new Vector2(destinationPosition.x*140f,destinationPosition.y*140f);
            }
        }
    }
    void ShowMainMenu(){
        foreach(Transform child in panel.transform)Destroy(child.gameObject);
        Image panelImage=panel.GetComponent<Image>();if(panelImage){if(KekoUiAssetLibrary.PanelSprite!=null){panelImage.sprite=KekoUiAssetLibrary.PanelSprite;panelImage.type=Image.Type.Sliced;}panelImage.color=new Color(.025f,.04f,.055f,.82f);}
        Label(panel.transform,"KEKO SİMÜLATÖR",new Vector2(.25f,.87f),Vector2.zero,new Vector2(560,78),44,TextAnchor.MiddleCenter);
        Label(panel.transform,"MAHALLE SENİN, YOL SENİN",new Vector2(.25f,.79f),Vector2.zero,new Vector2(520,34),18,TextAnchor.MiddleCenter);
        Button(panel.transform,"BAŞLAT",new Vector2(.25f,.60f),Vector2.zero,new Vector2(370,62),StartGameFromMenu);
        Button(panel.transform,"MOTOR AL",new Vector2(.25f,.46f),Vector2.zero,new Vector2(370,56),OpenMotorShop);
        Button(panel.transform,"MOTOR MODİFİYE",new Vector2(.25f,.33f),Vector2.zero,new Vector2(370,56),OpenMotorbikeMods);
        Button(panel.transform,"AYARLAR",new Vector2(.24f,.20f),Vector2.zero,new Vector2(360,58),OpenSettings);
        string garage=selectedBikeType>=0?"Garajındaki motor: "+bikeNames[selectedBikeType]:"Henüz motorun yok. İlk motorunu galeriden al.";
        BuildMenuMapPreview(panel.transform);
        Label(panel.transform,"MAHALLE PLANI  •  ÇEŞME  •  DÜKKÂNLAR  •  ORMAN",new Vector2(.73f,.36f),Vector2.zero,new Vector2(420,34),16,TextAnchor.MiddleCenter);
        Label(panel.transform,garage+"\nCüzdan: "+money+" TL",new Vector2(.73f,.23f),Vector2.zero,new Vector2(420,76),18,TextAnchor.MiddleCenter);
        panel.SetActive(true);SetControlsLocked(true);
        CameraFollow follow=FindObjectOfType<CameraFollow>();if(follow!=null)follow.SetMenuOverview(true);
        if(worldBootstrap==null)worldBootstrap=FindObjectOfType<DivaWorldBootstrap>();
        if(worldBootstrap!=null)worldBootstrap.ConfigureGarageMotorbike(previewBikeType,bikePaintIndex,bikeUpgradeLevel,selectedBikeType>=0,true);
    }
    void BuildMenuMapPreview(Transform parent){
        const int width=160,height=100;
        Texture2D texture=new Texture2D(width,height,TextureFormat.RGBA32,false);
        Color grass=new Color(.18f,.34f,.22f),forest=new Color(.10f,.25f,.16f),road=new Color(.18f,.20f,.22f),plaza=new Color(.62f,.55f,.43f);
        for(int y=0;y<height;y++)for(int x=0;x<width;x++){
            Color c=y>79?forest:grass;
            if(Mathf.Abs(x-36)<3||Mathf.Abs(x-124)<3||Mathf.Abs(y-24)<3||Mathf.Abs(y-61)<3)c=road;
            if(x>47&&x<113&&y>28&&y<58)c=plaza;
            texture.SetPixel(x,y,c);
        }
        for(int x=0;x<width;x+=13)for(int y=83;y<98;y+=9)texture.SetPixel(x,y,new Color(.27f,.42f,.22f));
        for(int side=-1;side<=1;side+=2)for(int i=0;i<5;i++){
            int x=side<0?16:144,y=14+i*11;
            texture.SetPixel(x,y,new Color(.88f,.63f,.28f));
            texture.SetPixel(x+1,y,new Color(.88f,.63f,.28f));
        }
        texture.SetPixel(80,44,new Color(.12f,.62f,.85f));
        texture.SetPixel(80,46,new Color(.12f,.62f,.85f));
        texture.SetPixel(80,67,new Color(.9f,.3f,.55f));
        texture.Apply(false,true);
        GameObject frame=new GameObject("Main menu map preview frame",typeof(Image));frame.transform.SetParent(parent,false);
        RectTransform fr=frame.GetComponent<RectTransform>();fr.anchorMin=fr.anchorMax=new Vector2(.73f,.54f);fr.pivot=new Vector2(.5f,.5f);fr.anchoredPosition=Vector2.zero;fr.sizeDelta=new Vector2(370,220);
        frame.GetComponent<Image>().color=new Color(.035f,.055f,.065f,.95f);
        GameObject map=new GameObject("Main menu neighbourhood map",typeof(Image));map.transform.SetParent(frame.transform,false);
        RectTransform mr=map.GetComponent<RectTransform>();mr.anchorMin=Vector2.zero;mr.anchorMax=Vector2.one;mr.offsetMin=new Vector2(5,5);mr.offsetMax=new Vector2(-5,-5);
        Image image=map.GetComponent<Image>();image.sprite=Sprite.Create(texture,new Rect(0,0,width,height),new Vector2(.5f,.5f),100);image.raycastTarget=false;
    }
    void OpenMenu(){
        if(insideShop||insideHome){Show("Önce bulunduğun yerden çıkmalısın.");return;}
        ShowMainMenu();
    }
    void StartGameFromMenu(){
        CameraFollow follow=FindObjectOfType<CameraFollow>();if(follow!=null)follow.SetMenuOverview(false);
        if(worldBootstrap==null)worldBootstrap=FindObjectOfType<DivaWorldBootstrap>();
        bool hasBike=selectedBikeType>=0&&selectedBikeType<ownedBikes.Length&&ownedBikes[selectedBikeType];
        if(worldBootstrap!=null)worldBootstrap.ConfigureGarageMotorbike(hasBike?selectedBikeType:0,bikePaintIndex,bikeUpgradeLevel,hasBike,false);
        ClosePanel();
        Show("Mahalleye hoş geldin! İş al, para biriktir ve motorunu geliştir.");
    }
    void SaveGarage(){
        for(int i=0;i<ownedBikes.Length;i++)PlayerPrefs.SetInt("diva_bike_owned_"+i,ownedBikes[i]?1:0);
        PlayerPrefs.SetInt("diva_bike_selected",selectedBikeType);
        PlayerPrefs.SetInt("diva_bike_paint",bikePaintIndex);
        PlayerPrefs.SetInt("diva_bike_upgrade",bikeUpgradeLevel);
        PlayerPrefs.Save();
        if(worldBootstrap==null)worldBootstrap=FindObjectOfType<DivaWorldBootstrap>();
        bool selectedOwned=selectedBikeType>=0&&selectedBikeType<ownedBikes.Length&&ownedBikes[selectedBikeType];
        if(worldBootstrap!=null)worldBootstrap.ConfigureGarageMotorbike(previewBikeType,bikePaintIndex,bikeUpgradeLevel,selectedOwned,true);
    }
    void OpenMotorShop(){
        previewBikeType=Mathf.Clamp(previewBikeType,0,4);
        if(worldBootstrap==null)worldBootstrap=FindObjectOfType<DivaWorldBootstrap>();
        bool owned=ownedBikes[previewBikeType];
        if(worldBootstrap!=null)worldBootstrap.ConfigureGarageMotorbike(previewBikeType,bikePaintIndex,bikeUpgradeLevel,owned,true);
        foreach(Transform child in panel.transform)Destroy(child.gameObject);
        Label(panel.transform,"MOTOR GALERİSİ",new Vector2(.5f,1),new Vector2(0,-55),new Vector2(700,60),34,TextAnchor.MiddleCenter);
        Label(panel.transform,bikeNames[previewBikeType]+"\nFiyat: "+bikePrices[previewBikeType]+" TL\n"+(owned?"SATIN ALINDI":"Garajına katmak için satın al."),new Vector2(.5f,.67f),Vector2.zero,new Vector2(620,130),25,TextAnchor.MiddleCenter);
        Button(panel.transform,"ÖNCEKİ",new Vector2(.5f,.49f),new Vector2(-220,0),new Vector2(180,52),()=>ChangePreviewBike(-1));
        Button(panel.transform,"SONRAKİ",new Vector2(.5f,.49f),new Vector2(220,0),new Vector2(180,52),()=>ChangePreviewBike(1));
        Button(panel.transform,owned?"BU MOTORU SEÇ":"SATIN AL - "+bikePrices[previewBikeType]+" TL",new Vector2(.5f,.31f),Vector2.zero,new Vector2(330,58),BuyOrSelectPreviewBike);
        Button(panel.transform,"MODİFİYE",new Vector2(.5f,.17f),Vector2.zero,new Vector2(250,52),OpenMotorbikeMods);
        Button(panel.transform,"ANA MENÜ",new Vector2(.5f,0),new Vector2(0,28),new Vector2(220,50),ShowMainMenu);
        panel.SetActive(true);SetControlsLocked(true);
    }
    void ChangePreviewBike(int direction){
        previewBikeType=(previewBikeType+direction+5)%5;
        bikePaintIndex=Mathf.Clamp(PlayerPrefs.GetInt("diva_bike_paint",0),0,5);
        OpenMotorShop();
    }
    void BuyOrSelectPreviewBike(){
        if(!ownedBikes[previewBikeType]){
            int price=bikePrices[previewBikeType];
            if(money<price){OpenPanel("PARAN YETMİYOR","Bu motor "+price+" TL. Önce esnaftan iş alabilir veya yoldan geçen mahalleliye para sorabilirsin.");Button(panel.transform,"MOTOR GALERİSİNE DÖN",new Vector2(.5f,0),new Vector2(0,90),new Vector2(300,54),OpenMotorShop);return;}
            money-=price;ownedBikes[previewBikeType]=true;
            selectedBikeType=previewBikeType;SaveGarage();SaveProgress();
            OpenMotorShop();Show("Yeni motorun garajına eklendi!");
            return;
        }
        selectedBikeType=previewBikeType;SaveGarage();SaveProgress();OpenMotorShop();Show("Motorun seçildi.");
    }
    void OpenMotorbikeMods(){
        if(selectedBikeType<0||selectedBikeType>=ownedBikes.Length||!ownedBikes[selectedBikeType]){
            OpenMotorShop();Show("Önce galeriden bir motor satın al.");return;
        }
        previewBikeType=selectedBikeType;
        if(worldBootstrap==null)worldBootstrap=FindObjectOfType<DivaWorldBootstrap>();
        if(worldBootstrap!=null)worldBootstrap.ConfigureGarageMotorbike(selectedBikeType,bikePaintIndex,bikeUpgradeLevel,true,true);
        foreach(Transform child in panel.transform)Destroy(child.gameObject);
        int nextCost=350+bikeUpgradeLevel*250;
        Label(panel.transform,"MOTOR MODİFİYESİ",new Vector2(.5f,1),new Vector2(0,-55),new Vector2(700,60),34,TextAnchor.MiddleCenter);
        Label(panel.transform,bikeNames[selectedBikeType]+"\nBoya: "+paintNames[bikePaintIndex]+"\nPerformans seviyesi: "+bikeUpgradeLevel+"/3\nCüzdan: "+money+" TL",new Vector2(.5f,.69f),Vector2.zero,new Vector2(620,140),23,TextAnchor.MiddleCenter);
        Button(panel.transform,"BOYA DEĞİŞTİR - 75 TL",new Vector2(.5f,.48f),Vector2.zero,new Vector2(330,56),ChangeBikePaint);
        Button(panel.transform,bikeUpgradeLevel>=3?"PERFORMANS TAMAM":"MOTORU GELİŞTİR - "+nextCost+" TL",new Vector2(.5f,.34f),Vector2.zero,new Vector2(370,56),UpgradeBike);
        Button(panel.transform,"MOTOR GALERİSİ",new Vector2(.5f,.19f),Vector2.zero,new Vector2(280,52),OpenMotorShop);
        Button(panel.transform,"ANA MENÜ",new Vector2(.5f,0),new Vector2(0,28),new Vector2(220,50),ShowMainMenu);
        panel.SetActive(true);SetControlsLocked(true);
    }
    void ChangeBikePaint(){
        const int cost=75;
        if(money<cost){Show("Boya için 75 TL gerekiyor.");return;}
        money-=cost;bikePaintIndex=(bikePaintIndex+1)%paintNames.Length;SaveGarage();SaveProgress();OpenMotorbikeMods();
    }
    void UpgradeBike(){
        if(bikeUpgradeLevel>=3){Show("Motorun en yüksek seviyede.");return;}
        int cost=350+bikeUpgradeLevel*250;
        if(money<cost){Show("Geliştirme için "+cost+" TL gerekiyor.");return;}
        money-=cost;bikeUpgradeLevel++;SaveGarage();SaveProgress();OpenMotorbikeMods();
    }
    void OpenSettings(){
        foreach(Transform child in panel.transform)Destroy(child.gameObject);
        int quality=Mathf.Clamp(PlayerPrefs.GetInt("diva_quality",1),0,2);
        string qualityName=DivaGraphicsProfile.GetName(quality);
        Label(panel.transform,"AYARLAR",new Vector2(.5f,1),new Vector2(0,-55),new Vector2(560,60),32,TextAnchor.MiddleCenter);
        Label(panel.transform,"Grafik düzeyi: "+qualityName,new Vector2(.5f,.76f),Vector2.zero,new Vector2(600,45),23,TextAnchor.MiddleCenter);
        Button(panel.transform,"DÜŞÜK",new Vector2(.5f,.63f),new Vector2(-185,0),new Vector2(160,54),()=>SetGraphics(0));
        Button(panel.transform,"ORTA",new Vector2(.5f,.63f),Vector2.zero,new Vector2(160,54),()=>SetGraphics(1));
        Button(panel.transform,"YÜKSEK",new Vector2(.5f,.63f),new Vector2(185,0),new Vector2(160,54),()=>SetGraphics(2));
        Button(panel.transform,footstepsEnabled?"YÜRÜME SESİ: AÇIK":"YÜRÜME SESİ: KAPALI",new Vector2(.5f,.43f),Vector2.zero,new Vector2(330,58),ToggleFootsteps);
        Button(panel.transform,musicEnabled?"FON MÜZİĞİ: AÇIK":"FON MÜZİĞİ: KAPALI",new Vector2(.5f,.16f),Vector2.zero,new Vector2(330,48),ToggleMusic);
        CameraFollow cameraMode=FindObjectOfType<CameraFollow>();
        bool firstPerson=cameraMode!=null&&cameraMode.IsFirstPerson;
        Button(panel.transform,firstPerson?"KAMERA: 1. ŞAHIS":"KAMERA: 3. ŞAHIS",new Vector2(.5f,.28f),Vector2.zero,new Vector2(330,58),ToggleCameraMode);
        Button(panel.transform,"ANA MENÜ",new Vector2(.5f,0),new Vector2(0,28),new Vector2(220,54),ShowMainMenu);
        panel.SetActive(true);SetControlsLocked(true);
    }
    void SetGraphics(int level){
        level=Mathf.Clamp(level,0,2);
        DivaGraphicsProfile.Apply(level);
        if(worldBootstrap==null)worldBootstrap=FindObjectOfType<DivaWorldBootstrap>();
        if(worldBootstrap!=null)worldBootstrap.ApplyGraphicsPreset();
        OpenSettings();
    }
    void ToggleCameraMode(){
        CameraFollow follow=FindObjectOfType<CameraFollow>();
        if(follow!=null)follow.SetFirstPerson(!follow.IsFirstPerson);
        OpenSettings();
    }
    void ToggleFootsteps(){
        footstepsEnabled=!footstepsEnabled;PlayerPrefs.SetInt("diva_footsteps_enabled",footstepsEnabled?1:0);PlayerPrefs.Save();
        if(worldBootstrap==null)worldBootstrap=FindObjectOfType<DivaWorldBootstrap>();if(worldBootstrap!=null)worldBootstrap.SetFootstepsEnabled(footstepsEnabled);OpenSettings();
    }
    void ToggleMusic(){
        musicEnabled=!musicEnabled;PlayerPrefs.SetInt("diva_music_enabled",musicEnabled?1:0);PlayerPrefs.Save();
        if(DivaAudioManager.Instance!=null)DivaAudioManager.Instance.SetMusicEnabled(musicEnabled);
        OpenSettings();
    }
    void OpenNeighborhood(){
        OpenPanel("MAHALLE","Küçük meydan, dükkânlar, park, çeşme ve mahalle sakinleri seni bekliyor. Her dükkânda sahibiyle konuşabilir ve iş sorabilirsin.\n\nAçık dükkân sayısı: 10\nFAKİR EV kuzey caddesinde. Yatağa yaklaşarak uyu veya kısa dinlen. Parktaki pembe motosiklete yaklaş ve ETKİLEŞİM düğmesine basarak bin.");
        Button(panel.transform,"MAHALLE HARİTASI",new Vector2(.5f,0),new Vector2(0,98),new Vector2(300,54),OpenMap);
    }
    void OpenNotebook(){
        string job=activeJob>=0?(activeJobKind==1?"Açık iş: "+jobProgress+"/"+jobRequired+" temizlik noktası.":"Açık iş: "+(jobProgress+1)+"/"+jobRequired+" teslimat."):"Açık iş yok.";
        string text="Cüzdan: "+money+" TL\nEnerji: "+energy+"/100\nŞöhret: "+fame+"\nGeçilen rakip: "+defeatedRivals+"/3\nMahalle borcu: "+debt+" TL\n"+job+"\n\nDinlenmek için FAKİR EVİNE git. Esnaf yakınlığı yavaş artar; sohbet ve tamamlanan işler zamanla güven kazandırır.";
        OpenPanel("DEFTERİM",text);
        Button(panel.transform,"300 TL BORÇ AL",new Vector2(.5f,0),new Vector2(-150,98),new Vector2(250,54),BorrowMoney);
        Button(panel.transform,"BORCU ÖDE",new Vector2(.5f,0),new Vector2(150,98),new Vector2(220,54),RepayDebt);
        Button(panel.transform,"MOTOR YARIŞI",new Vector2(.5f,0),new Vector2(305,28),new Vector2(240,50),()=>OpenPanel("MOTOR YARIŞI","Gerçek motosiklet yarışına katılmak için mahallenin sağ tarafındaki TAMİRCİ dükkânına git."));
        Button(panel.transform,"ATIŞTIRMALIK YE",new Vector2(.5f,0),new Vector2(-190,28),new Vector2(220,50),EatSnack);
        Button(panel.transform,"SU İÇ",new Vector2(.5f,0),new Vector2(55,28),new Vector2(160,50),DrinkWater);
    }
    void DrinkWater(){
        if(waterCount<=0){Show("Çantanda su yok. Bakkaldan veya marketten su al.");return;}
        waterCount--;thirst=Mathf.Min(100,thirst+40);SaveNeeds();SaveProgress();Show("Su içtin. Susuzluk: "+thirst+"/100.");
    }
    void EatSnack(){
        if(snackCount<=0){Show("Çantanda atıştırmalık yok. Bakkaldan veya marketten al.");return;}
        snackCount--;hunger=Mathf.Min(100,hunger+35);SaveNeeds();SaveProgress();Show("Atıştırmalık yedin. Açlık: "+hunger+"/100.");
    }
    void DrinkFromFountain(){
        thirst=Mathf.Min(100,thirst+20);SaveNeeds();RefreshHud();OpenPanel("ÇEŞMEDEN SU İÇTİN","Susuzluğun azaldı. Susuzluk: "+thirst+"/100.");
    }
    void SaveNeeds(){PlayerPrefs.SetInt("keko_hunger",hunger);PlayerPrefs.SetInt("keko_thirst",thirst);PlayerPrefs.Save();}
    void BorrowMoney(){
        if(debt>0){OpenPanel("BORCUN VAR","Yeni borç almadan önce mevcut "+debt+" TL borcunu ödemelisin.");return;}
        money+=300;debt=330;SaveProgress();OpenNotebook();Show("300 TL aldın. Geri ödenecek tutar 330 TL.");
    }
    void RepayDebt(){
        if(debt<=0){OpenPanel("BORCUN YOK","Mahalle defterinde ödenecek borcun bulunmuyor.");return;}
        if(money<debt){OpenPanel("PARAN YETMİYOR","Borcu kapatmak için "+debt+" TL gerekiyor. Cüzdanında "+money+" TL var.");return;}
        money-=debt;debt=0;SaveProgress();OpenNotebook();Show("Borç tamamen ödendi!");
    }
    void OpenDivaRace(){
        string body="Mahalle meydanında seninle birlikte toplam 10 yarışmacı sahneye çıkacak. Katılım bedeli 250 TL. Tarz puanın şöhretin ve sahne enerjinle artar. İlk 3 sıraya ödül verilir; birinci 1.000 TL kazanır. Önce esnaftan iş alıp para ve şöhret biriktir!";
        OpenPanel("MAHALLE MOTOR YARIŞI",body);
        Button(panel.transform,"YARIŞMAYA KATIL - 250 TL",new Vector2(.5f,0),new Vector2(0,98),new Vector2(360,58),StartDivaRace);
    }
    void StartDivaRace(){
        const int entryFee=250;
        if(money<entryFee){OpenPanel("ÖNCE PARA BİRİKTİR","Yarışmaya katılmak için 250 TL gerekiyor. Her dükkândan iş isteyebilir, tamamladığında 140–160 TL kazanabilirsin.");return;}
        money-=entryFee;raceRound=0;racePlayerScore=Mathf.Clamp(28+fame/5+rng.Next(0,9),0,65);
        SaveProgress();
        BuildRaceStage();
        OpenRaceRound();
    }
    void BuildRaceStage(){
        if(raceStageRoot!=null)Destroy(raceStageRoot);
        raceReturnPosition=player.position;
        raceStageRoot=new GameObject("Keko style contest stage");
        Vector3 center=player.position+Vector3.forward*2.6f;
        GameObject platform=GameObject.CreatePrimitive(PrimitiveType.Cube);
        platform.name="Pink contest runway";platform.transform.SetParent(raceStageRoot.transform,false);
        platform.transform.position=center+Vector3.down*.23f;platform.transform.localScale=new Vector3(14f,.42f,9f);
        platform.GetComponent<Renderer>().sharedMaterial=Mat(new Color(.48f,.12f,.3f));
        GameObject trim=GameObject.CreatePrimitive(PrimitiveType.Cube);
        trim.name="Gold stage trim";trim.transform.SetParent(raceStageRoot.transform,false);
        trim.transform.position=center+new Vector3(0,.02f,0);trim.transform.localScale=new Vector3(14.2f,.08f,9.2f);
        trim.GetComponent<Renderer>().sharedMaterial=Mat(new Color(.9f,.65f,.17f));
        for(int side=-1;side<=1;side+=2){
            GameObject post=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name="Stage light column";post.transform.SetParent(raceStageRoot.transform,false);
            post.transform.position=center+new Vector3(side*6.1f,2f,2f);post.transform.localScale=new Vector3(.22f,2f,.22f);
            post.GetComponent<Renderer>().sharedMaterial=Mat(new Color(.84f,.78f,.53f));
            GameObject lamp=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lamp.name="Warm stage lamp";lamp.transform.SetParent(raceStageRoot.transform,false);
            lamp.transform.position=center+new Vector3(side*6.1f,4.1f,2f);lamp.transform.localScale=Vector3.one*.55f;
            lamp.GetComponent<Renderer>().sharedMaterial=Mat(new Color(1f,.78f,.3f));
        }
        // Nine original neighbourhood roaches appear beside the player for the ten-person contest.
        for(int i=0;i<9;i++){
            Person source=people[i%people.Length];
            GameObject copy=Instantiate(source.root.gameObject);
            copy.name="Contestant "+(i+1)+" — "+source.name;
            copy.transform.position=center+new Vector3(-5.6f+i*1.4f,.12f,2.45f);
            copy.transform.rotation=Quaternion.Euler(0,180,0);
            copy.transform.SetParent(raceStageRoot.transform,true);
        }
    }
    void OpenRaceRound(){
        OpenPanel("SAHNE TURU "+(raceRound+1)+"/3","Toplam 10 yarışmacı sahnede. Şimdi kendi performans hamleni seç. Doğru sıradaki hamle ekstra jüri puanı kazandırır.\n\nSahne hamleni seç:");
        Button(panel.transform,"POZ VER",new Vector2(.5f,.58f),Vector2.zero,new Vector2(280,54),()=>PerformRaceMove(0));
        Button(panel.transform,"ZARİF DÖNÜŞ",new Vector2(.5f,.43f),Vector2.zero,new Vector2(280,54),()=>PerformRaceMove(1));
        Button(panel.transform,"SEYİRCİYİ SELAMLA",new Vector2(.5f,.28f),Vector2.zero,new Vector2(320,54),()=>PerformRaceMove(2));
    }
    void PerformRaceMove(int move){
        if(move<0||move>2||raceRound>=3||raceActionPlaying)return;
        raceActionPlaying=true;
        int bonus=rng.Next(10,18)+Mathf.Clamp(fame/45,0,5)+(move==raceRound?5:0);
        racePlayerScore=Mathf.Clamp(racePlayerScore+bonus,0,100);
        raceRound++;
        StartCoroutine(PlayRaceAction(move));
    }
    IEnumerator PlayRaceAction(int move){
        if(player==null){raceActionPlaying=false;if(raceRound<3)OpenRaceRound();else FinishDivaRace();yield break;}
        Quaternion originalRotation=player.rotation;Vector3 originalScale=player.localScale;
        float elapsed=0f,duration=.85f;
        while(elapsed<duration){
            elapsed+=Time.unscaledDeltaTime;float t=Mathf.Clamp01(elapsed/duration);
            float pulse=Mathf.Sin(t*Mathf.PI);
            if(move==0)player.localScale=new Vector3(originalScale.x*(1f+.09f*pulse),originalScale.y*(1f+.14f*pulse),originalScale.z*(1f+.09f*pulse));
            else if(move==1)player.rotation=originalRotation*Quaternion.Euler(0,360f*t,0);
            else player.rotation=originalRotation*Quaternion.Euler(0,0,Mathf.Sin(t*Mathf.PI*2f)*13f);
            yield return null;
        }
        player.rotation=originalRotation;player.localScale=originalScale;raceActionPlaying=false;
        if(raceRound<3)OpenRaceRound();else FinishDivaRace();
    }
    void FinishDivaRace(){
        var standings=new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string,int>>();
        standings.Add(new System.Collections.Generic.KeyValuePair<string,int>("SEN - KEKO",racePlayerScore));
        for(int i=0;i<9;i++){
            string contestantName=people!=null&&i<people.Length?people[i].name:"Mahalle Yarışmacısı "+(i+1);
            int score=Mathf.Clamp(43+i*2+rng.Next(0,34),0,100);
            standings.Add(new System.Collections.Generic.KeyValuePair<string,int>(contestantName,score));
        }
        standings.Sort((a,b)=>b.Value.CompareTo(a.Value));
        int rank=10;string board="10 yarışmacı — son sıralama:\n";
        for(int i=0;i<standings.Count;i++){
            board+=(i+1)+". "+standings[i].Key+" — "+standings[i].Value+" puan\n";
            if(standings[i].Key=="SEN - KEKO")rank=i+1;
        }
        if(rank==1){money+=1000;fame+=35;board+="\nBirincilik ödülü: 1.000 TL + 35 şöhret!";}
        else if(rank<=3){money+=250;fame+=12;board+="\nİlk üç ödülü: 250 TL + 12 şöhret."; }
        else board+="\nBu kez dereceye giremedin. İş yapıp şöhretini yükselt, yeniden katılabilirsin.";
        SaveProgress();StartCoroutine(RaceCinematic(board,rank));
    }
    IEnumerator RaceCinematic(string board,int rank){
        CameraFollow follow=FindObjectOfType<CameraFollow>();if(follow!=null)follow.PlayCinematic(4.8f);
        OpenPanel("SAHNE IŞIKLARI YANIYOR!","Sunucu seni ve diğer 9 yarışmacıyı sahneye çağırıyor. Jüri tarzını, enerjini ve özgüvenini değerlendiriyor...");
        yield return new WaitForSecondsRealtime(1.8f);
        OpenPanel(rank==1?"ŞAMPİYON SENSİN!":"YARIŞMA SONUÇLARI",board);
        yield return new WaitForSecondsRealtime(5f);
        if(raceStageRoot!=null){Destroy(raceStageRoot);raceStageRoot=null;}
        if(player!=null)player.position=raceReturnPosition;
    }
    void OpenMap(){
        foreach(Transform child in panel.transform)Destroy(child.gameObject);
        Label(panel.transform,"MAHALLE HARİTASI",new Vector2(.5f,1),new Vector2(0,-38),new Vector2(600,58),31,TextAnchor.MiddleCenter);
        GameObject map=new GameObject("Clickable neighbourhood map",typeof(Image),typeof(DivaMapTap));map.transform.SetParent(panel.transform,false);
        RectTransform mr=map.GetComponent<RectTransform>();mr.anchorMin=mr.anchorMax=new Vector2(.5f,.53f);mr.pivot=new Vector2(.5f,.5f);mr.anchoredPosition=Vector2.zero;mr.sizeDelta=new Vector2(700,390);
        Image baseImage=map.GetComponent<Image>();baseImage.color=new Color(.19f,.34f,.22f,1f);baseImage.raycastTarget=true;
        MapRect(map.transform,new Vector2(.5f,.88f),new Vector2(1f,.24f),new Color(.09f,.23f,.14f));
        for(int row=0;row<3;row++)for(int col=0;col<13;col++){
            float x=.04f+col*.076f+(row%2)*.025f,y=.81f+row*.075f;
            MapRect(map.transform,new Vector2(x,y),new Vector2(.018f,.035f),new Color(.25f,.40f,.20f));
        }
        Color mapRoad=new Color(.17f,.19f,.21f),building=new Color(.78f,.68f,.54f);
        MapRect(map.transform,new Vector2(.5f,.48f),new Vector2(1f,.075f),mapRoad);
        MapRect(map.transform,new Vector2(.5f,.47f),new Vector2(.055f,.72f),mapRoad);
        MapRect(map.transform,new Vector2(.5f,.24f),new Vector2(.84f,.045f),mapRoad);
        MapRect(map.transform,new Vector2(.5f,.68f),new Vector2(.84f,.04f),mapRoad);
        MapRect(map.transform,new Vector2(.16f,.47f),new Vector2(.035f,.62f),mapRoad);
        MapRect(map.transform,new Vector2(.84f,.47f),new Vector2(.035f,.62f),mapRoad);
        for(int side=0;side<2;side++)for(int i=0;i<5;i++){
            float x=side==0?.075f:.925f,y=.18f+i*.115f;
            MapRect(map.transform,new Vector2(x,y),new Vector2(.055f,.075f),new Color(.88f,.62f,.28f));
        }
        for(int row=0;row<2;row++)for(int col=0;col<5;col++){
            float x=.19f+col*.155f,y=row==0?.72f:.29f;
            MapRect(map.transform,new Vector2(x,y),new Vector2(.075f,.065f),building);
        }
        MapRect(map.transform,new Vector2(.5f,.57f),new Vector2(.20f,.17f),new Color(.62f,.55f,.43f));
        MapRect(map.transform,new Vector2(.5f,.57f),new Vector2(.075f,.075f),new Color(.10f,.58f,.82f));
        MapRect(map.transform,new Vector2(.5f,.73f),new Vector2(.075f,.065f),new Color(.88f,.30f,.55f));
        Label(map.transform,"ÇEŞME",new Vector2(.5f,.57f),new Vector2(0,-35),new Vector2(100,24),12,TextAnchor.MiddleCenter);
        Label(map.transform,"FAKİR EV",new Vector2(.5f,.73f),new Vector2(0,-24),new Vector2(100,22),11,TextAnchor.MiddleCenter);
        Label(map.transform,"ORMAN",new Vector2(.5f,.95f),Vector2.zero,new Vector2(120,22),13,TextAnchor.MiddleCenter);
        // Every shop is shown as a named, tappable destination as soon as the map opens.
        string[] placeNames={"BAKKAL","BERBER","ÇAY OCAĞI","KAHVEHANE","MARKET","BUTİK","KUAFÖR","AKSESUARCI","FIRIN","TAMİRCİ"};
        for(int side=0;side<2;side++)for(int i=0;i<5;i++){
            int destinationIndex=side*5+i;
            float worldX=side==0?-44f:44f;
            float worldZ=-26f+i*13f;
            float anchorX=(worldX+84f)/168f;
            float anchorY=(worldZ+84f)/282f;
            Button(map.transform,placeNames[destinationIndex],new Vector2(anchorX,anchorY),Vector2.zero,new Vector2(104,30),()=>SetDestinationShortcut(destinationIndex));
        }
        Button(map.transform,"KÖY KAHVESİ",new Vector2((-30f+84f)/168f,(153f+84f)/282f),Vector2.zero,new Vector2(130,30),()=>SetDestinationShortcut(10));
        map.GetComponent<DivaMapTap>().onPicked=SetDestinationFromMap;
        Label(panel.transform,"Haritada bir noktaya dokunarak hedef koy. Orman dâhil tüm açık alanlar haritaya işlendi.",new Vector2(.5f,0),new Vector2(0,108),new Vector2(850,42),16,TextAnchor.MiddleCenter);
        Button(panel.transform,"HEDEFİ KALDIR",new Vector2(.5f,0),new Vector2(-145,36),new Vector2(250,54),()=>{ClearDestination(true);OpenMap();});
        Button(panel.transform,"KAPAT",new Vector2(.5f,0),new Vector2(145,36),new Vector2(180,54),ClosePanel);
        panel.SetActive(true);SetControlsLocked(true);
    }
    void MapRect(Transform parent,Vector2 anchor,Vector2 size,Color color){
        GameObject g=new GameObject("Map detail",typeof(Image));g.transform.SetParent(parent,false);RectTransform r=g.GetComponent<RectTransform>();
        r.anchorMin=r.anchorMax=anchor;r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=Vector2.zero;r.sizeDelta=new Vector2(700*size.x,400*size.y);
        Image image=g.GetComponent<Image>();image.color=color;image.raycastTarget=false;
    }
    void SetDestinationFromMap(Vector2 uv){
        if(insideShop||insideHome){Show("Binanın içindeyken haritada hedef seçemezsin.");return;}
        SetDestinationTarget(new Vector3(Mathf.Lerp(-84f,84f,uv.x),0f,Mathf.Lerp(-84f,198f,uv.y)),"Harita hedefi");
        GameObject beacon=GameObject.CreatePrimitive(PrimitiveType.Sphere);beacon.name="Destination beacon";beacon.transform.SetParent(destinationMarker.transform,false);beacon.transform.localPosition=new Vector3(0,1.6f,0);beacon.transform.localScale=Vector3.one*.42f;beacon.GetComponent<Renderer>().sharedMaterial=Mat(new Color(1f,.25f,.12f));Destroy(beacon.GetComponent<Collider>());
        Show("HEDEF HARİTADA İŞARETLENDİ! Joystick ile oraya ilerle.");ClosePanel();
    }
    void ClearDestination(bool notify){
        destinationActive=false;if(destinationMarker!=null){Destroy(destinationMarker);destinationMarker=null;}
        if(notify)Show("Harita hedefi kaldırıldı.");
    }
    Text Label(Transform parent,string value,Vector2 anchor,Vector2 pos,Vector2 size,int font,TextAnchor align)
    {
        var g=new GameObject("Text",typeof(Text));g.transform.SetParent(parent,false);var t=g.GetComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("Arial.ttf");t.text=value;t.fontSize=font;t.alignment=align;t.color=Color.white;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;t.resizeTextForBestFit=true;t.resizeTextMinSize=Mathf.Max(14,font-8);t.resizeTextMaxSize=font;
        var r=t.rectTransform;r.anchorMin=r.anchorMax=anchor;r.pivot=anchor;r.anchoredPosition=pos;r.sizeDelta=size;return t;
    }
    static readonly System.Collections.Generic.Dictionary<string,Sprite> kekoButtonIcons=new System.Collections.Generic.Dictionary<string,Sprite>();
    static Sprite GetKekoButtonIcon(string type){
        Sprite cached;if(kekoButtonIcons.TryGetValue(type,out cached)&&cached!=null)return cached;
        const int n=48;Texture2D tex=new Texture2D(n,n,TextureFormat.RGBA32,false,true);tex.name="KEKO UI "+type;
        tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Bilinear;
        Color32 white=new Color32(255,255,255,255);
        if(type=="play"){
            for(int x=13;x<=36;x++){int half=(x-13)/2;for(int y=24-half;y<=24+half;y++)IconPixel(tex,x,y,white);}
        }else if(type=="settings"){
            IconCircle(tex,24,24,17,white,3);IconCircle(tex,24,24,6,white,3);
            for(int i=0;i<8;i++){float a=i*Mathf.PI/4f;IconLine(tex,24+Mathf.Cos(a)*15,24+Mathf.Sin(a)*15,24+Mathf.Cos(a)*21,24+Mathf.Sin(a)*21,white,3);}
        }else if(type=="map"){
            IconLine(tex,5,12,18,7,white,3);IconLine(tex,18,7,31,12,white,3);IconLine(tex,31,12,43,7,white,3);
            IconLine(tex,5,12,5,39,white,3);IconLine(tex,18,7,18,34,white,3);IconLine(tex,31,12,31,39,white,3);IconLine(tex,43,7,43,34,white,3);
            IconLine(tex,5,39,18,34,white,3);IconLine(tex,18,34,31,39,white,3);IconLine(tex,31,39,43,34,white,3);
        }else if(type=="motor"){
            IconCircle(tex,11,14,7,white,3);IconCircle(tex,37,14,7,white,3);
            IconLine(tex,11,14,21,28,white,3);IconLine(tex,21,28,31,14,white,3);IconLine(tex,31,14,37,14,white,3);
            IconLine(tex,21,28,26,14,white,3);IconLine(tex,26,14,36,14,white,3);IconLine(tex,22,29,31,29,white,3);
            IconLine(tex,26,14,22,9,white,3);IconLine(tex,22,9,30,9,white,3);
        }else{
            IconLine(tex,24,5,24,43,white,3);IconLine(tex,5,24,43,24,white,3);
            IconLine(tex,10,10,38,38,white,2);IconLine(tex,38,10,10,38,white,2);
        }
        tex.Apply(false,true);Sprite sprite=Sprite.Create(tex,new Rect(0,0,n,n),new Vector2(.5f,.5f),100f);
        kekoButtonIcons[type]=sprite;return sprite;
    }
    static void IconPixel(Texture2D tex,int x,int y,Color32 color){
        if(x>=0&&y>=0&&x<tex.width&&y<tex.height)tex.SetPixel(x,y,color);
    }
    static void IconLine(Texture2D tex,float x0,float y0,float x1,float y1,Color32 color,int thickness){
        int ax=Mathf.RoundToInt(x0),ay=Mathf.RoundToInt(y0),bx=Mathf.RoundToInt(x1),by=Mathf.RoundToInt(y1);
        int dx=Mathf.Abs(bx-ax),sx=ax<bx?1:-1,dy=-Mathf.Abs(by-ay),sy=ay<by?1:-1,err=dx+dy;
        while(true){for(int ox=-thickness/2;ox<=thickness/2;ox++)for(int oy=-thickness/2;oy<=thickness/2;oy++)IconPixel(tex,ax+ox,ay+oy,color);
            if(ax==bx&&ay==by)break;int e2=2*err;if(e2>=dy){err+=dy;ax+=sx;}if(e2<=dx){err+=dx;ay+=sy;}}
    }
    static void IconCircle(Texture2D tex,int cx,int cy,int radius,Color32 color,int thickness){
        int steps=radius*8;for(int i=0;i<steps;i++){float a=i*Mathf.PI*2f/steps;int x=Mathf.RoundToInt(cx+Mathf.Cos(a)*radius),y=Mathf.RoundToInt(cy+Mathf.Sin(a)*radius);
            for(int ox=-thickness/2;ox<=thickness/2;ox++)for(int oy=-thickness/2;oy<=thickness/2;oy++)IconPixel(tex,x+ox,y+oy,color);}
    }
    void Button(Transform parent,string caption,Vector2 anchor,Vector2 pos,Vector2 size,UnityEngine.Events.UnityAction action)
    {
        var g=new GameObject(caption,typeof(Image),typeof(Button));g.transform.SetParent(parent,false);
        Image buttonImage=g.GetComponent<Image>();
        Color fill=new Color(.105f,.16f,.22f,.97f),edge=new Color(.28f,.72f,.92f,.95f);
        string key=caption.ToUpperInvariant();
        if(key.Contains("BAŞLAT")||key.Contains("SATIN AL")||key.Contains("KABUL")){fill=new Color(.08f,.38f,.27f,.98f);edge=new Color(.35f,.9f,.55f,.95f);}
        else if(key.Contains("HARİTA")||key.Contains("DEFTER")||key.Contains("AYAR")){fill=new Color(.10f,.28f,.43f,.98f);edge=new Color(.35f,.72f,1f,.95f);}
        else if(key.Contains("KAPAT")||key.Contains("ÇIK")||key.Contains("İPTAL")){fill=new Color(.32f,.12f,.15f,.98f);edge=new Color(1f,.42f,.42f,.95f);}
        else if(key.Contains("İŞ")||key.Contains("GÖREV")||key.Contains("MOTOR")){fill=new Color(.38f,.25f,.09f,.98f);edge=new Color(1f,.72f,.25f,.95f);}
        Sprite kenneyButton=KekoUiAssetLibrary.ButtonSprite;
        if(kenneyButton!=null){buttonImage.sprite=kenneyButton;buttonImage.type=Image.Type.Sliced;}
        buttonImage.color=fill;
        Outline buttonOutline=g.AddComponent<Outline>();buttonOutline.effectColor=edge;buttonOutline.effectDistance=new Vector2(2f,-2f);
        var r=g.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=anchor;r.pivot=anchor;r.anchoredPosition=pos;r.sizeDelta=size;
        var b=g.GetComponent<Button>();b.onClick.AddListener(action);
        string iconType=key.Contains("BAŞLAT")?"play":key.Contains("AYAR")?"settings":key.Contains("HARİTA")?"map":key.Contains("MOTOR")?"motor":"general";
        GameObject iconObject=new GameObject("Original menu icon "+iconType,typeof(Image));iconObject.transform.SetParent(g.transform,false);
        RectTransform iconRect=iconObject.GetComponent<RectTransform>();iconRect.anchorMin=iconRect.anchorMax=new Vector2(0f,.5f);iconRect.pivot=new Vector2(.5f,.5f);iconRect.anchoredPosition=new Vector2(34f,0f);iconRect.sizeDelta=new Vector2(30f,30f);
        Image iconImage=iconObject.GetComponent<Image>();iconImage.sprite=GetKekoButtonIcon(iconType);iconImage.preserveAspect=true;iconImage.raycastTarget=false;
        Label(g.transform,caption,new Vector2(.5f,.5f),new Vector2(18f,0f),new Vector2(size.x-48f,size.y),23,TextAnchor.MiddleCenter);
    }
    void Show(string s){message=s;messageUntil=Time.time+4f;if(messageText)messageText.text=s;}
    void SetControlsLocked(bool locked)
    {
        if(worldBootstrap==null)worldBootstrap=FindObjectOfType<DivaWorldBootstrap>();
        if(worldBootstrap!=null){
            worldBootstrap.SetMovementEnabled(!locked);
            worldBootstrap.SetVehiclePedalsVisible(!locked && worldBootstrap.IsRiding);
        }
    }
    void ClosePanel()
    {
        if(panel!=null)panel.SetActive(false);
        SetControlsLocked(false);
    }
    void OpenPanel(string title,string body)
    {
        foreach(Transform child in panel.transform)Destroy(child.gameObject);
        Label(panel.transform,title,new Vector2(.5f,1),new Vector2(0,-42),new Vector2(680,60),29,TextAnchor.MiddleCenter);
        Label(panel.transform,body,new Vector2(.5f,.58f),new Vector2(0,-5),new Vector2(680,300),19,TextAnchor.MiddleCenter);
        Button(panel.transform,"KAPAT",new Vector2(.5f,0),new Vector2(0,28),new Vector2(180,56),ClosePanel);
        panel.SetActive(true);
        SetControlsLocked(true);
    }
    void RefreshHud()
    {
        if(walletText)walletText.text="₺ "+money;
        if(fameText)fameText.text="Şöhret: "+fame;
        if(inventoryLabel)inventoryLabel.text=InventorySummary();
        if(energyText)energyText.text="ENERJİ: "+energy+"  AÇLIK: "+hunger+"  SUSUZLUK: "+thirst;
        if(worldBootstrap==null)worldBootstrap=FindObjectOfType<DivaWorldBootstrap>();
        if(speedText)speedText.text=worldBootstrap!=null&&worldBootstrap.IsRiding?"HIZ: "+Mathf.RoundToInt(worldBootstrap.CurrentSpeedKmh)+" KM/SA":"";
        UpdateHudLocation();
    }
    void SaveProgress(){DivaCloudSave.Save(money,inventory,fame,storyChapter,defeatedRivals,waterCount,snackCount,bagCount,shopAffinity,debt);RefreshHud();if(inventoryLabel)inventoryLabel.text=InventorySummary();}
    void Interact()
    {
        if(player==null)return;
        if(insideNightHut){
            if(worldBootstrap!=null&&Vector3.Distance(player.position,worldBootstrap.NightHutDoorPosition)<3.1f){ExitNightHut();return;}
            if(worldBootstrap!=null&&worldBootstrap.IsNightHutGuestAvailable&&Vector3.Distance(player.position,new Vector3(-55f,.2f,114.75f))<3.8f){OpenNightHutVisitor();return;}
            OpenPanel("ORMAN ŞAMANLARI","“Ormanın sessizliğini dinle. Bu gece burası eskisinden daha kalabalık.”");
            return;
        }
        if(insideHome){
            if(worldBootstrap!=null&&Vector3.Distance(player.position,worldBootstrap.HomeBedPosition)<2.8f){OpenSleepMenu();return;}
            if(worldBootstrap!=null&&Vector3.Distance(player.position,worldBootstrap.HomeDoorPosition)<2.8f){ExitHome();return;}
            Show("Yatağa yaklaşarak uyuyabilir, kapıya yaklaşarak dışarı çıkabilirsin.");return;
        }
        if(insideShop){
            if(Vector3.Distance(player.position,shopInteriorDoor)<2.8f){ExitShop();return;}
            if(shopkeeperVisual!=null&&Vector3.Distance(player.position,shopkeeperVisual.transform.position)<3.6f){OpenShop();return;}
            Show("Dışarı çıkmak için kapıya, sohbet etmek için esnafa yaklaş.");
            return;
        }
        if(worldBootstrap==null)worldBootstrap=FindObjectOfType<DivaWorldBootstrap>();
        if(worldBootstrap!=null&&worldBootstrap.IsRiding){worldBootstrap.DismountMotorbike(player);Show("Motordan indin. Yeniden binmek için motosiklete yaklaş.");return;}
        if(richUncle!=null&&Vector3.Distance(player.position,richUncle.position)<3.2f){OpenUncleMission();return;}
        if(worldBootstrap!=null&&worldBootstrap.IsNearPublicBench(player.position)){OpenBenchSleepMenu();return;}
        if(Vector3.Distance(new Vector3(player.position.x,0,player.position.z),new Vector3(0,0,13))<4f){DrinkFromFountain();return;}
        if(activeJob<0&&worldBootstrap!=null&&worldBootstrap.IsNearMotorbike(player.position)){
            if(worldBootstrap.MountMotorbike(player)){Show("MOTOSİKLETE BİNDİN! Joystick ile sür, ETKİLEŞİM ile in.");return;}
        }
        if(worldBootstrap!=null&&Vector3.Distance(player.position,worldBootstrap.HomeDoorPosition)<3.6f){if(homeOwned)EnterHome();else OpenHomePurchaseMenu();return;}
        if(worldBootstrap!=null&&Vector3.Distance(player.position,worldBootstrap.NightHutDoorPosition)<3.6f){EnterNightHut();return;}
        if(activeJob>=0){
            if(activeJobKind==1){TryCleanJob();return;}
            if(jobTarget>=0&&people!=null&&jobTarget<people.Length&&people[jobTarget]!=null&&Vector3.Distance(player.position,people[jobTarget].root.position)<3.8f){
                jobProgress++;
                if(jobProgress>=jobRequired){CompleteActiveJob();return;}
                int previous=jobTarget;do{jobTarget=rng.Next(0,NeighbourCount);}while(jobTarget==previous);
                if(jobMarker!=null)jobMarker.transform.position=people[jobTarget].root.position+Vector3.up*2.2f;
                OpenPanel("TESLİMAT TAMAM!","Bir teslimatı daha tamamlamalısın. İlerleme: "+jobProgress+"/"+jobRequired+". Yeni hedef: "+people[jobTarget].name+".");
                return;
            }
            Show(activeJobKind==1?"Temizlenecek bir noktaya yaklaş ve ETKİLEŞİM'e bas.":"Sıradaki teslimat hedefinin üzerindeki sarı işareti takip et.");
            return;
        }
        float best=4.7f;Person nearest=null;
        foreach(var p in people){if(p==null||p.root==null)continue;float d=Vector3.Distance(player.position,p.root.position);if(d<best){best=d;nearest=p;}}
        if(nearest!=null){Talk(nearest);return;}
        int shop=-1;float[] sx={-44,44};
        for(int side=0;side<2;side++)for(int index=0;index<5;index++){
            float shopZ=-26+index*13;
            Vector3 door=new Vector3(sx[side]+(side==0?4.68f:-4.68f),0,shopZ-2.55f);
            if(Vector3.Distance(player.position,door)<3.6f){
                shop=side*5+index;currentShopIndex=shop;currentShopSide=side==0?-1:1;currentShopZ=shopZ;
                shopExitPosition=new Vector3(door.x-currentShopSide*1.5f,.12f,door.z);
            }
        }
        if(shop>=0){currentShopIsVillage=false;EnterShop();return;}
        Vector3 villageDoor=new Vector3(-25.44f,0,150.45f);
        if(Vector3.Distance(player.position,villageDoor)<3.6f){
            currentShopIndex=3;currentShopSide=-1;currentShopZ=153f;currentShopIsVillage=true;
            shopExitPosition=new Vector3(-23.94f,.12f,150.45f);
            EnterShop();return;
        }
        Show("Bir mahalleliye veya dükkân kapısına yaklaş.");
    }
    void EnterNightHut(){
        if(worldBootstrap==null)worldBootstrap=FindObjectOfType<DivaWorldBootstrap>();
        if(worldBootstrap==null)return;
        insideNightHut=true;nightHutReturnPosition=player.position;
        player.position=new Vector3(-55f,.12f,111.2f);player.rotation=Quaternion.LookRotation(Vector3.forward);
        CameraFollow follow=FindObjectOfType<CameraFollow>();if(follow!=null)follow.SetIndoor(true);
        worldBootstrap.SetMovementEnabled(true);
        Show("GİZLİ KULÜBEYE GİRDİN. Şamanlar ve köpek burada. Dayı yalnızca 23:00'ten sonra geliyor.");
    }
    void ExitNightHut(){
        insideNightHut=false;
        if(player!=null)player.position=nightHutReturnPosition;
        CameraFollow follow=FindObjectOfType<CameraFollow>();if(follow!=null)follow.SetIndoor(false);
        Show("Ormandaki kulübeden çıktın.");
    }
    void OpenNightHutVisitor(){
        if(nightHutSealReceived){
            OpenPanel("GECE DAYISI","“Mührü zaten sana verdim. Onu görev defterinde sakla.”");
            return;
        }
        OpenPanel("GECE DAYISI","“Gece yolunu bulabildiğine göre sana güvenebilirim. Bu gizemli mühür, köydeki eski görevin kapısını açacak.”");
        Button(panel.transform,"GİZEMLİ MÜHRÜ AL",new Vector2(.5f,0),new Vector2(0,92),new Vector2(300,54),CollectNightHutSeal);
    }
    void CollectNightHutSeal(){
        nightHutSealReceived=true;PlayerPrefs.SetInt("keko_night_hut_seal",1);PlayerPrefs.Save();
        fame+=5;SaveProgress();OpenPanel("GÖREV EŞYASI ALINDI","GİZEMLİ MÜHÜR çantana eklendi. +5 şöhret kazandın.");
    }
    void OpenHomePurchaseMenu(){
        const int price=2500;OpenPanel("FAKİR EV SATIŞI","Bu küçük evi satın alıp kendi evin yapabilirsin. Fiyat: "+price+" TL. Satın aldıktan sonra yatağı kullanabilir ve evi döşeyebilirsin.");
        Button(panel.transform,"FAKİR EVİ SATIN AL - 2500 TL",new Vector2(.5f,0),new Vector2(0,92),new Vector2(390,56),BuyHome);
    }
    void BuyHome(){const int price=2500;if(homeOwned){EnterHome();return;}if(money<price){Show("Ev için 2500 TL gerekiyor. Önce iş yapıp para biriktir.");return;}money-=price;homeOwned=true;PlayerPrefs.SetInt("keko_home_owned",1);PlayerPrefs.Save();SaveProgress();ClosePanel();EnterHome();}
    void EnterHome(){
        if(worldBootstrap==null)worldBootstrap=FindObjectOfType<DivaWorldBootstrap>();
        if(worldBootstrap==null){Show("Ev sistemi yüklenemedi. Oyunu yeniden açmayı dene.");return;}
        homeReturnPosition=worldBootstrap.HomeDoorPosition+new Vector3(0,0,-2.1f);
        insideHome=true;player.position=worldBootstrap.HomeCenter+new Vector3(0,.12f,0);player.rotation=Quaternion.Euler(0,180,0);
        CameraFollow follow=FindObjectOfType<CameraFollow>();if(follow!=null)follow.SetIndoor(true);
        worldBootstrap.SetMovementEnabled(true);
        for(int i=0;i<homeFurnitureOwned.Length;i++)if(homeFurnitureOwned[i])BuildHomeFurniture(i);
        Show("EVİNE HOŞ GELDİN! Yatağa yaklaş ve ETKİLEŞİM düğmesine bas.");
    }
    void ExitHome(){
        insideHome=false;
        if(player!=null&&worldBootstrap!=null)player.position=homeReturnPosition;
        CameraFollow follow=FindObjectOfType<CameraFollow>();if(follow!=null)follow.SetIndoor(false);
        OpenPanel("MAHALLEYE DÖNDÜN","Evin artık dinlenmek için hazır. İstediğin zaman tekrar gelebilirsin.");
    }
    void OpenSleepMenu(){
        OpenPanel("EVDE DİNLEN","Enerjin: "+energy+"/100\n\nTam uyku 8 saat geçirir ve enerjini tamamen doldurur. Kısa dinlenme 2 saat geçirir ve 35 enerji kazandırır.");
        Button(panel.transform,"8 SAAT UYU",new Vector2(.5f,0),new Vector2(-155,98),new Vector2(260,54),()=>StartSleep(8f,100));
        Button(panel.transform,"2 SAAT DİNLEN",new Vector2(.5f,0),new Vector2(155,98),new Vector2(260,54),()=>StartSleep(2f,Mathf.Min(100,energy+35)));
        Button(panel.transform,"EVİ DÖŞE",new Vector2(.5f,0),new Vector2(180,28),new Vector2(200,50),OpenFurnitureMenu);
    }
    void OpenBenchSleepMenu(){
        OpenPanel("ÇEŞME YANI BANK","Bankta kısa süre dinlenebilir veya geceyi geçirebilirsin.\nEnerjin: "+energy+"/100");
        Button(panel.transform,"2 SAAT DİNLEN",new Vector2(.5f,0),new Vector2(-145,98),new Vector2(250,54),()=>StartBenchSleep(2f,Mathf.Min(100,energy+35)));
        Button(panel.transform,"8 SAAT UYU",new Vector2(.5f,0),new Vector2(145,98),new Vector2(250,54),()=>StartBenchSleep(8f,100));
    }
    IEnumerator BenchSleepRoutine(float hours,int targetEnergy){
        SetControlsLocked(true);OpenPanel("BANKTA DİNLENİYORSUN","Çeşmenin sesi eşliğinde dinleniyorsun...");yield return new WaitForSecondsRealtime(1.1f);
        if(worldBootstrap!=null)worldBootstrap.AdvanceWorldTimeHours(hours);
        energy=Mathf.Clamp(targetEnergy,0,100);energyDrainTimer=0f;PlayerPrefs.SetInt("diva_energy",energy);PlayerPrefs.Save();RefreshHud();
        OpenPanel("DİNLENME TAMAM","Saat "+worldBootstrap.CurrentHour.ToString("00")+":"+worldBootstrap.CurrentMinute.ToString("00")+". Enerjin: "+energy+"/100.");
    }
    void StartBenchSleep(float hours,int targetEnergy){if(worldBootstrap==null||!worldBootstrap.IsNearPublicBench(player.position)){Show("Uyumak için çeşmenin yanındaki banka yaklaş.");return;}StartCoroutine(BenchSleepRoutine(hours,targetEnergy));}
    void OpenFurnitureMenu(){
        string[] names={"Köşe koltuk","Televizyon","Renkli halı"};int[] prices={450,700,250};
        OpenPanel("FAKİR EVİ DÖŞE","Evin için mobilya satın al. Aldığın eşyalar evinde kalır.");
        for(int i=0;i<3;i++){int item=i;Button(panel.transform,names[i]+" - "+prices[i]+" TL",new Vector2(.5f,1),new Vector2(0,-115-i*68),new Vector2(340,54),()=>BuyHomeFurniture(item,prices[item]));}
        Button(panel.transform,"GERİ",new Vector2(.5f,0),new Vector2(0,28),new Vector2(180,50),OpenSleepMenu);
    }
    void BuyHomeFurniture(int index,int price){
        if(index<0||index>=3)return;if(homeFurnitureOwned[index]){Show("Bu eşya zaten evinde var.");return;}if(money<price){Show("Bu eşya için "+price+" TL gerekiyor.");return;}
        money-=price;homeFurnitureOwned[index]=true;PlayerPrefs.SetInt("keko_home_furniture_"+index,1);PlayerPrefs.Save();BuildHomeFurniture(index);SaveProgress();OpenFurnitureMenu();
    }
    void BuildHomeFurniture(int index){
        if(worldBootstrap==null)worldBootstrap=FindObjectOfType<DivaWorldBootstrap>();if(worldBootstrap==null)return;
        if(homeFurnitureObjects[index]!=null)Destroy(homeFurnitureObjects[index]);GameObject root=new GameObject("Purchased home furniture "+index);homeFurnitureObjects[index]=root;Vector3 c=worldBootstrap.HomeCenter;
        if(index==0){Part(root.transform,"Living room sofa base",PrimitiveType.Cube,new Vector3(-3f,.55f,-2.7f),new Vector3(3.2f,.55f,1.2f),new Color(.2f,.25f,.32f));Part(root.transform,"Sofa backrest",PrimitiveType.Cube,new Vector3(-3f,1.05f,-3.15f),new Vector3(3.2f,.85f,.28f),new Color(.16f,.2f,.28f));}
        else if(index==1){Part(root.transform,"TV cabinet",PrimitiveType.Cube,new Vector3(3.8f,.55f,3.7f),new Vector3(2.4f,.65f,.55f),new Color(.2f,.12f,.08f));Part(root.transform,"Television screen",PrimitiveType.Cube,new Vector3(3.8f,1.65f,3.85f),new Vector3(2.1f,1.45f,.14f),new Color(.015f,.025f,.035f));}
        else Part(root.transform,"Patterned living room rug",PrimitiveType.Cube,new Vector3(0,.14f,-2.5f),new Vector3(5.2f,.06f,3.2f),new Color(.55f,.12f,.18f));
        root.transform.position=c;
    }
    void StartSleep(float hours,int targetEnergy){
        if(!insideHome||worldBootstrap==null){Show("Uyumak için kendi evindeki yatağa git.");return;}
        StartCoroutine(SleepRoutine(hours,targetEnergy));
    }
    IEnumerator SleepRoutine(float hours,int targetEnergy){
        SetControlsLocked(true);
        OpenPanel("İYİ GECELER","Biraz dinleniyorsun...");
        yield return new WaitForSecondsRealtime(1.25f);
        worldBootstrap.AdvanceWorldTimeHours(hours);
        energy=Mathf.Clamp(targetEnergy,0,100);energyDrainTimer=0f;
        PlayerPrefs.SetInt("diva_energy",energy);PlayerPrefs.Save();
        RefreshHud();
        OpenPanel("GÜNAYDIN!","Dinlenmen tamamlandı. Saat "+worldBootstrap.CurrentHour.ToString("00")+":"+worldBootstrap.CurrentMinute.ToString("00")+", Gün "+worldBootstrap.CurrentDay+".\nEnerjin: "+energy+"/100.");
    }
    void TryCleanJob(){
        int found=-1;float best=1.15f;
        for(int i=0;i<jobCleanupItems.Length;i++){
            GameObject item=jobCleanupItems[i];if(item==null)continue;
            float d=Vector3.Distance(player.position,item.transform.position);
            if(d<best){best=d;found=i;}
        }
        if(found<0){Show("Temizlenecek kâğıda yaklaş ve ETKİLEŞİM'e bas.");return;}
        Destroy(jobCleanupItems[found]);jobCleanupItems[found]=null;jobProgress++;
        if(jobProgress>=jobRequired){CompleteActiveJob();return;}
        OpenPanel("TEMİZLİK İLERLİYOR","Bir dağınıklığı temizledin. "+jobProgress+"/"+jobRequired+" nokta tamamlandı. Kalanları bul ve temizle.");
    }
    void CompleteActiveJob(){
        int reward=Mathf.Clamp(activeJobReward,140,160),chapter=activeJobChapter,shopIndex=activeJobShopIndex;
        bool storyJob=shopIndex<0;
        money+=reward;fame+=8+chapter*3+Mathf.Min(8,jobRequired*2);
        if(!storyJob&&shopIndex>=0&&DivaAudioManager.Instance!=null)DivaAudioManager.Instance.PlayCoinReward();
        if(!storyJob&&shopIndex>=0&&shopIndex<shopAffinity.Length)
            shopAffinity[shopIndex]=Mathf.Clamp(shopAffinity[shopIndex]+1,0,100);
        if(storyJob&&storyChapter<3)storyChapter++;
        for(int i=0;i<jobCleanupItems.Length;i++){if(jobCleanupItems[i]!=null)Destroy(jobCleanupItems[i]);jobCleanupItems[i]=null;}
        if(jobMarker!=null){Destroy(jobMarker);jobMarker=null;}
        activeJob=-1;activeJobKind=0;activeJobShopIndex=-1;jobTarget=-1;jobProgress=0;jobRequired=1;
        SaveProgress();
        string next=storyChapter<3?"Bir sonraki hikâye görevi açıldı. HİKÂYE düğmesinden yeni bölümü okuyabilirsin.":"Mahallede adın duyulmaya başladı! Tamirhanedeki motor yarışlarına katılabilirsin.";
        OpenPanel("GÖREV TAMAMLANDI!","İşi başarıyla bitirdin ve "+reward+" TL kazandın. Şöhretin arttı!"+(storyJob?"\n\n"+next:"\n\nEsnafın sana biraz daha güveniyor. Yakınlık yavaş yavaş artıyor."));
    }
    void Talk(Person p)
    {
        if(p.rival){TalkToRival(p);return;}
        int line=rng.Next(lines[Mathf.Min(p.index,lines.Length-1)].Length);
        string body=lines[Mathf.Min(p.index,lines.Length-1)][line];
        if(activeJob>=0)body+="\n\nÖnce açık görevi tamamla.";
        else if(storyChapter<3)body+="\n\nMahallede tanınmak istiyorsan günlük teslimat görevlerini tamamla. Ödül her seferinde 140–160 TL aralığındadır.";
        else body+="\n\nMahallede küçük işler bitmez. İstersen tekrar görev alıp 140–160 TL kazanabilirsin.";
        OpenPanel(p.name,body);
        if(activeJob<0)Button(panel.transform,"GÖREVİ KABUL ET",new Vector2(.5f,0),new Vector2(0,98),new Vector2(300,56),()=>GiveJob(p));
    }
    void GiveJob(Person giver)
    {
        if(activeJob>=0)return;
        activeJob=1;activeJobKind=0;activeJobChapter=storyChapter;activeJobShopIndex=-1;
        jobProgress=0;jobRequired=1;activeJobReward=rng.Next(140,161);
        int offset=1+rng.Next(0,NeighbourCount-1);jobTarget=(giver.index+offset)%NeighbourCount;
        string[] jobNames={"İlk Teslimat","Mahalle İşi","Tamirhane Hazırlığı"};
        string task=storyChapter==0?"yedek parça paketini":storyChapter==1?"market kolilerini":storyChapter==2?"tamirhane siparişini":"mahalle paketini";
        OpenPanel("YENİ GÖREV: "+jobNames[Mathf.Min(storyChapter,2)],people[jobTarget].name+" adlı mahalleliye "+task+" götür. Ona yaklaş ve ETKİLEŞİM düğmesine bas.\n\nÖdül: "+activeJobReward+" TL + şöhret.");
        if(jobMarker!=null)Destroy(jobMarker);
        jobMarker=GameObject.CreatePrimitive(PrimitiveType.Sphere);jobMarker.name="Job destination";jobMarker.transform.position=people[jobTarget].root.position+Vector3.up*2.2f;jobMarker.transform.localScale=Vector3.one*.48f;jobMarker.GetComponent<Renderer>().sharedMaterial=Mat(Color.yellow);Destroy(jobMarker.GetComponent<Collider>());
    }
    void AskForMoney()
    {
        if(insideShop||insideHome){Show("Önce bulunduğun binadan çık.");return;}
        float best=5.2f;Person nearest=null;
        if(people!=null)foreach(var p in people){
            if(p==null||p.root==null||p.rival||p.knockedDown)continue;
            float d=Vector3.Distance(player.position,p.root.position);
            if(d<best){best=d;nearest=p;}
        }
        if(nearest==null){Show("Yoldan geçen bir mahalleliye yaklaş; sonra tekrar para iste.");return;}
        long now=DateTime.UtcNow.Ticks;
        long cooldown=TimeSpan.FromMinutes(1).Ticks;
        if(nearest.lastAskedUtcTicks>0&&now-nearest.lastAskedUtcTicks<cooldown){
            double left=TimeSpan.FromTicks(cooldown-(now-nearest.lastAskedUtcTicks)).TotalSeconds;
            OpenPanel(nearest.name,"“Az önce para istedin. Biraz bekleyelim.”\nTekrar sormak için yaklaşık "+Math.Ceiling(left)+" saniye bekle.");
            return;
        }
        nearest.lastAskedUtcTicks=now;
        PlayerPrefs.SetString("diva_npc_ask_ticks_"+nearest.index,now.ToString());
        PlayerPrefs.Save();
        if(rng.NextDouble()<.55){
            int tip=(new int[]{25,50,75})[rng.Next(0,3)];
            money+=tip;SaveProgress();
            OpenPanel(nearest.name,"“Bugün şanslısın, al bakalım!” dedi ve sana "+tip+" TL verdi.\n\nMahallede herkesin verecek parası olmayabilir.");
        }else{
            OpenPanel(nearest.name,"“Kusura bakma, bugün bende de para yok.” dedi. Başka bir mahalleliye sorabilirsin.");
        }
    }
    void OpenStory()
    {
        OpenPanel("MAHALLE DEFTERİ","Mahallede kendi adını duyur. Siyah tayfanla takıl, kırmızı ekibin sokağını keşfet, esnaftan iş al ve motorunu geliştir. Şehirdeki ilerlemen ve kazandığın para kaydedilir.");
    }
    void TalkToRival(Person p)
    {
        if(p.defeated){OpenPanel(p.name,"Bu sahne kapışmasını zaten kazandın. Mahallede senin adın konuşuluyor!");return;}
        if(storyChapter<3){OpenPanel(p.name,"Önce mahallenin üç hazırlık görevini tamamla. Sonra mahalle kapışmasına katılabilirsin.");return;}
        if(p.rivalLevel>defeatedRivals+1){OpenPanel(p.name,"Sıram henüz gelmedi. Önce senden önceki mahalle rakibini geç.");return;}
        OpenPanel(p.name,"“Bu mahallenin en iddialı kekosu benim!” diye meydan okudu. Mahalle kapışmasında kendini göster; kaybedersen para kaybetmezsin, yeniden deneyebilirsin.");
        Button(panel.transform,"MAHALLE KAPIŞMASI!",new Vector2(.5f,0),new Vector2(0,98),new Vector2(260,56),()=>StartShowdown(p));
    }
    void StartShowdown(Person p)
    {
        int playerScore=fame+rng.Next(0,21);
        int rivalScore=40+p.rivalLevel*15+rng.Next(0,21);
        if(playerScore>=rivalScore){
            p.defeated=true;defeatedRivals=Mathf.Max(defeatedRivals,p.rivalLevel);fame+=25;money+=150;storyChapter=3+defeatedRivals;SaveProgress();
            OpenPanel("SAHNE KAPANIŞI: SEN KAZANDIN!","Jüri tarzını, enerjini ve mahalleye kattığın neşeyi çok beğendi. "+p.name+" seni tebrik etti. Bir rakip daha geride kaldı!\n\n150 TL ödül ve 25 şöhret kazandın. Sıradaki rakip seni bekliyor.");
        }else{
            OpenPanel("BU KEZ O KAZANDI","Rakibin bugün biraz daha yüksek puan aldı. Hiç para kaybetmedin. Birkaç görev yapıp şöhretini artır, sonra yeniden dene.");
        }
    }
    void EnterShop()
    {
        insideShop=true;
        if(DivaAudioManager.Instance!=null)DivaAudioManager.Instance.PlayShopBell();
        if(interiorRoom!=null)Destroy(interiorRoom);
        if(shopkeeperVisual!=null)Destroy(shopkeeperVisual);
        interiorRoom=new GameObject(currentShopIsVillage?"Köy kahvehanesi iç mekânı":"Dükkân iç mekânı");
        Vector3 center=currentShopIsVillage?new Vector3(-30f,0,153f):new Vector3(currentShopSide*48f,0,currentShopZ);
        shopInteriorDoor=center+new Vector3(-currentShopSide*3.2f,.12f,-2.55f);
        RoomBlock(center+Vector3.down*.12f,new Vector3(8,.24f,8),new Color(.56f,.43f,.32f));
        RoomBlock(center+new Vector3(0,1.6f,4f),new Vector3(8,3.2f,.2f),new Color(.82f,.76f,.67f));
        RoomBlock(center+new Vector3(currentShopSide*4f,1.6f,0),new Vector3(.2f,3.2f,8),new Color(.82f,.76f,.67f));
        RoomBlock(center+new Vector3(-currentShopSide*4f,1.6f,0),new Vector3(.2f,3.2f,8),new Color(.82f,.76f,.67f));
        RoomBlock(center+new Vector3(0,1.6f,-4f),new Vector3(8,3.2f,.2f),new Color(.82f,.76f,.67f));
        var backdrop=GameObject.CreatePrimitive(PrimitiveType.Quad);
        backdrop.name="Street view through shop window";backdrop.transform.SetParent(interiorRoom.transform);
        backdrop.transform.position=center+new Vector3(0,1.65f,3.86f);backdrop.transform.rotation=Quaternion.Euler(0,180,0);backdrop.transform.localScale=new Vector3(7.5f,2.8f,1);
        Destroy(backdrop.GetComponent<Collider>());
        var mat=new Material(ResolveDivaShader());
        if(mat.HasProperty("_MainTex"))mat.mainTexture=MakeOutdoorIllustration();
        backdrop.GetComponent<Renderer>().sharedMaterial=mat;
        player.position=center+new Vector3(0,.12f,-.85f);
        player.rotation=Quaternion.LookRotation(Vector3.forward);
        BuildShopInteriorProps(center,currentShopIndex);
        BuildShopkeeper(center+new Vector3(0,.12f,2.1f),currentShopIndex);
        if(worldBootstrap==null)worldBootstrap=FindObjectOfType<DivaWorldBootstrap>();
        if(worldBootstrap!=null)worldBootstrap.SetMovementEnabled(true);
        CameraFollow cameraFollow=FindObjectOfType<CameraFollow>();if(cameraFollow!=null)cameraFollow.SetIndoor(true);
        if(panel!=null)panel.SetActive(false);
        SetControlsLocked(false);
        Show(currentShopIsVillage?"Köy kahvehanesine girdin. Esnafın yanına veya çıkış kapısına yaklaş.":"Dükkâna girdin. Esnafın yanına veya çıkış kapısına yaklaş.");
    }
    void RoomBlock(Vector3 position,Vector3 scale,Color color)
    {
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.transform.SetParent(interiorRoom.transform);
        o.transform.position=position;o.transform.localScale=scale;o.GetComponent<Renderer>().sharedMaterial=Mat(color);
    }
    Texture2D MakeOutdoorIllustration()
    {
        const int w=256,h=128;var t=new Texture2D(w,h,TextureFormat.RGBA32,false);
        Color sky=new Color(.48f,.72f,.86f),road=new Color(.24f,.26f,.28f);
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            Color color=y>58?new Color(.32f,.48f,.29f):sky;
            if(y>24&&y<65&&x>18&&x<88)color=new Color(.72f,.53f,.4f);
            if(y>35&&y<75&&x>166&&x<238)color=new Color(.8f,.68f,.52f);
            if(y<28)color=road;
            if(y>28&&y<34)color=new Color(.58f,.57f,.48f);
            if(y>78&&x>110&&x<145)color=new Color(.17f,.4f,.18f);
            t.SetPixel(x,y,color);
        }
        t.Apply(false,true);return t;
    }
    void ShopProp(Vector3 position,Vector3 scale,Color color,string objectName){
        GameObject prop=GameObject.CreatePrimitive(PrimitiveType.Cube);
        prop.name=objectName;prop.transform.SetParent(interiorRoom.transform);
        prop.transform.position=position;prop.transform.localScale=scale;
        prop.GetComponent<Renderer>().sharedMaterial=Mat(color);
        Destroy(prop.GetComponent<Collider>());
    }
    void BuildShopInteriorProps(Vector3 center,int index){
        Color woodColor=new Color(.34f,.19f,.1f),accent=ShopAccent(index),cream=new Color(.91f,.82f,.65f);
        if(index==0||index==4){
            for(int row=0;row<2;row++)for(int shelf=0;shelf<3;shelf++){
                ShopProp(center+new Vector3(-2.8f+shelf*2.4f,1.05f+row*1.05f,1.8f),new Vector3(1.9f,.16f,.65f),woodColor,"Grocery shelf");
                for(int pack=0;pack<3;pack++)ShopProp(center+new Vector3(-3.35f+shelf*2.4f+pack*.52f,1.38f+row*1.05f,1.8f),new Vector3(.32f,.48f,.42f),accent,"Grocery product pack");
            }
            if(index==0){
                ShopProp(center+new Vector3(0,.55f,-2.35f),new Vector3(2.8f,1.05f,.85f),woodColor,"Bakkal wooden produce stand");
                for(int fruit=0;fruit<5;fruit++)ShopProp(center+new Vector3(-.95f+fruit*.48f,1.18f,-2.35f),new Vector3(.28f,.24f,.28f),fruit%2==0?new Color(.82f,.22f,.12f):new Color(.9f,.68f,.12f),"Fresh produce");
            }else{
                ShopProp(center+new Vector3(0,.55f,-2.35f),new Vector3(2.8f,1.05f,.85f),woodColor,"Market checkout counter");
                ShopProp(center+new Vector3(-2.6f,.45f,-2.1f),new Vector3(1.1f,.8f,.8f),accent,"Market basket stack");
            }
        }else if(index==1||index==6){
            ShopProp(center+new Vector3(0,.65f,.6f),new Vector3(1.25f,1.2f,1.1f),accent,"Barber chair");
            ShopProp(center+new Vector3(0,1.45f,1.15f),new Vector3(1.6f,1.1f,.12f),new Color(.16f,.2f,.23f),"Barber mirror");
            ShopProp(center+new Vector3(-2.3f,1.1f,2.2f),new Vector3(1.4f,.14f,.6f),woodColor,"Tool counter");
        }else if(index==2||index==3){
            for(int side=-1;side<=1;side+=2){
                ShopProp(center+new Vector3(side*1.8f,.55f,.4f),new Vector3(1.35f,.15f,1.1f),woodColor,"Cafe table");
                for(int leg=-1;leg<=1;leg+=2)ShopProp(center+new Vector3(side*1.8f+leg*.48f,.27f,.4f),new Vector3(.1f,.55f,.1f),woodColor,"Cafe table leg");
                ShopProp(center+new Vector3(side*1.8f,.95f,.4f),new Vector3(.22f,.22f,.22f),accent,"Tea cup");
            }
            ShopProp(center+new Vector3(0,.85f,2.8f),new Vector3(3.2f,1.3f,.65f),accent,"Tea counter");
        }else if(index==5){
            for(int rack=0;rack<3;rack++){
                ShopProp(center+new Vector3(-2.5f+rack*2.5f,.75f,1.8f),new Vector3(.12f,1.5f,.12f),woodColor,"Clothing rack pole");
                for(int hanger=0;hanger<3;hanger++)ShopProp(center+new Vector3(-2.5f+rack*2.5f,.9f+hanger*.38f,1.8f),new Vector3(.65f,.26f,.16f),hanger%2==0?accent:cream,"Clothing display");
            }
        }else if(index==7){
            for(int side=-1;side<=1;side++)ShopProp(center+new Vector3(side*2.35f,1f,1.9f),new Vector3(.9f,1.5f,.35f),woodColor,"Accessory stand");
            for(int i=0;i<6;i++)ShopProp(center+new Vector3(-2.5f+(i%3)*2.5f,1.85f+(i/3)*.15f,1.62f),new Vector3(.28f,.25f,.12f),accent,"Accessory display");
        }else if(index==8){
            ShopProp(center+new Vector3(-2.35f,1f,2f),new Vector3(1.45f,1.7f,.65f),woodColor,"Bakery oven");
            for(int tray=0;tray<3;tray++)ShopProp(center+new Vector3(.5f+tray*1.15f,.75f,1.9f),new Vector3(.9f,.12f,.65f),accent,"Bread tray");
            for(int loaf=0;loaf<3;loaf++)ShopProp(center+new Vector3(.25f+loaf*.48f,.92f,1.9f),new Vector3(.3f,.18f,.38f),cream,"Bread loaf");
        }else if(index==9){
            ShopProp(center+new Vector3(-2.2f,.55f,1.8f),new Vector3(2.3f,1.05f,.85f),woodColor,"Mechanic workbench");
            ShopProp(center+new Vector3(1.9f,1.15f,2.1f),new Vector3(1.1f,2.2f,.45f),new Color(.24f,.27f,.29f),"Tool board");
            for(int tool=0;tool<5;tool++)ShopProp(center+new Vector3(1.35f+tool*.28f,1.45f,1.82f),new Vector3(.09f,.65f,.08f),accent,"Hanging mechanic tool");
            ShopProp(center+new Vector3(0,.32f,-2.2f),new Vector3(2.7f,.55f,1.2f),new Color(.16f,.18f,.2f),"Motorcycle service platform");
        }
    }
    Color ShopAccent(int index){
        Color[] palette={new Color(.78f,.24f,.12f),new Color(.18f,.48f,.65f),new Color(.8f,.56f,.18f),new Color(.35f,.48f,.37f),new Color(.7f,.22f,.32f),new Color(.46f,.26f,.65f),new Color(.18f,.57f,.5f),new Color(.85f,.46f,.18f),new Color(.75f,.3f,.12f),new Color(.28f,.38f,.62f)};
        return palette[Mathf.Clamp(index,0,9)];
    }
    void BuildShopkeeper(Vector3 position,int index){
        if(shopkeeperVisual!=null)Destroy(shopkeeperVisual);
        shopkeeperVisual=new GameObject("Shopkeeper "+shopOwners[Mathf.Clamp(index,0,9)]);
        shopkeeperVisual.transform.position=position;shopkeeperVisual.transform.rotation=Quaternion.Euler(0,180,0);
        Transform root=shopkeeperVisual.transform;Color skin=new Color(.78f,.53f,.38f),hair=new Color(.14f,.075f,.045f),shirt=new Color(.18f+.1f*(index%4),.32f+.1f*(index%3),.52f),apron=new Color(.76f,.68f,.5f),gold=new Color(1f,.72f,.12f);
        Transform torso=new GameObject("Shopkeeper torso pivot").transform;torso.SetParent(root,false);torso.localPosition=new Vector3(0,1.02f,0);
        Part(torso,"Shopkeeper chest",PrimitiveType.Capsule,new Vector3(0,.08f,0),new Vector3(.33f,.43f,.23f),shirt);
        Part(torso,"Shopkeeper apron",PrimitiveType.Cube,new Vector3(0,.05f,.125f),new Vector3(.3f,.38f,.035f),apron);
        Part(torso,"Shopkeeper apron badge",PrimitiveType.Sphere,new Vector3(0,.2f,.15f),new Vector3(.09f,.09f,.025f),gold);
        Part(torso,"Shopkeeper neck",PrimitiveType.Cylinder,new Vector3(0,.43f,0),new Vector3(.085f,.11f,.085f),skin);
        Transform head=Part(torso,"Shopkeeper head",PrimitiveType.Sphere,new Vector3(0,.68f,.01f),new Vector3(.29f,.34f,.27f),skin).transform;
        Part(torso,"Shopkeeper hair",PrimitiveType.Sphere,new Vector3(0,.82f,-.02f),new Vector3(.31f,.19f,.29f),hair);
        Part(torso,"Shopkeeper hair back",PrimitiveType.Sphere,new Vector3(0,.62f,-.11f),new Vector3(.28f,.27f,.17f),hair);
        for(int side=-1;side<=1;side+=2){Part(torso,"Shopkeeper ear",PrimitiveType.Sphere,new Vector3(side*.15f,.66f,0),new Vector3(.055f,.08f,.06f),skin);Part(torso,"Shopkeeper eye",PrimitiveType.Sphere,new Vector3(side*.07f,.69f,.13f),new Vector3(.027f,.037f,.02f),Color.black);}
        Part(torso,"Shopkeeper nose",PrimitiveType.Sphere,new Vector3(0,.62f,.15f),new Vector3(.035f,.05f,.04f),skin);
        Part(torso,"Shopkeeper reading glasses",PrimitiveType.Cube,new Vector3(0,.7f,.145f),new Vector3(.28f,.035f,.025f),gold);
        if(index==0||index==4||index==8){Part(torso,"Shopkeeper work cap",PrimitiveType.Cylinder,new Vector3(0,.91f,0),new Vector3(.33f,.09f,.32f),ShopAccent(index));Part(torso,"Shopkeeper cap button",PrimitiveType.Sphere,new Vector3(0,1.02f,0),new Vector3(.07f,.06f,.07f),gold);}
        else if(index==1||index==6){Part(torso,"Shopkeeper headband",PrimitiveType.Cube,new Vector3(0,.83f,.02f),new Vector3(.45f,.07f,.12f),ShopAccent(index));}
        else if(index==5||index==7){Part(torso,"Shopkeeper jewel crown",PrimitiveType.Cylinder,new Vector3(0,.91f,0),new Vector3(.25f,.07f,.25f),gold);}
        Transform hips=new GameObject("Shopkeeper hips").transform;hips.SetParent(root,false);hips.localPosition=new Vector3(0,.78f,0);
        Part(hips,"Shopkeeper trousers",PrimitiveType.Capsule,new Vector3(0,-.12f,0),new Vector3(.3f,.28f,.2f),new Color(.1f,.11f,.14f));
        Transform la=new GameObject("Shopkeeper left arm").transform;la.SetParent(torso,false);la.localPosition=new Vector3(-.22f,.31f,0);
        Transform ra=new GameObject("Shopkeeper right arm").transform;ra.SetParent(torso,false);ra.localPosition=new Vector3(.22f,.31f,0);
        foreach(Transform arm in new Transform[]{la,ra}){Part(arm,"Shopkeeper sleeve",PrimitiveType.Capsule,new Vector3(0,-.2f,0),new Vector3(.095f,.24f,.1f),shirt);Part(arm,"Shopkeeper forearm",PrimitiveType.Capsule,new Vector3(0,-.45f,.01f),new Vector3(.075f,.2f,.08f),shirt);Part(arm,"Shopkeeper hand",PrimitiveType.Sphere,new Vector3(0,-.6f,.02f),new Vector3(.075f,.09f,.07f),skin);}
        Transform ll=new GameObject("Shopkeeper left leg").transform;ll.SetParent(hips,false);ll.localPosition=new Vector3(-.13f,-.02f,0);
        Transform rl=new GameObject("Shopkeeper right leg").transform;rl.SetParent(hips,false);rl.localPosition=new Vector3(.13f,-.02f,0);
        foreach(Transform leg in new Transform[]{ll,rl}){Part(leg,"Shopkeeper trouser leg",PrimitiveType.Capsule,new Vector3(0,-.22f,0),new Vector3(.12f,.27f,.13f),new Color(.1f,.11f,.14f));Part(leg,"Shopkeeper shoe",PrimitiveType.Capsule,new Vector3(0,-.68f,.07f),new Vector3(.13f,.1f,.2f),new Color(.05f,.05f,.05f));}
        DivaHumanoidAnimator anim=shopkeeperVisual.AddComponent<DivaHumanoidAnimator>();anim.Configure(torso,hips,la,ra,ll,rl);
        anim.SetMotion(false,false,false);
    }
    void TalkToShopkeeper(){
        int index=Mathf.Clamp(currentShopIndex,0,9);
        long now=DateTime.UtcNow.Ticks;
        long cooldownTicks=TimeSpan.FromMinutes(10).Ticks;
        bool firstConversation=lastShopTalkTicks[index]<=0;
        if(!firstConversation&&now-lastShopTalkTicks[index]<cooldownTicks){
            double remainingMinutes=TimeSpan.FromTicks(cooldownTicks-(now-lastShopTalkTicks[index])).TotalMinutes;
            OpenPanel(shopOwners[index],"“Biraz işime bakayım, sonra tekrar sohbet ederiz.”\n\nYakınlık: "+shopAffinity[index]+"/100\nBir sonraki yakınlık artışı için yaklaşık "+Math.Ceiling(remainingMinutes)+" dakika beklemelisin.");
            AddMechanicRacePrompt(index);
            return;
        }
        lastShopTalkTicks[index]=now;
        PlayerPrefs.SetString("diva_shop_talk_ticks_"+index,now.ToString());PlayerPrefs.Save();
        if(!firstConversation){shopAffinity[index]=Mathf.Clamp(shopAffinity[index]+1,0,100);SaveProgress();}
        string[] dialogue={
            "“Hoş geldin! Rafları yeni dizdim, mahallede herkes birbirine destek olmalı.”",
            "“Saç kesimi de emek ister! Bugün dükkân sakin.”",
            "“Bir çay içip soluklan. Mahallede güzel işler yapmak isteyenleri severim.”",
            "“Akşam sohbeti güzel olur. Komşuları tanımak önemli.”",
            "“Yeni ürünler geldi. Dükkâna uğramana sevindim.”",
            "“Sahneye çıkmadan önce tarzını bulmalısın. Yardım gerekirse buradayım.”",
            "“Zarafet küçük ayrıntılarda saklı. Seninle tanışmak güzel.”",
            "“Aksesuar seçmek sabır ister. Güzel seçimler yapıyorsun.”",
            "“Fırından taze kokular geliyor. Yardım edersen sana da iş çıkar.”",
            "“Motorunu hazırla! Yarış kaydı her gün 10:00 ile 17:00 arasında açık.”"
        };
        string firstNote=firstConversation?"\n\nİlk kez tanıştınız. Yakınlık puanı henüz artmadı.":"\n\nYeniden sohbet ettiniz. Yakınlığınız yavaşça arttı.";
        OpenPanel(shopOwners[index]+" — "+shopNames[index],dialogue[index]+firstNote+"\nYakınlık: "+shopAffinity[index]+"/100. Tamamlanan dükkân işleri daha fazla güven kazandırır.");
        if(activeJob<0)Button(panel.transform,"İŞ VAR MI? GÖREV AL",new Vector2(.5f,.22f),Vector2.zero,new Vector2(340,54),AskShopForWork);
        else Button(panel.transform,"AÇIK GÖREVİ GÖR",new Vector2(.5f,.22f),Vector2.zero,new Vector2(340,54),()=>OpenPanel("AÇIK GÖREV","Önce mevcut işini tamamla. Yeni bir iş aynı anda alamazsın."));
        AddMechanicRacePrompt(index);
    }
    void AddMechanicRacePrompt(int shopIndex){
        if(shopIndex!=9)return;
        if(worldBootstrap==null)worldBootstrap=FindObjectOfType<DivaWorldBootstrap>();
        int hour=worldBootstrap!=null?worldBootstrap.CurrentHour:8;
        if(hour>=10&&hour<17)
            Button(panel.transform,"MOTOR YARIŞINA KATILMAK İSTER MİSİN?",new Vector2(.5f,.22f),Vector2.zero,new Vector2(440,52),OpenMotorRaceConfirmation);
        else
            Label(panel.transform,"Motor yarışı kayıtları 10:00–17:00 arasında açık.",new Vector2(.5f,.22f),Vector2.zero,new Vector2(560,38),17,TextAnchor.MiddleCenter);
    }
    void OpenMotorRaceConfirmation(){
        OpenPanel("MOTOR YARIŞINA KATILMAK İSTER MİSİN?","Beş yarışmacılı mahalle turu. Yarış 10:00–17:00 arasında başlar.\n\n1. 5.000 TL\n2. 2.000 TL\n3. 1.500 TL\n4. 1.000 TL\n5. ve sonrası 700 TL");
        Button(panel.transform,"EVET, YARIŞA KATIL",new Vector2(.5f,0),new Vector2(-145,92),new Vector2(280,54),AcceptMotorRace);
        Button(panel.transform,"DAHA SONRA",new Vector2(.5f,0),new Vector2(150,92),new Vector2(220,54),OpenShop);
    }
    void AskShopForWork(){
        if(activeJob>=0){OpenPanel("AÇIK GÖREVİN VAR","Önce mevcut görevi bitir. Yeni bir iş aynı anda alınamaz.");return;}
        int index=Mathf.Clamp(currentShopIndex,0,9);
        activeJob=2;activeJobChapter=storyChapter;activeJobShopIndex=index;jobProgress=0;jobTarget=-1;
        jobKindSetup(index);
        string[] descriptions={
            "Bir koli siparişi mahalleliye teslim et.",
            "Dükkânın önündeki 3 dağınıklığı temizle.",
            "İki ayrı mahalleliye çay siparişlerini ulaştır.",
            "Kahvehane önündeki 4 masa çevresini temizle.",
            "Market paketini müşteriye teslim et.",
            "İki müşteriye kıyafet paketlerini sırayla götür.",
            "Kuaförün önündeki 4 kâğıt parçasını topla.",
            "Aksesuar paketini seçilen mahalleliye ulaştır.",
            "İki komşuya ekmek paketlerini ayrı ayrı teslim et.",
            "Tamirhaneye yedek parça paketlerini getir."
        };
        if(jobMarker!=null){Destroy(jobMarker);jobMarker=null;}
        if(activeJobKind==1)SpawnCleanupTargets(index);
        else{
            jobTarget=rng.Next(0,NeighbourCount);
            jobMarker=GameObject.CreatePrimitive(PrimitiveType.Sphere);jobMarker.name="Shop delivery destination";jobMarker.transform.position=people[jobTarget].root.position+Vector3.up*2.2f;jobMarker.transform.localScale=Vector3.one*.48f;jobMarker.GetComponent<Renderer>().sharedMaterial=Mat(new Color(1f,.78f,.12f));Destroy(jobMarker.GetComponent<Collider>());
        }
        string objective=activeJobKind==1?jobRequired+" noktayı temizle. Her noktaya yaklaş ve ETKİLEŞİM'e bas.":jobRequired+" teslimat yap. Her hedefe yaklaş ve ETKİLEŞİM'e bas.";
        OpenPanel("YENİ ESNAF İŞİ — "+shopNames[index],shopOwners[index]+": "+descriptions[index]+"\n\n"+objective+"\n\nZorluk: "+(jobRequired>=3?"ZOR":jobRequired==2?"ORTA":"KOLAY")+"\nÖdül: "+activeJobReward+" TL + şöhret.");
    }
    void jobKindSetup(int index){
        activeJobKind=(index==1||index==3||index==6)?1:0;
        jobRequired=activeJobKind==1?(index==3||index==6?4:3):(index==2||index==5||index==8||index==9?2:1);
        activeJobReward=jobRequired>=3?rng.Next(150,161):jobRequired==2?rng.Next(146,157):rng.Next(140,151);
    }
    void SpawnCleanupTargets(int shopIndex){
        int required=Mathf.Clamp(jobRequired,2,4);
        Vector3 origin=shopExitPosition;
        for(int i=0;i<jobCleanupItems.Length;i++){
            if(jobCleanupItems[i]!=null)Destroy(jobCleanupItems[i]);
            jobCleanupItems[i]=null;
        }
        for(int i=0;i<required;i++){
            float x=-currentShopSide*(.25f+(i%2)*.55f);
            float z=-1.8f+i*1.2f+(shopIndex%3-.9f)*.12f;
            PrimitiveType debrisType=shopIndex==3?PrimitiveType.Cylinder:shopIndex==6?PrimitiveType.Sphere:PrimitiveType.Cube;
            GameObject trash=GameObject.CreatePrimitive(debrisType);
            string debrisName=shopIndex==3?"Cafe cup to clear":shopIndex==6?"Salon clipping to clear":shopIndex==9?"Book stack to arrange":"Paper scrap to clean";
            trash.name=debrisName+" "+i;
            trash.transform.position=origin+new Vector3(x,.12f,z);
            trash.transform.localScale=shopIndex==9?new Vector3(.48f,.22f,.34f):debrisType==PrimitiveType.Sphere?new Vector3(.22f,.13f,.22f):debrisType==PrimitiveType.Cylinder?new Vector3(.22f,.08f,.22f):new Vector3(.42f,.045f,.32f);
            trash.transform.rotation=Quaternion.Euler(0,shopIndex*17f+i*23f,0);
            Color debrisColor=shopIndex==3?new Color(.85f,.78f,.62f):shopIndex==6?new Color(.78f,.4f,.28f):shopIndex==9?new Color(.32f,.22f,.13f):(i%2==0?new Color(.78f,.67f,.38f):new Color(.72f,.42f,.3f));
            trash.GetComponent<Renderer>().sharedMaterial=Mat(debrisColor);
            Destroy(trash.GetComponent<Collider>());
            jobCleanupItems[i]=trash;
        }
    }
    void OpenWardrobe(){
        foreach(Transform child in panel.transform)Destroy(child.gameObject);
        string[] categories={"MONT / ÜST","PANTOLON","AYAKKABI","ŞAPKA","GÖZLÜK"};
        wardrobeCategory=Mathf.Clamp(wardrobeCategory,0,4);int count=wardrobeNames[wardrobeCategory].Length;wardrobeIndex=Mathf.Clamp(wardrobeIndex,0,count-1);
        bool owned=wardrobeOwned[wardrobeCategory][wardrobeIndex];
        Label(panel.transform,"KIYAFETÇİ — "+categories[wardrobeCategory],new Vector2(.5f,1),new Vector2(0,-48),new Vector2(700,58),30,TextAnchor.MiddleCenter);
        Label(panel.transform,wardrobeNames[wardrobeCategory][wardrobeIndex]+"\n"+(owned?"SAHİPSİN":"Fiyat: "+wardrobePrices[wardrobeCategory][wardrobeIndex]+" TL")+"\nCüzdan: "+money+" TL",new Vector2(.5f,.68f),Vector2.zero,new Vector2(680,120),24,TextAnchor.MiddleCenter);
        Button(panel.transform,"ÖNCEKİ KATEGORİ",new Vector2(.5f,.48f),new Vector2(-190,0),new Vector2(230,52),()=>ChangeWardrobeCategory(-1));
        Button(panel.transform,"SONRAKİ KATEGORİ",new Vector2(.5f,.48f),new Vector2(190,0),new Vector2(230,52),()=>ChangeWardrobeCategory(1));
        Button(panel.transform,"ÖNCEKİ ÜRÜN",new Vector2(.5f,.36f),new Vector2(-170,0),new Vector2(210,52),()=>ChangeWardrobeItem(-1));
        Button(panel.transform,"SONRAKİ ÜRÜN",new Vector2(.5f,.36f),new Vector2(170,0),new Vector2(210,52),()=>ChangeWardrobeItem(1));
        Button(panel.transform,owned?"GİY":"SATIN AL",new Vector2(.5f,.21f),Vector2.zero,new Vector2(280,56),BuyOrWearWardrobeItem);
        Button(panel.transform,"DÜKKÂNA DÖN",new Vector2(.5f,0),new Vector2(0,28),new Vector2(220,50),OpenShop);
        panel.SetActive(true);SetControlsLocked(true);
    }
    void ChangeWardrobeCategory(int d){wardrobeCategory=(wardrobeCategory+d+5)%5;wardrobeIndex=0;OpenWardrobe();}
    void ChangeWardrobeItem(int d){int n=wardrobeNames[wardrobeCategory].Length;wardrobeIndex=(wardrobeIndex+d+n)%n;OpenWardrobe();}
    void BuyOrWearWardrobeItem(){
        if(!wardrobeOwned[wardrobeCategory][wardrobeIndex]){int price=wardrobePrices[wardrobeCategory][wardrobeIndex];if(money<price){Show("Bu ürün için "+price+" TL gerekiyor.");return;}money-=price;wardrobeOwned[wardrobeCategory][wardrobeIndex]=true;PlayerPrefs.SetInt("keko_wardrobe_owned_"+wardrobeCategory+"_"+wardrobeIndex,1);}
        if(wardrobeCategory==0)lookTop=wardrobeIndex;else if(wardrobeCategory==1)lookPants=wardrobeIndex;else if(wardrobeCategory==2)lookShoes=wardrobeIndex;else if(wardrobeCategory==3)lookHat=wardrobeIndex;else lookGlasses=wardrobeIndex+1;
        SaveWardrobeLook();SaveProgress();OpenWardrobe();Show("Yeni tarzın giyildi!");
    }
    void SaveWardrobeLook(){
        PlayerPrefs.SetInt("keko_look_top",lookTop);PlayerPrefs.SetInt("keko_look_pants",lookPants);PlayerPrefs.SetInt("keko_look_shoes",lookShoes);PlayerPrefs.SetInt("keko_look_hat",lookHat);PlayerPrefs.SetInt("keko_look_glasses",lookGlasses);PlayerPrefs.Save();
        if(worldBootstrap==null)worldBootstrap=FindObjectOfType<DivaWorldBootstrap>();if(worldBootstrap!=null)worldBootstrap.ApplyPlayerLook(lookTop,lookPants,lookShoes,lookHat,lookGlasses);
    }
    void AcceptMotorRace(){
        if(worldBootstrap==null)worldBootstrap=FindObjectOfType<DivaWorldBootstrap>();
        int hour=worldBootstrap!=null?worldBootstrap.CurrentHour:8;
        if(hour<10||hour>=17){OpenPanel("YARIŞ KAYDI KAPALI","Tamirci yarış kayıtlarını 10:00–17:00 arasında alıyor.");return;}
        if(selectedBikeType<0||selectedBikeType>=ownedBikes.Length||!ownedBikes[selectedBikeType]){
            OpenPanel("ÖNCE MOTOR AL","Yarışa katılmak için motor galerinden bir motosiklet satın almalısın.");
            Button(panel.transform,"MOTOR GALERİSİ",new Vector2(.5f,0),new Vector2(0,92),new Vector2(260,52),OpenMotorShop);return;
        }
        ExitShop();ClosePanel();motorRacePending=true;motorRaceActive=false;
        Show("Yarış kaydın alındı! Motoruna binince beş yarışmacılı mahalle turu başlayacak.");
    }
    void BeginMotorRace(){
        motorRacePending=false;motorRaceActive=true;motorRaceCheckpoint=0;motorRaceStartedAt=Time.time;
        CameraFollow follow=FindObjectOfType<CameraFollow>();if(follow!=null)follow.PlayCinematic(3.2f);
        Show("MOTOR YARIŞI BAŞLADI! Yarışmacılar: Keko, Mert, Sude, Efe ve Cem. Sarı halkaları sırayla geç.");
        UpdateMotorRaceMarker();
    }
    void UpdateMotorRaceMarker(){
        if(motorRaceMarker!=null)Destroy(motorRaceMarker);
        if(!motorRaceActive||motorRaceCheckpoint>=motorRacePoints.Length)return;
        Vector3 p=motorRacePoints[motorRaceCheckpoint];
        motorRaceMarker=Part(null,"Motor race checkpoint "+(motorRaceCheckpoint+1),PrimitiveType.Cylinder,p,new Vector3(3.4f,.08f,3.4f),new Color(1f,.72f,.05f));
        GameObject beacon=Part(motorRaceMarker.transform,"Checkpoint beacon",PrimitiveType.Sphere,new Vector3(0,1.6f,0),Vector3.one*.48f,new Color(1f,.3f,.05f));
        beacon.transform.localPosition=new Vector3(0,1.6f,0);
    }
    void UpdateMotorRace(){
        if(motorRacePending&&worldBootstrap!=null&&worldBootstrap.IsRiding){BeginMotorRace();return;}
        if(!motorRaceActive||worldBootstrap==null)return;
        if(!worldBootstrap.IsRiding){motorRaceActive=false;if(motorRaceMarker!=null)Destroy(motorRaceMarker);Show("Motor yarışından ayrıldın. Yeniden başlatmak için tamirciye git.");return;}
        Vector3 target=motorRacePoints[motorRaceCheckpoint];Vector3 here=player.position;here.y=0;target.y=0;
        if(Vector3.Distance(here,target)<4.2f){
            motorRaceCheckpoint++;
            if(motorRaceCheckpoint>=motorRacePoints.Length){FinishMotorRace();return;}
            Show("Kontrol noktası "+motorRaceCheckpoint+"/"+motorRacePoints.Length+" tamamlandı.");
            UpdateMotorRaceMarker();
        }
    }
    void FinishMotorRace(){
        motorRaceActive=false;if(motorRaceMarker!=null){Destroy(motorRaceMarker);motorRaceMarker=null;}
        float seconds=Time.time-motorRaceStartedAt;
        int place=seconds<72f?1:seconds<84f?2:seconds<96f?3:seconds<108f?4:5;
        int reward=place==1?5000:place==2?2000:place==3?1500:place==4?1000:700;
        if(worldBootstrap==null)worldBootstrap=FindObjectOfType<DivaWorldBootstrap>();
        if(worldBootstrap!=null){
            if(worldBootstrap.IsRiding)worldBootstrap.DismountMotorbike(player);
            worldBootstrap.PlayVictoryDance();
        }
        CameraFollow follow=FindObjectOfType<CameraFollow>();if(follow!=null)follow.PlayCinematic(4.5f);
        money+=reward;fame+=place==1?30:place==2?22:place==3?16:10;SaveProgress();
        string result="Sıralama: "+place+".\nSüre: "+seconds.ToString("0.0")+" saniye.\nÖdül: "+reward+" TL.\n\nYarışmacılar: Keko, Mert, Sude, Efe ve Cem. Keko motorunun yanında zafer dansını yapıyor.";
        OpenPanel(place==1?"ŞAMPİYON SENSİN!":"MOTOR YARIŞI TAMAMLANDI",result);
    }
    void OpenShop(){
        foreach(Transform c in panel.transform)Destroy(c.gameObject);
        int index=Mathf.Clamp(currentShopIndex,0,9);
        Label(panel.transform,shopNames[index].ToUpper(),new Vector2(.5f,1),new Vector2(0,-48),new Vector2(700,60),31,TextAnchor.MiddleCenter);
        Label(panel.transform,shopOwners[index]+" — Dükkân sahibi\nYakınlık: "+shopAffinity[index]+"/100",new Vector2(.5f,.78f),Vector2.zero,new Vector2(640,64),21,TextAnchor.MiddleCenter);
        Button(panel.transform,"ESNAFLA SOHBET ET",new Vector2(.5f,.50f),Vector2.zero,new Vector2(320,62),TalkToShopkeeper); 
        if(index==5)Button(panel.transform,"KIYAFET DENE / SATIN AL",new Vector2(.5f,.26f),Vector2.zero,new Vector2(360,54),OpenWardrobe);
        if(index==9)Button(panel.transform,"YARIŞ HAKKINDA KONUŞ",new Vector2(.5f,.26f),Vector2.zero,new Vector2(330,54),TalkToShopkeeper);
        if(index==0||index==4)Button(panel.transform,"ÜRÜNLERE BAK",new Vector2(.5f,.26f),Vector2.zero,new Vector2(280,54),OpenShopProducts);
        else if(index!=5&&index!=9)Label(panel.transform,"Bu dükkânın sahibinden sohbet veya teslimat işi iste.",new Vector2(.5f,.25f),Vector2.zero,new Vector2(590,40),17,TextAnchor.MiddleCenter);
        Button(panel.transform,"ÇIK",new Vector2(.5f,0),new Vector2(0,28),new Vector2(180,52),ExitShop);
        panel.SetActive(true);SetControlsLocked(true);
    }
    void OpenShopProducts(){
        foreach(Transform c in panel.transform)Destroy(c.gameObject);
        Label(panel.transform,shopNames[Mathf.Clamp(currentShopIndex,0,9)].ToUpper()+" ÜRÜNLERİ",new Vector2(.5f,1),new Vector2(0,-45),new Vector2(600,58),30,TextAnchor.MiddleCenter);
        Label(panel.transform,InventorySummary(),new Vector2(.5f,.79f),Vector2.zero,new Vector2(700,42),18,TextAnchor.MiddleCenter);
        Button(panel.transform,"SU AL - 15 TL",new Vector2(.5f,.62f),Vector2.zero,new Vector2(250,54),()=>Buy(15,"Su"));
        Button(panel.transform,"ATIŞTIRMALIK AL - 25 TL",new Vector2(.5f,.46f),Vector2.zero,new Vector2(300,54),()=>Buy(25,"Atıştırmalık"));
        Button(panel.transform,"ÇANTA AL - 60 TL",new Vector2(.5f,.30f),Vector2.zero,new Vector2(250,54),()=>Buy(60,"Çanta"));
        Button(panel.transform,"ESNAFA DÖN",new Vector2(.5f,0),new Vector2(0,28),new Vector2(220,52),OpenShop);
        panel.SetActive(true);SetControlsLocked(true);
    }
    void ExitShop(){
        insideShop=false;
        currentShopIsVillage=false;
        if(interiorRoom!=null){Destroy(interiorRoom);interiorRoom=null;}
        if(shopkeeperVisual!=null){Destroy(shopkeeperVisual);shopkeeperVisual=null;}
        player.position=shopExitPosition;
        CameraFollow cameraFollow=FindObjectOfType<CameraFollow>();if(cameraFollow!=null)cameraFollow.SetIndoor(false);
        OpenPanel("DÜKKÂNDAN ÇIKTIN","Mahalleye geri döndün.");
    }
    string InventorySummary()
    {
        return "Çantanda: Su x"+waterCount+"   Atıştırmalık x"+snackCount+"   Çanta x"+bagCount+(nightHutSealReceived?"   Gizemli Mühür x1":"");
    }
    void Buy(int cost,string item)
    {
        if(money<cost){Show("Yeterli paran yok!");return;}
        if(item=="Su")waterCount++;
        else if(item=="Atıştırmalık")snackCount++;
        else if(item=="Çanta")bagCount++;
        else {Show("Bu ürün tanımlı değil.");return;}
        money-=cost;inventory++;SaveProgress();
        if(inventoryLabel)inventoryLabel.text=InventorySummary();
        Show(item+" satın alındı. "+InventorySummary());
    }
    void Update()
    {
        if(shopkeeperVisual!=null){
            shopkeeperVisual.transform.rotation=Quaternion.Euler(0,180f+Mathf.Sin(Time.time*1.2f)*3f,0);
            Transform head=shopkeeperVisual.transform.Find("Shopkeeper head");
            if(head!=null)head.localRotation=Quaternion.Euler(Mathf.Sin(Time.time*1.5f)*2.5f,0,0);
        }
        if(people!=null) {
            for(int i=0;i<people.Length;i++) {
                var p=people[i];if(p==null||p.root==null)continue;
                if(p.knockedDown){
                    if(p.rigged!=null){
                        if(p.rigged.IsKnockedDown)continue;
                        p.knockedDown=false;
                    }else if(Time.time<p.knockedUntil){
                        p.root.rotation=Quaternion.Slerp(p.root.rotation,p.uprightRotation*Quaternion.Euler(78f,0f,0f),Time.deltaTime*10f);
                        continue;
                    }else if(Time.time<p.knockedUntil+.35f){
                        p.root.rotation=Quaternion.Slerp(p.root.rotation,p.uprightRotation,Time.deltaTime*8f);
                        continue;
                    }else{
                        p.root.rotation=p.uprightRotation;p.knockedDown=false;
                    }
                }
                float wave=Time.time*1.25f+p.phase;
                bool walking=false;
                if(!p.rival && p.patrolPoints!=null && p.patrolPoints.Length>0){
                    Vector3 target=p.patrolPoints[p.patrolIndex];
                    Vector3 delta=target-p.root.position;delta.y=0;
                    if(delta.sqrMagnitude<.12f*.12f){p.patrolIndex=(p.patrolIndex+1)%p.patrolPoints.Length;}
                    else{
                        Vector3 direction=delta.normalized;
                        p.root.position+=direction*p.moveSpeed*Time.deltaTime;
                        p.root.rotation=Quaternion.Slerp(p.root.rotation,Quaternion.LookRotation(direction),Time.deltaTime*5f);
                        walking=true;
                    }
                }
                if(p.animator!=null)p.animator.SetMotion(walking,false,false);
            }
        }
        if(!initialized)TryInitialize();
        if(player==null)return;
        UpdateInteractionPrompt();
        if(jobMarker!=null&&jobTarget>=0&&people!=null&&jobTarget<people.Length&&people[jobTarget]!=null)jobMarker.transform.position=people[jobTarget].root.position+Vector3.up*2.2f;
        if(destinationActive){
            if(destinationMarker!=null)destinationMarker.transform.position=new Vector3(destinationTarget.x,.04f,destinationTarget.z);
            Vector3 flatPlayer=new Vector3(player.position.x,0,player.position.z);Vector3 flatTarget=new Vector3(destinationTarget.x,0,destinationTarget.z);
            if(Vector3.Distance(flatPlayer,flatTarget)<2.15f){ClearDestination(false);Show("HEDEFE VARDIN! Hedef işareti otomatik kaldırıldı.");}
        }
        if(worldBootstrap==null)worldBootstrap=FindObjectOfType<DivaWorldBootstrap>();
        TryPlayerNpcCollision();
        UpdateMotorRace();
        survivalDrainTimer+=Time.deltaTime;
        if(survivalDrainTimer>=45f){
            int ticks=Mathf.FloorToInt(survivalDrainTimer/45f);survivalDrainTimer-=ticks*45f;
            hunger=Mathf.Max(0,hunger-ticks);thirst=Mathf.Max(0,thirst-ticks*2);SaveNeeds();
        }
        if(worldBootstrap!=null&&worldBootstrap.IsMoving&&energy>0){
            energyDrainTimer+=Time.deltaTime;
            if(energyDrainTimer>=30f){
                int loss=Mathf.Max(1,Mathf.FloorToInt(energyDrainTimer/30f));
                energy=Mathf.Max(0,energy-loss);energyDrainTimer-=loss*30f;
                PlayerPrefs.SetInt("diva_energy",energy);PlayerPrefs.Save();
                if(energy==0)Show("Çok yoruldun. Eve gidip dinlenirsen enerjin yenilenir.");
            }
        }else energyDrainTimer=0f;
        if(worldBootstrap!=null)worldBootstrap.SetMovementMultiplier(energy<=15||hunger<=10||thirst<=10?.68f:1f);
        if(Time.unscaledTime>=nextHudRefresh){RefreshHud();nextHudRefresh=Time.unscaledTime+.2f;}
        if(messageText && Time.time>messageUntil && panel!=null && !panel.activeSelf)messageText.text="";
    }

    void TryPlayerNpcCollision(){
        if(player==null||people==null||worldBootstrap==null||worldBootstrap.IsRiding||!worldBootstrap.IsMoving||
           worldBootstrap.CurrentMoveSpeed<3.7f||Time.time<nextNpcBumpCheck)return;
        for(int i=0;i<people.Length;i++){
            Person p=people[i];if(p==null||p.root==null||p.knockedDown)continue;
            Vector3 offset=p.root.position-player.position;offset.y=0f;
            float distance=offset.magnitude;
            if(distance>1.12f||distance<0.001f)continue;
            if(Vector3.Dot(player.forward,offset/distance)<.28f)continue;
            p.knockedDown=true;p.knockedUntil=Time.time+2.15f;p.uprightRotation=p.root.rotation;
            if(p.rigged!=null)p.rigged.KnockDown(1.05f);
            else p.root.rotation=p.uprightRotation*Quaternion.Euler(78f,0f,0f);
            nextNpcBumpCheck=Time.time+2.7f;
            Show("Koşarken "+p.name+" ile çarpıştın! Kısa düşme animasyonu.");
            break;
        }
    }

}

