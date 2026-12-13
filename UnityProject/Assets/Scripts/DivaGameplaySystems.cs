using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// Lightweight mobile gameplay layer: shops, NPC dialogue, repeatable jobs and wallet.
public class DivaGameplaySystems : MonoBehaviour
{
    class Person { public Transform root; public string name; public int index; public Vector3 home; public float phase; public Transform leftArm,rightArm,leftLeg,rightLeg; }
    Person[] people;
    Transform player;
    Canvas canvas;
    Text walletText, messageText;
    GameObject panel;
    int money = 120, inventory = 0, activeJob = -1, jobTarget = -1;
    bool insideShop, initialized; int currentShopSide; float currentShopZ; GameObject interiorRoom; Vector3 shopExitPosition;
    GameObject jobMarker;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { if (FindObjectOfType<DivaGameplaySystems>() == null) new GameObject("Diva Gameplay Systems").AddComponent<DivaGameplaySystems>(); }
    float messageUntil;
    string message = "";
    System.Random rng = new System.Random();
    string[] names = { "Aylin", "Mert", "Nermin", "Cem", "Ece" };
    string[][] lines = {
        new[]{"Bugün mahalle çok hareketli!","Sana küçük bir işim var.","Dükkâna yeni ürünler geldi."},
        new[]{"Kolay gelsin!","Bir konuda yardımına ihtiyacım var.","Bugün işler biraz yoğun."},
        new[]{"Hoş geldin, nasılsın?","Şu paketi ulaştırabilir misin?","İstersen dükkâna da göz at."},
        new[]{"Mahallede herkes birbirini tanır.","Sana güvenebileceğim bir iş var.","Biraz alışveriş yapmak ister misin?"},
        new[]{"Tam zamanında geldin!","Küçük bir teslimat yapabilir misin?","Yardım edersen harçlığını kazanırsın."}
    };
    void Start()
    {
        Application.targetFrameRate = 45;
        QualitySettings.vSyncCount = 0;
        TryInitialize();
    }
    void TryInitialize() {
        if (initialized) return;
        player = GameObject.Find("Diva character")?.transform;
        if (player == null) return;
        var saved = DivaCloudSave.LoadLocal();
        money = saved.money; inventory = saved.inventory;
        AddCharacterDetails(); BuildPeople(); BuildHud(); initialized = true;
        DivaCloudSave.SyncFromCloud(data => {
            if (data == null) return;
            money = data.money; inventory = data.inventory;
            if (walletText) walletText.text = "₺ " + money;
        });
    }
    Material Mat(Color c) { var s=Shader.Find("Standard"); if(s==null)s=Shader.Find("Universal Render Pipeline/Lit"); if(s==null)s=Shader.Find("Unlit/Color"); var m=new Material(s); m.color=c; return m; }
    GameObject Part(Transform p,string n,PrimitiveType type,Vector3 pos,Vector3 scale,Color color)
    {
        var o=GameObject.CreatePrimitive(type);o.name=n;o.transform.SetParent(p,false);o.transform.localPosition=pos;o.transform.localScale=scale;
        var r=o.GetComponent<Renderer>();if(r)r.sharedMaterial=Mat(color);var c=o.GetComponent<Collider>();if(c)Destroy(c);return o;
    }
    void AddCharacterDetails()
    {
        var p=player;
        // Facial features, hair bun, layered clothes, shoes and a small shoulder bag.
        Part(p,"Hair fringe",PrimitiveType.Sphere,new Vector3(0,2.02f,.17f),new Vector3(.43f,.19f,.27f),new Color(.055f,.035f,.03f));
        Part(p,"Hair bun",PrimitiveType.Sphere,new Vector3(0,2.16f,-.13f),new Vector3(.23f,.24f,.23f),new Color(.055f,.035f,.03f));
        foreach(float x in new[]{-.105f,.105f}) {
            Part(p,"Eye",PrimitiveType.Sphere,new Vector3(x,1.83f,.195f),new Vector3(.055f,.07f,.035f),new Color(.12f,.07f,.05f));
            Part(p,"Eye shine",PrimitiveType.Sphere,new Vector3(x-.012f,1.85f,.222f),new Vector3(.018f,.022f,.012f),Color.white);
        }
        Part(p,"Nose",PrimitiveType.Sphere,new Vector3(0,1.75f,.22f),new Vector3(.055f,.075f,.05f),new Color(.7f,.43f,.32f));
        Part(p,"Smile",PrimitiveType.Sphere,new Vector3(0,1.66f,.205f),new Vector3(.075f,.025f,.02f),new Color(.45f,.08f,.12f));
        Part(p,"Jacket",PrimitiveType.Capsule,new Vector3(0,1.08f,-.015f),new Vector3(.64f,.45f,.42f),new Color(.9f,.16f,.43f));
        Part(p,"Jacket zip",PrimitiveType.Cube,new Vector3(0,1.08f,.205f),new Vector3(.018f,.48f,.012f),new Color(1f,.78f,.3f));
        Part(p,"Trousers",PrimitiveType.Capsule,new Vector3(0,.43f,0),new Vector3(.43f,.42f,.32f),new Color(.12f,.16f,.24f));
        foreach(float x in new[]{-.16f,.16f}) Part(p,"Sneaker",PrimitiveType.Cube,new Vector3(x,.09f,.09f),new Vector3(.22f,.14f,.36f),new Color(.95f,.91f,.86f));
        Part(p,"Shoulder bag",PrimitiveType.Cube,new Vector3(.42f,1.0f,-.13f),new Vector3(.22f,.3f,.16f),new Color(.68f,.43f,.12f));
    }
    void BuildPeople()
    {
        Vector3[] spots={new Vector3(-18,0,-15),new Vector3(18,0,-3),new Vector3(-18,0,20),new Vector3(18,0,24),new Vector3(0,0,-25)};
        people=new Person[spots.Length];
        for(int i=0;i<spots.Length;i++){
            var root=new GameObject("Neighbour "+names[i]).transform;root.position=spots[i];
            Part(root,"Body",PrimitiveType.Capsule,new Vector3(0,1,0),new Vector3(.55f,.55f,.42f),new Color(.2f+.12f*i,.35f,.58f));
            Part(root,"Head",PrimitiveType.Sphere,new Vector3(0,1.78f,0),new Vector3(.42f,.46f,.4f),new Color(.72f,.5f,.37f));
            Part(root,"Hair",PrimitiveType.Sphere,new Vector3(0,1.98f,-.04f),new Vector3(.44f,.23f,.42f),new Color(.09f,.055f,.04f));
            foreach(float x in new[]{-.1f,.1f}) Part(root,"Eye",PrimitiveType.Sphere,new Vector3(x,1.8f,.19f),new Vector3(.045f,.06f,.025f),Color.black);
            var la=Part(root,"NPC arm L",PrimitiveType.Capsule,new Vector3(-.34f,1.0f,0),new Vector3(.14f,.38f,.14f),new Color(.72f,.5f,.37f)).transform;
            var ra=Part(root,"NPC arm R",PrimitiveType.Capsule,new Vector3(.34f,1.0f,0),new Vector3(.14f,.38f,.14f),new Color(.72f,.5f,.37f)).transform;
            var ll=Part(root,"NPC leg L",PrimitiveType.Capsule,new Vector3(-.14f,.35f,0),new Vector3(.17f,.36f,.17f),new Color(.12f,.15f,.22f)).transform;
            var rl=Part(root,"NPC leg R",PrimitiveType.Capsule,new Vector3(.14f,.35f,0),new Vector3(.17f,.36f,.17f),new Color(.12f,.15f,.22f)).transform;
            people[i]=new Person{root=root,name=names[i],index=i,home=spots[i],phase=i*1.7f,leftArm=la,rightArm=ra,leftLeg=ll,rightLeg=rl};
        }
    }
    void BuildHud()
    {
        if(FindObjectOfType<EventSystem>()==null)new GameObject("Diva EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
        var go=new GameObject("Diva Gameplay HUD",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,720);
        walletText=Label(go.transform,"₺ "+money, new Vector2(1,1),new Vector2(-28,-28),new Vector2(240,60),32,TextAnchor.MiddleRight);
        messageText=Label(go.transform,"",new Vector2(.5f,1),new Vector2(0,-92),new Vector2(850,64),25,TextAnchor.MiddleCenter);
        Button(go.transform,"ETKİLEŞİM",new Vector2(1,0),new Vector2(-130,125),new Vector2(210,82),Interact);
        panel=new GameObject("Dialog panel");panel.transform.SetParent(go.transform,false);var img=panel.AddComponent<Image>();img.color=new Color(.055f,.06f,.09f,.96f);
        var rt=panel.GetComponent<RectTransform>();rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);rt.sizeDelta=new Vector2(650,400);rt.anchoredPosition=Vector2.zero;
        panel.SetActive(false);
    }
    Text Label(Transform parent,string value,Vector2 anchor,Vector2 pos,Vector2 size,int font,TextAnchor align)
    {
        var g=new GameObject("Text",typeof(Text));g.transform.SetParent(parent,false);var t=g.GetComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("Arial.ttf");t.text=value;t.fontSize=font;t.alignment=align;t.color=Color.white;
        var r=t.rectTransform;r.anchorMin=r.anchorMax=anchor;r.pivot=anchor;r.anchoredPosition=pos;r.sizeDelta=size;return t;
    }
    void Button(Transform parent,string caption,Vector2 anchor,Vector2 pos,Vector2 size,UnityEngine.Events.UnityAction action)
    {
        var g=new GameObject(caption,typeof(Image),typeof(Button));g.transform.SetParent(parent,false);g.GetComponent<Image>().color=new Color(.68f,.12f,.36f,.96f);
        var r=g.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=anchor;r.pivot=anchor;r.anchoredPosition=pos;r.sizeDelta=size;
        var b=g.GetComponent<Button>();b.onClick.AddListener(action);Label(g.transform,caption,new Vector2(.5f,.5f),Vector2.zero,size,23,TextAnchor.MiddleCenter);
    }
    void Show(string s){message=s;messageUntil=Time.time+4f;if(messageText)messageText.text=s;}
    void OpenPanel(string title,string body)
    {
        foreach(Transform c in panel.transform)Destroy(c.gameObject);
        Label(panel.transform,title,new Vector2(.5f,1),new Vector2(0,-42),new Vector2(600,60),30,TextAnchor.MiddleCenter);
        Label(panel.transform,body,new Vector2(.5f,.68f),new Vector2(0,-20),new Vector2(580,100),22,TextAnchor.MiddleCenter);
        Button(panel.transform,"KAPAT",new Vector2(.5f,0),new Vector2(0,28),new Vector2(180,58),()=>panel.SetActive(false));
        panel.SetActive(true);
    }
    void Interact()
    {
        if(player==null)return;
        if(insideShop){ExitShop();return;}
        if(activeJob>=0 && Vector3.Distance(player.position,people[jobTarget].root.position)<3.4f){
            money+=75;activeJob=-1;jobTarget=-1;if(jobMarker!=null)Destroy(jobMarker);walletText.text="₺ "+money;DivaCloudSave.Save(money,inventory);OpenPanel("İŞ TAMAMLANDI","Teslimatı yaptın. 75 TL kazandın!");return;
        }
        float best=4.5f;Person nearest=null;
        foreach(var p in people){float d=Vector3.Distance(player.position,p.root.position);if(d<best){best=d;nearest=p;}}
        if(nearest!=null){Talk(nearest);return;}
        // Shop fronts: enter a simple interior room and allow purchases.
        int shop=-1;float[] sx={-29,29};
        for(int side=0;side<2;side++)for(int z=-26;z<=26;z+=13){
            Vector3 door=new Vector3(sx[side]+(side==0?4.56f:-4.56f),0,z);
            if(Vector3.Distance(player.position,door)<5.2f){shop=side*5+(z+26)/13;currentShopSide=side==0?-1:1;currentShopZ=z;shopExitPosition=new Vector3(door.x-currentShopSide*1.5f,.12f,z);}
        }
        if(shop>=0){EnterShop();return;}
        Show("Yaklaşmak için bir dükkânın veya mahallelinin yanına git.");
    }
    void Talk(Person p)
    {
        int line=rng.Next(lines[p.index].Length);
        string extra=activeJob>=0?"Önce teslimatı tamamla.":"Sana bir iş verebilirim.";
        OpenPanel(p.name,lines[p.index][line]+"\n"+extra);
        if(activeJob<0)Button(panel.transform,"İŞİ KABUL ET",new Vector2(.5f,0),new Vector2(0,95),new Vector2(240,58),()=>GiveJob(p));
    }
    void GiveJob(Person p)
    {
        activeJob=1;jobTarget=(p.index+2)%people.Length;
        OpenPanel("YENİ GÖREV","Bir paketi "+people[jobTarget].name+" adlı mahalleliye götür. Yanına gidip ETKİLEŞİM'e bas. Ödül: 75 TL.");
        if(jobMarker!=null)Destroy(jobMarker);
        jobMarker=GameObject.CreatePrimitive(PrimitiveType.Sphere);jobMarker.name="Job destination";jobMarker.transform.position=people[jobTarget].root.position+Vector3.up*2.6f;jobMarker.transform.localScale=Vector3.one*.65f;jobMarker.GetComponent<Renderer>().sharedMaterial=Mat(Color.yellow);Destroy(jobMarker.GetComponent<Collider>());
    }
    void EnterShop()
    {
        insideShop=true;
        if(interiorRoom!=null)Destroy(interiorRoom);
        interiorRoom=new GameObject("Opaque 2D shop interior");
        Vector3 center=new Vector3(currentShopSide*48f,0,currentShopZ);
        RoomBlock(center+Vector3.down*.12f,new Vector3(8,.24f,8),new Color(.56f,.43f,.32f));
        RoomBlock(center+new Vector3(0,1.6f,4f),new Vector3(8,3.2f,.2f),new Color(.82f,.76f,.67f));
        RoomBlock(center+new Vector3(currentShopSide*4f,1.6f,0),new Vector3(.2f,3.2f,8),new Color(.82f,.76f,.67f));
        RoomBlock(center+new Vector3(-currentShopSide*4f,1.6f,0),new Vector3(.2f,3.2f,8),new Color(.82f,.76f,.67f));
        RoomBlock(center+new Vector3(0,1.6f,-4f),new Vector3(8,3.2f,.2f),new Color(.82f,.76f,.67f));
        var backdrop=GameObject.CreatePrimitive(PrimitiveType.Quad);
        backdrop.name="2D outside-view backdrop";backdrop.transform.SetParent(interiorRoom.transform);
        backdrop.transform.position=center+new Vector3(0,1.65f,3.86f);backdrop.transform.localScale=new Vector3(7.5f,2.8f,1);
        Destroy(backdrop.GetComponent<Collider>());
        var shader=Shader.Find("Unlit/Texture");
        if(shader!=null){var mat=new Material(shader);mat.mainTexture=MakeOutdoorIllustration();backdrop.GetComponent<Renderer>().sharedMaterial=mat;}
        player.position=center+new Vector3(0,.12f,0);
        OpenShop();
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
    void ExitShop()
    {
        insideShop=false;
        if(interiorRoom!=null){Destroy(interiorRoom);interiorRoom=null;}
        player.position=shopExitPosition;
        OpenPanel("DÜKKÂNDAN ÇIKTIN","Mahalleye geri döndün.");
    }
    void OpenShop()
    {
        foreach(Transform c in panel.transform)Destroy(c.gameObject);
        Label(panel.transform,"MAHALLE MARKETİ",new Vector2(.5f,1),new Vector2(0,-42),new Vector2(600,60),30,TextAnchor.MiddleCenter);
        Label(panel.transform,"Su: 15 TL     Atıştırmalık: 25 TL     Çanta: 60 TL",new Vector2(.5f,.72f),new Vector2(0,0),new Vector2(600,55),22,TextAnchor.MiddleCenter);
        Button(panel.transform,"SU AL - 15 TL",new Vector2(.5f,.58f),new Vector2(0,0),new Vector2(260,55),()=>Buy(15,"Su"));
        Button(panel.transform,"ATIŞTIRMALIK AL - 25 TL",new Vector2(.5f,.42f),new Vector2(0,0),new Vector2(300,55),()=>Buy(25,"Atıştırmalık"));
        Button(panel.transform,"ÇANTA AL - 60 TL",new Vector2(.5f,.26f),new Vector2(0,0),new Vector2(260,55),()=>Buy(60,"Çanta"));
        Button(panel.transform,"ÇIK",new Vector2(.5f,0),new Vector2(0,28),new Vector2(180,52),()=>{panel.SetActive(false);ExitShop();});
        panel.SetActive(true);
    }
    void Buy(int cost,string item)
    {
        if(money<cost){Show("Yeterli paran yok!");return;}
        money-=cost;inventory++;walletText.text="₺ "+money;DivaCloudSave.Save(money,inventory);Show(item+" satın alındı. Çantandaki eşya: "+inventory);
    }
    void Update()
    {
        if(people!=null) {
            for(int i=0;i<people.Length;i++) {
                var p=people[i]; if(p==null||p.root==null)continue;
                float wave=Time.time*1.35f+p.phase;
                Vector3 drift=new Vector3(Mathf.Sin(wave)*.55f,0,Mathf.Cos(wave*.7f)*.45f);
                p.root.position=Vector3.Lerp(p.root.position,p.home+drift,Time.deltaTime*.45f);
                float step=Mathf.Sin(wave*2f)*9f;
                if(p.leftArm)p.leftArm.localRotation=Quaternion.Euler(-step,0,0);
                if(p.rightArm)p.rightArm.localRotation=Quaternion.Euler(step,0,0);
                if(p.leftLeg)p.leftLeg.localRotation=Quaternion.Euler(step*.7f,0,0);
                if(p.rightLeg)p.rightLeg.localRotation=Quaternion.Euler(-step*.7f,0,0);
            }
        }
        if(!initialized)TryInitialize();
        if(player==null)return;
        if(walletText)walletText.text="₺ "+money;
        if(messageText && Time.time>messageUntil && !panel.activeSelf)messageText.text="";
    }
}
