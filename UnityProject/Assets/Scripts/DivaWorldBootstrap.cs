using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class DivaWorldBootstrap : MonoBehaviour
{
    Transform player; CharacterController controller; Camera cam; TouchStick stick;
    string startupError; float ySpeed; Transform leftArm,rightArm,leftLeg,rightLeg; float walkClock;
    Material grass,road,tile,tile2,stone,glass,wall1,wall2,wall3,roof,wood,green,bark,pink,skin,hair,metal,gold,shopPoster;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){ if(FindObjectOfType<DivaWorldBootstrap>()==null) new GameObject("Diva Runtime").AddComponent<DivaWorldBootstrap>(); }

    void Start(){
        try{
            Application.targetFrameRate=60; Screen.orientation=ScreenOrientation.LandscapeLeft;
            grass=M(new Color(.28f,.4f,.25f)); road=M(new Color(.16f,.17f,.18f));
            tile=M(new Color(.67f,.61f,.53f)); tile2=M(new Color(.76f,.69f,.6f)); stone=M(new Color(.84f,.8f,.7f));
            glass=M(new Color(.18f,.37f,.43f),.4f); wall1=M(new Color(.8f,.68f,.53f)); wall2=M(new Color(.78f,.48f,.34f));
            wall3=M(new Color(.49f,.57f,.47f)); roof=M(new Color(.29f,.22f,.19f)); wood=M(new Color(.24f,.12f,.07f));
            green=M(new Color(.12f,.29f,.13f)); bark=M(new Color(.25f,.15f,.09f)); pink=M(new Color(.83f,.13f,.4f));
            skin=M(new Color(.78f,.55f,.4f)); hair=M(new Color(.09f,.055f,.045f)); metal=M(new Color(.13f,.15f,.17f),.55f); gold=M(new Color(.84f,.64f,.29f));
            BuildCity(); BuildPlayer(); BuildCamera(); BuildUI();
        }catch(Exception e){startupError=e.GetType().Name+": "+e.Message;Debug.LogError(startupError+"\n"+e.StackTrace);}
    }
    Material M(Color c,float smooth=.15f){
        Shader s=Shader.Find("Standard"); if(s==null)s=Shader.Find("Universal Render Pipeline/Lit");
        if(s==null)s=Shader.Find("Unlit/Color"); if(s==null)throw new Exception("Shader bulunamadi");
        Material m=new Material(s);m.color=c;if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",smooth);return m;
    }
    GameObject B(string n,Vector3 p,Vector3 s,Material m,Transform parent=null){
        GameObject o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=n;o.transform.SetParent(parent,false);
        o.transform.position=p;o.transform.localScale=s;o.GetComponent<Renderer>().sharedMaterial=m;return o;
    }
    GameObject S(string n,Vector3 p,Vector3 s,Material m){
        GameObject o=GameObject.CreatePrimitive(PrimitiveType.Sphere);o.name=n;o.transform.position=p;o.transform.localScale=s;o.GetComponent<Renderer>().sharedMaterial=m;return o;
    }
    GameObject C(string n,Vector3 p,Vector3 s,Material m,Quaternion q){
        GameObject o=GameObject.CreatePrimitive(PrimitiveType.Cylinder);o.name=n;o.transform.position=p;o.transform.localScale=s;o.transform.rotation=q;o.GetComponent<Renderer>().sharedMaterial=m;return o;
    }
    void BuildCity(){
        // Continuous collider floor: the player can cross every road and sidewalk without falling through.
        B("Continuous ground",new Vector3(0,-.28f,0),new Vector3(120,.5f,120),grass);
        B("Town square",new Vector3(0,-.005f,0),new Vector3(48,.12f,66),tile);
        for(int z=-31;z<=31;z+=3)B("Paving joint",new Vector3(0,.061f,z),new Vector3(47,.012f,.045f),tile2);
        for(int x=-22;x<=22;x+=3)B("Paving joint",new Vector3(x,.062f,0),new Vector3(.045f,.012f,64),tile2);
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
        for(int side=-1;side<=1;side+=2)for(int i=0;i<5;i++)Shop(new Vector3(side*29,0,-26+i*13),side,walls[(i+(side==1?1:0))%4],i);
        for(int z=-25;z<=25;z+=10){
            Tree(new Vector3(-17,0,z));Tree(new Vector3(17,0,z+3));
            Bench(new Vector3(-11,0,z+3),0);Bench(new Vector3(11,0,z-2),180);
            Lamp(new Vector3(-21,0,z-3));Lamp(new Vector3(21,0,z+2));
        }
        Fountain(new Vector3(0,0,13)); Bicycle(new Vector3(5,0,-5));
        RenderSettings.ambientLight=new Color(.72f,.73f,.76f);RenderSettings.fog=true;
        RenderSettings.fogColor=new Color(.55f,.68f,.78f);RenderSettings.fogMode=FogMode.Linear;
        RenderSettings.fogStartDistance=70;RenderSettings.fogEndDistance=145;
        GameObject sun=new GameObject("Afternoon sun");Light l=sun.AddComponent<Light>();
        l.type=LightType.Directional;l.intensity=1.25f;sun.transform.rotation=Quaternion.Euler(48,-32,0);
    }
    void RoadMark(Vector3 p,Vector3 scale){var mark=B("Road marking",p,scale,stone);Destroy(mark.GetComponent<Collider>());}\n    void Shop(Vector3 p,int side,Material wall,int index){
        float inward=-side,fx=p.x+inward*4.56f;
        // Upper floors are solid; the ground floor is built from separate walls so the doorway is genuinely open.
        B("Upper apartment floors",p+Vector3.up*8.55f,new Vector3(9,6.9f,10),wall);
        B("Flat roof",p+Vector3.up*12.12f,new Vector3(9.2f,.28f,10.2f),roof);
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
        var display=B("Opaque shop display panel",new Vector3(fx+inward*.04f,1.75f,p.z+1.6f),new Vector3(.12f,2.75f,2.2f),index%2==0?pink:gold);
        Destroy(display.GetComponent<Collider>());
        var door=B("Shop door leaf",new Vector3(fx+inward*.12f,1.48f,p.z-2.55f),new Vector3(.12f,2.8f,1.42f),wood);
        Destroy(door.GetComponent<Collider>());
        B("Shop awning",new Vector3(fx+inward*.65f,3.55f,p.z),new Vector3(1.25f,.28f,8.2f),index%2==0?wall2:pink);
        for(int floor=0;floor<2;floor++)for(int w=-1;w<=1;w++){
            var win=B("Apartment window",new Vector3(fx,5.2f+floor*3.1f,p.z+w*2.8f),new Vector3(.15f,1.45f,1.7f),glass);
            Destroy(win.GetComponent<Collider>());
            B("Window sill",new Vector3(fx+inward*.12f,4.43f+floor*3.1f,p.z+w*2.8f),new Vector3(.28f,.12f,1.9f),stone);
        }
        B("Shop sign",new Vector3(fx+inward*.22f,3.95f,p.z+1.5f),new Vector3(.18f,.55f,3.7f),gold);
    }
    Material MakeShopPoster()
    {
        const int size=128;var tex=new Texture2D(size,size,TextureFormat.RGBA32,false);
        Color bg=new Color(.91f,.82f,.68f),shelf=new Color(.32f,.2f,.14f),pack1=new Color(.9f,.2f,.35f),pack2=new Color(.18f,.55f,.72f);
        for(int y=0;y<size;y++)for(int x=0;x<size;x++){
            Color color=bg;
            if(y<20)color=new Color(.72f,.13f,.3f);
            if(y>30&&y<42)color=shelf;
            if(y>76&&y<88)color=shelf;
            if((x>14&&x<34||x>48&&x<68||x>82&&x<102)&&((y>43&&y<72)||(y>89&&y<111)))
                color=((x/12+y/12)%2==0)?pack1:pack2;
            tex.SetPixel(x,y,color);
        }
        tex.Apply(false,true);
        var shader=Shader.Find("Unlit/Texture");if(shader==null)shader=Shader.Find("Unlit/Color");
        var material=new Material(shader);if(material.HasProperty("_MainTex"))material.mainTexture=tex;return material;
    }
    void Tree(Vector3 p){
        C("Tree trunk",p+Vector3.up*1.35f,new Vector3(.42f,1.35f,.42f),bark,Quaternion.identity);
        S("Tree crown",p+Vector3.up*3.25f,new Vector3(3.1f,3.4f,3.1f),green);
        S("Tree crown detail",p+new Vector3(.7f,3.7f,.3f),new Vector3(1.8f,2,1.8f),green);
    }
    void Bench(Vector3 p,float angle){
        GameObject root=new GameObject("Wooden park bench");root.transform.position=p;root.transform.rotation=Quaternion.Euler(0,angle,0);
        B("Seat",p+Vector3.up*.65f,new Vector3(2.5f,.16f,.65f),wood,root.transform);
        B("Backrest",p+new Vector3(0,1.15f,.28f),new Vector3(2.5f,.85f,.14f),wood,root.transform);
        for(int x=-1;x<=1;x+=2)B("Leg",p+new Vector3(x,.32f,0),new Vector3(.13f,.65f,.5f),metal,root.transform);
    }
    void Lamp(Vector3 p){
        C("Streetlight pole",p+Vector3.up*3,new Vector3(.12f,3,.12f),metal,Quaternion.identity);
        B("Streetlight arm",p+new Vector3(0,5.8f,.65f),new Vector3(.12f,.12f,1.35f),metal);
        S("Lamp",p+new Vector3(0,5.65f,1.25f),new Vector3(.48f,.22f,.48f),gold);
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
    void BuildPlayer(){
        GameObject root=new GameObject("Diva character");root.transform.position=new Vector3(0,.12f,-9);player=root.transform;
        controller=root.AddComponent<CharacterController>();controller.height=1.8f;controller.radius=.32f;
        controller.center=new Vector3(0,.9f,0);controller.stepOffset=.28f;controller.skinWidth=.06f;controller.minMoveDistance=0;
        GameObject body=GameObject.CreatePrimitive(PrimitiveType.Capsule);body.name="Diva outfit";
        body.transform.SetParent(root.transform,false);body.transform.localPosition=new Vector3(0,1.02f,0);
        body.transform.localScale=new Vector3(.58f,.57f,.38f);body.GetComponent<Renderer>().sharedMaterial=pink;Destroy(body.GetComponent<Collider>());
        GameObject head=S("Diva head",root.position+Vector3.up*1.78f,new Vector3(.43f,.48f,.42f),skin);
        head.transform.SetParent(root.transform,true);Destroy(head.GetComponent<Collider>());
        GameObject hairObj=S("Diva hair",root.position+Vector3.up*1.98f,new Vector3(.47f,.34f,.46f),hair);
        hairObj.transform.SetParent(root.transform,true);Destroy(hairObj.GetComponent<Collider>());
        for(int side=-1;side<=1;side+=2){
            GameObject arm=GameObject.CreatePrimitive(PrimitiveType.Capsule);arm.name=side<0?"Diva arm L":"Diva arm R";arm.transform.SetParent(root.transform,false);
            arm.transform.localPosition=new Vector3(side*.38f,1.02f,0);arm.transform.localScale=new Vector3(.16f,.42f,.16f);
            arm.GetComponent<Renderer>().sharedMaterial=skin;Destroy(arm.GetComponent<Collider>());if(side<0)leftArm=arm.transform;else rightArm=arm.transform;
            GameObject leg=GameObject.CreatePrimitive(PrimitiveType.Capsule);leg.name=side<0?"Diva leg L":"Diva leg R";leg.transform.SetParent(root.transform,false);
            leg.transform.localPosition=new Vector3(side*.16f,.38f,0);leg.transform.localScale=new Vector3(.19f,.43f,.19f);
            leg.GetComponent<Renderer>().sharedMaterial=metal;Destroy(leg.GetComponent<Collider>());if(side<0)leftLeg=leg.transform;else rightLeg=leg.transform;
        }
    }
    void BuildCamera(){
        GameObject go=new GameObject("Main Camera");go.tag="MainCamera";cam=go.AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.Skybox;cam.nearClipPlane=.1f;cam.farClipPlane=220;cam.fieldOfView=62;
        go.AddComponent<AudioListener>();CameraFollow f=go.AddComponent<CameraFollow>();f.target=player;f.Snap();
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
        RectTransform r=b.GetComponent<RectTransform>();r.anchorMin=Vector2.zero;r.anchorMax=Vector2.zero;r.pivot=Vector2.zero;
        r.anchoredPosition=new Vector2(55,48);r.sizeDelta=new Vector2(166,166);
        Image im=b.GetComponent<Image>();im.sprite=circle;im.color=new Color(.04f,.05f,.07f,.42f);
        GameObject h=new GameObject("Joystick thumb",typeof(Image));h.transform.SetParent(b.transform,false);
        RectTransform hr=h.GetComponent<RectTransform>();hr.anchorMin=hr.anchorMax=new Vector2(.5f,.5f);
        hr.pivot=new Vector2(.5f,.5f);hr.sizeDelta=new Vector2(64,64);
        Image hi=h.GetComponent<Image>();hi.sprite=circle;hi.color=new Color(.92f,.92f,.96f,.9f);
        stick=b.AddComponent<TouchStick>();stick.handle=hr;
    }
    void Update(){
        if(controller==null||stick==null||cam==null)return;
        Vector2 v=stick.Value;Vector3 f=cam.transform.forward;f.y=0;f.Normalize();
        Vector3 r=cam.transform.right;r.y=0;r.Normalize();Vector3 move=r*v.x+f*v.y;if(move.sqrMagnitude>1)move.Normalize();
        bool walking=move.sqrMagnitude>.025f;
        if(walking){player.rotation=Quaternion.Slerp(player.rotation,Quaternion.LookRotation(move),Time.deltaTime*11);walkClock+=Time.deltaTime*9f;}
        else walkClock=Mathf.Lerp(walkClock,0,Time.deltaTime*5f);
        float swing=walking?Mathf.Sin(walkClock)*32f:0f;
        if(leftLeg)leftLeg.localRotation=Quaternion.Euler(swing,0,0);
        if(rightLeg)rightLeg.localRotation=Quaternion.Euler(-swing,0,0);
        if(leftArm)leftArm.localRotation=Quaternion.Euler(-swing*.65f,0,0);
        if(rightArm)rightArm.localRotation=Quaternion.Euler(swing*.65f,0,0);
        if(controller.isGrounded)ySpeed=-1.5f;else ySpeed-=22*Time.deltaTime;
        controller.Move((move*4.6f+Vector3.up*ySpeed)*Time.deltaTime);
    }
    void OnGUI(){if(string.IsNullOrEmpty(startupError))return;GUI.color=new Color(.08f,.08f,.1f,.96f);GUI.Box(new Rect(12,12,Screen.width-24,Screen.height-24),"");GUI.color=Color.white;GUI.Label(new Rect(28,28,Screen.width-56,Screen.height-56),startupError);}
}
public class CameraFollow:MonoBehaviour{
    public Transform target;Vector3 offset=new Vector3(0,5,-7.8f);
    public void Snap(){if(target==null)return;transform.position=target.position+offset;transform.LookAt(target.position+Vector3.up*1.1f);}
    void LateUpdate(){if(target==null)return;transform.position=Vector3.Lerp(transform.position,target.position+offset,Time.deltaTime*6);transform.LookAt(target.position+Vector3.up*1.05f);}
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
        handle.anchoredPosition=Value*Radius;
    }
    public void OnPointerUp(PointerEventData e){if(e.pointerId!=pointer)return;pointer=int.MinValue;Value=Vector2.zero;handle.anchoredPosition=Vector2.zero;}
}