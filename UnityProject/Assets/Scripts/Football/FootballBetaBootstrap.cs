using System.Collections.Generic;
using UnityEngine;

public sealed class FootballBetaBootstrap : MonoBehaviour
{
    const float Length = 82f, Width = 52f, GoalHalf = 3.66f;
    readonly List<FootballPlayerAI> players = new List<FootballPlayerAI>();
    Transform ball;
    Rigidbody ballBody;
    int blueScore, redScore;
    float resetDelay;
    bool drawing;
    FootballPlayerAI drawingPlayer;
    readonly List<Vector3> drawnPath = new List<Vector3>();
    LineRenderer pathLine;
    Material grass, stripe, white, ballMaterial;
    Texture2D uiDarkTexture, uiBlueTexture, uiRedTexture;

    void Start()
    {
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        Application.targetFrameRate = 60;
        grass = Mat(new Color(.12f,.38f,.18f));
        stripe = Mat(new Color(.15f,.43f,.21f));
        white = Mat(new Color(.94f,.95f,.88f));
        ballMaterial = Mat(new Color(.97f,.97f,.92f));
        BuildLight();
        BuildPitch();
        BuildGoals();
        BuildBall();
        BuildTeams();
        BuildCamera();
        BuildPathDrawing();
        Debug.Log("Football beta running. Autonomous players: " + players.Count);
    }

    Material Mat(Color c)
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("Standard");
        Material m = new Material(s); m.color = c; return m;
    }

    void BuildLight()
    {
        RenderSettings.ambientLight = new Color(.62f,.67f,.72f);
        GameObject sun = new GameObject("Sun");
        sun.transform.rotation = Quaternion.Euler(48,-28,0);
        Light l = sun.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.25f;
    }

    void BuildPitch()
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Plane);
        g.name = "Football Pitch"; g.transform.localScale = new Vector3(Width/10f,1,Length/10f);
        g.GetComponent<Renderer>().sharedMaterial = grass;
        for (int i=0;i<8;i++)
        {
            GameObject s=GameObject.CreatePrimitive(PrimitiveType.Cube);
            s.name="Mowed Stripe"; s.transform.position=new Vector3(0,.012f,-Length*.44f+i*(Length*.88f/7f));
            s.transform.localScale=new Vector3(Width-.2f,.012f,Length*.055f);
            s.GetComponent<Renderer>().sharedMaterial=stripe; Destroy(s.GetComponent<Collider>());
        }
        Line("Left Touchline",new Vector3(-Width/2,.035f,0),new Vector3(.12f,.025f,Length));
        Line("Right Touchline",new Vector3(Width/2,.035f,0),new Vector3(.12f,.025f,Length));
        Line("North Goal Line",new Vector3(0,.035f,Length/2),new Vector3(Width,.025f,.12f));
        Line("South Goal Line",new Vector3(0,.035f,-Length/2),new Vector3(Width,.025f,.12f));
        Line("Halfway Line",new Vector3(0,.035f,0),new Vector3(Width,.025f,.12f));
        // Regulation-style penalty areas and six-yard boxes scaled to this pitch.
        Line("North Penalty Line",new Vector3(0,.035f,Length/2-16.5f),new Vector3(40.3f,.025f,.12f));
        Line("South Penalty Line",new Vector3(0,.035f,-Length/2+16.5f),new Vector3(40.3f,.025f,.12f));
        Line("North Box Left",new Vector3(-20.15f,.035f,Length/2-8.25f),new Vector3(.12f,.025f,16.5f));
        Line("North Box Right",new Vector3(20.15f,.035f,Length/2-8.25f),new Vector3(.12f,.025f,16.5f));
        Line("South Box Left",new Vector3(-20.15f,.035f,-Length/2+8.25f),new Vector3(.12f,.025f,16.5f));
        Line("South Box Right",new Vector3(20.15f,.035f,-Length/2+8.25f),new Vector3(.12f,.025f,16.5f));
        Line("North Goal Area Line",new Vector3(0,.035f,Length/2-5.5f),new Vector3(18.32f,.025f,.12f));
        Line("South Goal Area Line",new Vector3(0,.035f,-Length/2+5.5f),new Vector3(18.32f,.025f,.12f));
        Line("North Goal Area Left",new Vector3(-9.16f,.035f,Length/2-2.75f),new Vector3(.12f,.025f,5.5f));
        Line("North Goal Area Right",new Vector3(9.16f,.035f,Length/2-2.75f),new Vector3(.12f,.025f,5.5f));
        Line("South Goal Area Left",new Vector3(-9.16f,.035f,-Length/2+2.75f),new Vector3(.12f,.025f,5.5f));
        Line("South Goal Area Right",new Vector3(9.16f,.035f,-Length/2+2.75f),new Vector3(.12f,.025f,5.5f));
        Spot(new Vector3(0,.05f,Length/2-11f));
        Spot(new Vector3(0,.05f,-Length/2+11f));
        Circle();
    }

    void Line(string n,Vector3 p,Vector3 s)
    {
        GameObject o=GameObject.CreatePrimitive(PrimitiveType.Cube); o.name=n;
        o.transform.position=p; o.transform.localScale=s; o.GetComponent<Renderer>().sharedMaterial=white;
        Destroy(o.GetComponent<Collider>());
    }

    void Spot(Vector3 position)
    {
        GameObject o=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        o.name="Penalty Spot"; o.transform.position=position;
        o.transform.localScale=new Vector3(.28f,.025f,.28f);
        o.GetComponent<Renderer>().sharedMaterial=white;
        Destroy(o.GetComponent<Collider>());
    }

    void Circle()
    {
        const int count=64; const float radius=9f;
        for(int i=0;i<count;i++)
        {
            float a=i*Mathf.PI*2/count,b=(i+1)*Mathf.PI*2/count;
            Vector3 p=new Vector3(Mathf.Cos(a)*radius,.045f,Mathf.Sin(a)*radius);
            Vector3 q=new Vector3(Mathf.Cos(b)*radius,.045f,Mathf.Sin(b)*radius);
            GameObject o=GameObject.CreatePrimitive(PrimitiveType.Cube); o.name="Center Circle";
            o.transform.position=(p+q)*.5f; o.transform.rotation=Quaternion.LookRotation(q-p);
            o.transform.localScale=new Vector3(.10f,.025f,Vector3.Distance(p,q));
            o.GetComponent<Renderer>().sharedMaterial=white; Destroy(o.GetComponent<Collider>());
        }
    }

    void BuildGoals(){ Goal(1); Goal(-1); }
    void Goal(int d)
    {
        float z=d*(Length/2+.1f), back=z+d*2.2f;
        Bar("Crossbar",new Vector3(0,2.44f,z),new Vector3(GoalHalf*2,.14f,.14f));
        Bar("Left Post",new Vector3(-GoalHalf,1.22f,z),new Vector3(.14f,2.44f,.14f));
        Bar("Right Post",new Vector3(GoalHalf,1.22f,z),new Vector3(.14f,2.44f,.14f));
        Bar("Net Back",new Vector3(0,1.22f,back),new Vector3(GoalHalf*2,2.44f,.08f));
        Bar("Net Top",new Vector3(0,2.44f,(z+back)*.5f),new Vector3(GoalHalf*2,.08f,2.2f));
        Bar("Net Left",new Vector3(-GoalHalf,1.22f,(z+back)*.5f),new Vector3(.08f,2.44f,2.2f));
        Bar("Net Right",new Vector3(GoalHalf,1.22f,(z+back)*.5f),new Vector3(.08f,2.44f,2.2f));
    }
    void Bar(string n,Vector3 p,Vector3 s)
    {
        GameObject o=GameObject.CreatePrimitive(PrimitiveType.Cube); o.name=n;
        o.transform.position=p; o.transform.localScale=s; o.GetComponent<Renderer>().sharedMaterial=white;
    }

    void BuildBall()
    {
        GameObject ballPrefab=Resources.Load<GameObject>("FootballPlayers/ClassicSoccerBall");
        GameObject o=ballPrefab!=null?Instantiate(ballPrefab):GameObject.CreatePrimitive(PrimitiveType.Sphere);
        o.name="Independent Football";
        o.transform.position=new Vector3(0,.24f,0); o.transform.localScale=Vector3.one*(ballPrefab!=null?.23f:.44f);
        if(o.GetComponent<Collider>()==null)o.AddComponent<SphereCollider>();
        Renderer ballRenderer=o.GetComponentInChildren<Renderer>();
        if(ballRenderer!=null&&ballPrefab==null)ballRenderer.sharedMaterial=ballMaterial;
        ballBody=o.AddComponent<Rigidbody>(); ballBody.mass=.43f; ballBody.drag=.08f; ballBody.angularDrag=.08f;
        ballBody.interpolation=RigidbodyInterpolation.Interpolate;
        ballBody.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        ball=o.transform;
    }

    void BuildTeams()
    {
        // 4-3-3 formation: goalkeeper, four defenders, three midfielders, three forwards.
        Vector3[] blue={
            new Vector3(0,0,-37),
            new Vector3(-18,0,-25),new Vector3(-6,0,-27),new Vector3(6,0,-27),new Vector3(18,0,-25),
            new Vector3(-13,0,-8),new Vector3(0,0,-11),new Vector3(13,0,-8),
            new Vector3(-13,0,13),new Vector3(0,0,17),new Vector3(13,0,13)};
        Vector3[] red={
            new Vector3(0,0,37),
            new Vector3(-18,0,25),new Vector3(-6,0,27),new Vector3(6,0,27),new Vector3(18,0,25),
            new Vector3(-13,0,8),new Vector3(0,0,11),new Vector3(13,0,8),
            new Vector3(-13,0,-13),new Vector3(0,0,-17),new Vector3(13,0,-13)};
        for(int i=0;i<blue.Length;i++) AddPlayer(0,i,blue[i],Vector3.forward);
        for(int i=0;i<red.Length;i++) AddPlayer(1,i,red[i],Vector3.back);
        FootballPlayerAI[] all=players.ToArray();
        foreach(FootballPlayerAI p in players) p.Initialize(ball,ballBody,all,Length,GoalHalf);
    }

    void AddPlayer(int team,int index,Vector3 pos,Vector3 facing)
    {
        GameObject root=new GameObject((team==0?"Blue":"Red")+" Player "+(index+1));
        root.transform.position=pos; root.transform.rotation=Quaternion.LookRotation(facing);
        GameObject marker=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        marker.name="Team Marker"; marker.transform.SetParent(root.transform,false);
        marker.transform.localPosition=new Vector3(0,.035f,0); marker.transform.localScale=new Vector3(.78f,.035f,.78f);
        marker.GetComponent<Renderer>().sharedMaterial=Mat(team==0?new Color(.12f,.36f,.95f):new Color(.88f,.12f,.10f));
        Destroy(marker.GetComponent<Collider>());

        GameObject modelPrefab=LoadModel();
        if(modelPrefab!=null)
        {
            GameObject model=Instantiate(modelPrefab);
            bool soccerMesh=modelPrefab.name=="SoccerPlayerCharacter";
            model.name="Footballer"; model.transform.SetParent(root.transform,false);
            model.transform.localPosition=new Vector3(0,.02f,0); model.transform.localRotation=Quaternion.identity;
            model.transform.localScale=Vector3.one;
            if(soccerMesh)
            {
                MaterialPropertyBlock block=new MaterialPropertyBlock();
                Color kit=team==0?new Color(.12f,.32f,.95f):new Color(.88f,.10f,.09f);
                foreach(Renderer r in model.GetComponentsInChildren<Renderer>())
                {
                    r.GetPropertyBlock(block); block.SetColor("_BaseColor",kit); block.SetColor("_Color",kit); r.SetPropertyBlock(block);
                }
            }
            ApplyKitColor(model,team);
            FootballRigAnimation rig=model.AddComponent<FootballRigAnimation>();
            rig.Initialize(model.transform);
            FootballProceduralAnimator procedural=model.AddComponent<FootballProceduralAnimator>();
            procedural.Initialize(model.transform);
        }
        else Debug.LogError("No character model. Add animated football FBX files to Assets/Resources/FootballPlayers.");

        CapsuleCollider c=root.AddComponent<CapsuleCollider>(); c.height=1.8f; c.radius=.32f;
        c.center=new Vector3(0,.9f,0); c.isTrigger=true;
        FootballPlayerAI ai=root.AddComponent<FootballPlayerAI>(); ai.Setup(team,index); players.Add(ai);
    }

    void ApplyKitColor(GameObject model,int team)
    {
        Color kit=team==0?new Color(.08f,.24f,.82f):new Color(.78f,.07f,.06f);
        foreach(Renderer renderer in model.GetComponentsInChildren<Renderer>())
        {
            if(renderer==null)continue;
            string materialName=renderer.sharedMaterial!=null?renderer.sharedMaterial.name.ToLowerInvariant():"";
            if(!(materialName.Contains("shirt")||materialName.Contains("top")||
                 materialName.Contains("jersey")||materialName.Contains("torso")||
                 materialName.Contains("clothes")))continue;
            MaterialPropertyBlock block=new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor",kit);
            block.SetColor("_Color",kit);
            renderer.SetPropertyBlock(block);
        }
    }

    GameObject LoadModel()
    {
        // Prefer the rigged character so the animation fallback can drive its humanoid bones.
        GameObject[] candidates=Resources.LoadAll<GameObject>("Kenney/Models");
        GameObject preferred=Resources.Load<GameObject>("Kenney/Models/character-medium");
        if(preferred!=null && HasHumanoidRig(preferred))return preferred;
        foreach(GameObject candidate in candidates)
            if(candidate!=null && HasHumanoidRig(candidate))return candidate;
        // Use the imported footballer mesh only as a visual fallback; it is never generated from primitives.
        return Resources.Load<GameObject>("FootballPlayers/SoccerPlayerCharacter");
    }

    bool HasHumanoidRig(GameObject prefab)
    {
        Animator a=prefab.GetComponentInChildren<Animator>();
        return a!=null && a.avatar!=null && a.avatar.isValid && a.avatar.isHuman;
    }

    void LoadClips(Animation a)
    {
        a.playAutomatically=false; a.wrapMode=WrapMode.Loop;
        AnimationClip[] clips=Resources.LoadAll<AnimationClip>("FootballPlayers");
        if(clips.Length==0)clips=Resources.LoadAll<AnimationClip>("Kenney/Animations");
        bool idle=false;
        foreach(AnimationClip clip in clips)
        {
            if(clip==null)continue;
            string key=clip.name.ToLowerInvariant(); a.AddClip(clip,key);
            if(key.Contains("idle")||key.Contains("stand"))idle=true;
        }
        if(!idle&&clips.Length>0&&clips[0]!=null)a.AddClip(clips[0],"idle");
    }

    void BuildCamera()
    {
        GameObject o=new GameObject("Match Camera"); Camera c=o.AddComponent<Camera>();
        c.tag="MainCamera"; c.fieldOfView=48; o.transform.position=new Vector3(0,48,-61);
        o.transform.rotation=Quaternion.Euler(39,0,0); o.AddComponent<AudioListener>();
        FootballMatchCamera follow=o.AddComponent<FootballMatchCamera>();
        follow.Initialize(ball);
    }

    void Update()
    {
        HandlePathDrawing();
        if(resetDelay>0){resetDelay-=Time.deltaTime;if(resetDelay<=0)ResetBall();return;}
        if(ball==null)return;
        if(ball.position.z>Length/2+1.5f&&Mathf.Abs(ball.position.x)<GoalHalf){blueScore++;resetDelay=1.6f;}
        else if(ball.position.z< -Length/2-1.5f&&Mathf.Abs(ball.position.x)<GoalHalf){redScore++;resetDelay=1.6f;}
        else if(Mathf.Abs(ball.position.x)>Width/2+4||Mathf.Abs(ball.position.z)>Length/2+8)resetDelay=1f;
    }

    void BuildPathDrawing()
    {
        GameObject lineObject = new GameObject("Touch Draw Path");
        pathLine = lineObject.AddComponent<LineRenderer>();
        pathLine.positionCount = 0;
        pathLine.startWidth = .22f; pathLine.endWidth = .12f;
        pathLine.material = new Material(Shader.Find("Sprites/Default"));
        pathLine.startColor = new Color(1f,.86f,.12f,1f);
        pathLine.endColor = new Color(1f,.55f,.08f,1f);
        pathLine.useWorldSpace = true;
        pathLine.numCapVertices = 4; pathLine.numCornerVertices = 3;
    }

    bool ScreenToPitch(Vector2 screen, out Vector3 point)
    {
        point = Vector3.zero;
        Camera cam = Camera.main;
        if (cam == null) return false;
        Ray ray = cam.ScreenPointToRay(screen);
        Plane ground = new Plane(Vector3.up, Vector3.zero);
        float enter;
        if (!ground.Raycast(ray, out enter)) return false;
        point = ray.GetPoint(enter); point.y = .12f;
        return Mathf.Abs(point.x) <= Width*.5f && Mathf.Abs(point.z) <= Length*.5f;
    }

    void HandlePathDrawing()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Vector3 start;
            if (ScreenToPitch(Input.mousePosition, out start))
            {
                drawingPlayer = null; float nearest = 8f;
                foreach (FootballPlayerAI p in players)
                {
                    if (p.Team != 0) continue;
                    float d = Vector3.Distance(p.transform.position, start);
                    if (d < nearest) { nearest = d; drawingPlayer = p; }
                }
                if (drawingPlayer != null)
                {
                    drawing = true; drawnPath.Clear();
                    drawnPath.Add(drawingPlayer.transform.position + Vector3.up*.12f);
                    drawnPath.Add(start); pathLine.positionCount = drawnPath.Count;
                    pathLine.SetPositions(drawnPath.ToArray());
                }
            }
        }
        if (drawing && Input.GetMouseButton(0))
        {
            Vector3 point;
            if (ScreenToPitch(Input.mousePosition, out point))
            {
                if (drawnPath.Count == 0 || Vector3.Distance(drawnPath[drawnPath.Count-1],point) > .65f)
                {
                    drawnPath.Add(point); pathLine.positionCount=drawnPath.Count;
                    pathLine.SetPositions(drawnPath.ToArray());
                }
            }
        }
        if (drawing && Input.GetMouseButtonUp(0))
        {
            drawing = false;
            if (drawingPlayer != null && drawnPath.Count > 1)
                drawingPlayer.SetCommandPath(drawnPath);
            drawingPlayer = null;
        }
    }

    void ResetBall()
    {
        ballBody.velocity=Vector3.zero; ballBody.angularVelocity=Vector3.zero;
        ball.position=new Vector3(0,.24f,0);
        foreach(FootballPlayerAI p in players)p.ResetFormation();
        resetDelay=0;
    }

    Texture2D MakeUiTexture(Color color)
    {
        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.SetPixel(0, 0, color); texture.Apply(); return texture;
    }

    void OnGUI()
    {
        // Broadcast-style scoreboard: team colors, custom crests and a prominent score.
        float scale = Mathf.Clamp(Screen.height / 720f, .72f, 1.35f);
        float panelW = 430f * scale, panelH = 76f * scale;
        float x = (Screen.width - panelW) * .5f, y = 13f * scale;
        GUI.depth = -10;
        if (uiDarkTexture == null) uiDarkTexture = MakeUiTexture(new Color(.025f,.045f,.085f,.94f));
        if (uiBlueTexture == null) uiBlueTexture = MakeUiTexture(new Color(.08f,.30f,.95f,1f));
        if (uiRedTexture == null) uiRedTexture = MakeUiTexture(new Color(.86f,.10f,.12f,1f));
        GUIStyle panel = new GUIStyle(GUI.skin.box);
        panel.normal.background = uiDarkTexture;
        panel.border = new RectOffset(12,12,12,12);
        GUI.Box(new Rect(x,y,panelW,panelH), GUIContent.none, panel);

        GUIStyle teamName = new GUIStyle(GUI.skin.label);
        teamName.fontSize = Mathf.RoundToInt(15f*scale);
        teamName.fontStyle = FontStyle.Bold;
        teamName.alignment = TextAnchor.MiddleCenter;
        teamName.normal.textColor = Color.white;

        GUIStyle score = new GUIStyle(GUI.skin.label);
        score.fontSize = Mathf.RoundToInt(35f*scale);
        score.fontStyle = FontStyle.Bold;
        score.alignment = TextAnchor.MiddleCenter;
        score.normal.textColor = Color.white;

        GUIStyle crest = new GUIStyle(GUI.skin.box);
        crest.fontSize = Mathf.RoundToInt(22f*scale);
        crest.fontStyle = FontStyle.Bold;
        crest.alignment = TextAnchor.MiddleCenter;
        crest.normal.background = uiBlueTexture;
        crest.normal.textColor = Color.white;
        GUI.Box(new Rect(x+17f*scale,y+12f*scale,52f*scale,52f*scale),"★",crest);
        crest.normal.background = uiRedTexture;
        GUI.Box(new Rect(x+panelW-69f*scale,y+12f*scale,52f*scale,52f*scale),"★",crest);

        teamName.alignment = TextAnchor.MiddleLeft;
        GUI.Label(new Rect(x+78f*scale,y+8f*scale,100f*scale,26f*scale),"MAVİLER",teamName);
        teamName.alignment = TextAnchor.MiddleRight;
        GUI.Label(new Rect(x+panelW-178f*scale,y+8f*scale,100f*scale,26f*scale),"KIRMIZILAR",teamName);
        score.fontSize = Mathf.RoundToInt(35f*scale);
        GUI.Label(new Rect(x+145f*scale,y+13f*scale,140f*scale,49f*scale),blueScore+"  :  "+redScore,score);

        GUIStyle hint = new GUIStyle(GUI.skin.label);
        hint.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height/42f),13,22);
        hint.fontStyle = FontStyle.Bold;
        hint.alignment = TextAnchor.MiddleCenter;
        hint.normal.textColor = new Color(1f,1f,1f,.95f);
        GUI.Label(new Rect(0,Screen.height-48,Screen.width,38),"MAVİ OYUNCUYU SEÇ  •  PARMAĞINLA YOL ÇİZ",hint);
    }
}

public sealed class FootballPlayerAI : MonoBehaviour
{
    int team,index;
    Transform ball;
    Rigidbody ballBody;
    FootballPlayerAI[] all;
    float length,goalHalf,cooldown;
    FootballRigAnimation rigAnimation;
    FootballProceduralAnimator procedural;

    readonly List<Vector3> commandPath = new List<Vector3>();
    int commandIndex;
    Vector3 commandDestination;
    bool commandShot, commandPass;
    FootballPlayerAI commandReceiver;
    public int Team { get { return team; } }
    public void Setup(int t,int i){team=t;index=i;}
    public void SetCommandPath(List<Vector3> path)
    {
        commandPath.Clear(); commandPath.AddRange(path); commandIndex = 1;
        commandShot=false; commandPass=false; commandReceiver=null;
        if(path==null||path.Count<2)return;
        commandDestination=path[path.Count-1]; commandDestination.y=0;
        float goalZ=team==0?length*.5f:-length*.5f;
        if(Mathf.Abs(goalZ-commandDestination.z)<19f && Mathf.Abs(commandDestination.x)<goalHalf*3.5f)
        {
            commandShot=true;
            return;
        }
        float best=6.5f;
        foreach(FootballPlayerAI p in all)
        {
            if(p==null||p==this||p.team!=team)continue;
            float d=Vector3.Distance(p.transform.position,commandDestination);
            if(d<best){best=d;commandReceiver=p;}
        }
        commandPass=commandReceiver!=null;
    }
    public void Initialize(Transform b,Rigidbody rb,FootballPlayerAI[] group,float fieldLength,float goalWidth)
    {
        ball=b;ballBody=rb;all=group;length=fieldLength;goalHalf=goalWidth;
        rigAnimation=GetComponentInChildren<FootballRigAnimation>();
        procedural=GetComponentInChildren<FootballProceduralAnimator>();
    }

    void Update()
    {
        if(ball==null||ballBody==null||all==null)return;
        cooldown-=Time.deltaTime;
        if (commandIndex < commandPath.Count)
        {
            Vector3 waypoint = commandPath[commandIndex]; waypoint.y = 0;
            Vector3 toWaypoint = waypoint-transform.position; toWaypoint.y=0;
            transform.position = Vector3.MoveTowards(transform.position, waypoint, 6.5f*Time.deltaTime);
            if (toWaypoint.sqrMagnitude > .02f)
                transform.rotation = Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(toWaypoint),10*Time.deltaTime);
            Animate(true);
            if (toWaypoint.magnitude < .65f) commandIndex++;
            if (commandIndex >= commandPath.Count)
            {
                commandPath.Clear(); commandIndex=0;
                if (Vector3.Distance(transform.position,ball.position)<2.1f && cooldown<=0)
                {
                    if(commandShot) KickTo(new Vector3(0,0,team==0?length*.5f:-length*.5f),10.5f,true);
                    else if(commandPass && commandReceiver!=null) KickTo(commandReceiver.transform.position,6.8f,false);
                    else if(commandDestination.sqrMagnitude>0.01f) KickTo(commandDestination,5.8f,false);
                    commandShot=false; commandPass=false; commandReceiver=null;
                }
            }
            return;
        }
        bool chase=Nearest();
        Vector3 target=chase?ChasePoint():SupportPoint();target.y=0;
        Vector3 delta=target-transform.position;delta.y=0;
        float distance=delta.magnitude;
        if(distance>.15f)
        {
            transform.position=Vector3.MoveTowards(transform.position,target,(chase?5.8f:3.9f)*Time.deltaTime);
            Vector3 face=delta.normalized;
            if(chase&&Vector3.Distance(transform.position,ball.position)<5)
                face=new Vector3(ball.position.x-transform.position.x,0,ball.position.z-transform.position.z).normalized;
            if(face.sqrMagnitude>.01f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(face),9*Time.deltaTime);
        }
        Animate(distance>.45f);
        if(chase&&Vector3.Distance(transform.position,ball.position)<1.35f&&cooldown<=0)KickOrPass();
    }

    bool Nearest()
    {
        if(index==0)
        {
            float ownGoalZ=team==0?-length*.5f:length*.5f;
            if(Mathf.Abs(ball.position.z-ownGoalZ)>18f)return false;
        }
        float d=Vector3.Distance(transform.position,ball.position);
        foreach(FootballPlayerAI p in all)
            if(p!=null&&p!=this&&Vector3.Distance(p.transform.position,ball.position)<d-.15f)return false;
        return true;
    }

    Vector3 ChasePoint()
    {
        Vector3 v=ball.position-transform.position;v.y=0;
        Vector3 p=ball.position-v.normalized*.85f;
        return new Vector3(Mathf.Clamp(p.x,-goalHalf*4,goalHalf*4),0,Mathf.Clamp(p.z,-length*.48f,length*.48f));
    }

    Vector3 SupportPoint()
    {
        float sign=team==0?1f:-1f;
        if(index==0)
        {
            float ownGoal=-sign*(length*.5f-3.5f);
            return new Vector3(Mathf.Clamp(ball.position.x*.18f,-5f,5f),0,
                Mathf.Clamp(Mathf.Lerp(ownGoal,ball.position.z,.10f),ownGoal-1.5f,ownGoal+10f));
        }
        if(index<=4)
        {
            float[] lanes={-18f,-6f,6f,18f};
            return new Vector3(lanes[index-1]+ball.position.x*.10f,0,-sign*24f+ball.position.z*.08f);
        }
        if(index<=7)
        {
            float[] lanes={-13f,0f,13f};
            return new Vector3(lanes[index-5]+ball.position.x*.18f,0,-sign*7f+ball.position.z*.14f);
        }
        float[] forwards={-13f,0f,13f};
        return new Vector3(forwards[index-8]+ball.position.x*.12f,0,sign*15f+ball.position.z*.10f);
    }

    void KickOrPass()
    {
        Vector3 goal=new Vector3(0,0,team==0?length*.5f:-length*.5f);
        Vector3 toGoal=goal-ball.position;toGoal.y=0;
        FootballPlayerAI mate=ForwardMate(toGoal.normalized);
        bool shoot=toGoal.magnitude<25||mate==null||Random.value<.16f;
        Vector3 target=shoot?goal:mate.transform.position;
        KickTo(target,shoot?(toGoal.magnitude<15?10.5f:8.2f):6.2f,shoot);
    }

    void KickTo(Vector3 target,float power,bool shoot)
    {
        Vector3 dir=target-ball.position; dir.y=0;
        if(dir.sqrMagnitude<.01f)return;
        dir.Normalize();
        ballBody.velocity=new Vector3(ballBody.velocity.x*.15f,ballBody.velocity.y*.25f,ballBody.velocity.z*.15f);
        ballBody.AddForce(dir*power+Vector3.up*(shoot?1.4f:.45f),ForceMode.Impulse);
        cooldown=shoot?1.15f:.8f;
        if(rigAnimation!=null && rigAnimation.HasKickClip)rigAnimation.PlayKick();
        else if(procedural!=null)procedural.PlayKick();
    }

    FootballPlayerAI ForwardMate(Vector3 attack)
    {
        FootballPlayerAI best=null;float bestScore=-999;
        foreach(FootballPlayerAI p in all)
        {
            if(p==null||p==this||p.team!=team)continue;
            Vector3 off=p.transform.position-transform.position;
            float forward=Vector3.Dot(off.normalized,attack);
            float score=forward*10-off.magnitude*.08f;
            if(forward>.2f&&score>bestScore){bestScore=score;best=p;}
        }
        return best;
    }

    void Animate(bool moving)
    {
        if(rigAnimation!=null && rigAnimation.HasClips)rigAnimation.SetMoving(moving);
        else if(procedural!=null)procedural.Tick(moving);
    }

    public void ResetFormation()
    {
        float sign=team==0?1f:-1f;
        if(index==0){transform.position=new Vector3(0,0,-sign*(length*.5f-3.5f));return;}
        if(index<=4)
        {
            float[] x={-18f,-6f,6f,18f};
            transform.position=new Vector3(x[index-1],0,-sign*24f);return;
        }
        if(index<=7)
        {
            float[] x={-13f,0f,13f};
            transform.position=new Vector3(x[index-5],0,-sign*7f);return;
        }
        float[] xForward={-13f,0f,13f};
        transform.position=new Vector3(xForward[index-8],0,sign*15f);
    }
}

/// <summary>Fallback humanoid movement and kick motion for rigs without football clips.</summary>
public sealed class FootballProceduralAnimator : MonoBehaviour
{
    Transform root, leftLeg, rightLeg, leftLower, rightLower, leftArm, rightArm;
    Quaternion lLeg0,rLeg0,lLow0,rLow0,lArm0,rArm0;
    Vector3 rootPosition;
    float phase,kickTimer;

    public void Initialize(Transform modelRoot)
    {
        root=modelRoot; rootPosition=root.localPosition;
        Animator a=root.GetComponentInChildren<Animator>();
        if(a!=null && a.isHuman)
        {
            leftLeg=a.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            rightLeg=a.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            leftLower=a.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            rightLower=a.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            leftArm=a.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            rightArm=a.GetBoneTransform(HumanBodyBones.RightUpperArm);
        }
        lLeg0=Rot(leftLeg); rLeg0=Rot(rightLeg); lLow0=Rot(leftLower);
        rLow0=Rot(rightLower); lArm0=Rot(leftArm); rArm0=Rot(rightArm);
    }

    Quaternion Rot(Transform t){return t!=null?t.localRotation:Quaternion.identity;}
    public void PlayKick(){kickTimer=.38f;}

    public void Tick(bool moving)
    {
        if(root==null)return;
        phase+=Time.deltaTime*(moving?10f:2f);
        kickTimer=Mathf.Max(0,kickTimer-Time.deltaTime);
        float swing=moving?Mathf.Sin(phase)*30f:Mathf.Sin(phase)*1.5f;
        float kick=kickTimer>0?Mathf.Sin((.38f-kickTimer)/.38f*Mathf.PI)*65f:0f;
        if(leftLeg!=null)leftLeg.localRotation=lLeg0*Quaternion.Euler(swing+kick,0,0);
        if(rightLeg!=null)rightLeg.localRotation=rLeg0*Quaternion.Euler(-swing,0,0);
        if(leftLower!=null)leftLower.localRotation=lLow0*Quaternion.Euler(Mathf.Max(0,-swing)*.6f,0,0);
        if(rightLower!=null)rightLower.localRotation=rLow0*Quaternion.Euler(Mathf.Max(0,swing)*.6f,0,0);
        if(leftArm!=null)leftArm.localRotation=lArm0*Quaternion.Euler(-swing*.55f,0,0);
        if(rightArm!=null)rightArm.localRotation=rArm0*Quaternion.Euler(swing*.55f,0,0);
        float bounce=moving?Mathf.Abs(Mathf.Sin(phase*2f))*.05f:0f;
        root.localPosition=rootPosition+Vector3.up*bounce;
    }
}

/// <summary>Soft broadcast-style camera tracking that keeps the ball near the view center.</summary>
public sealed class FootballMatchCamera : MonoBehaviour
{
    Transform target;
    Vector3 velocity;
    Vector3 offset = new Vector3(0f,48f,-61f);
    public void Initialize(Transform ballTarget){target=ballTarget;}
    void LateUpdate()
    {
        if(target==null)return;
        Vector3 wanted=target.position+offset;
        wanted.x=Mathf.Clamp(wanted.x,-24f,24f);
        transform.position=Vector3.SmoothDamp(transform.position,wanted,ref velocity,.65f);
        transform.rotation=Quaternion.Euler(39f,0f,0f);
    }
}

/// <summary>Humanoid animation playback through Playables, with safe clip discovery and blending.</summary>
public sealed class FootballRigAnimation : MonoBehaviour
{
    Animator animator;
    UnityEngine.Playables.PlayableGraph graph;
    UnityEngine.Animations.AnimationMixerPlayable mixer;
    UnityEngine.Animations.AnimationClipPlayable idlePlayable, runPlayable, kickPlayable;
    AnimationClip idleClip, runClip, kickClip;
    float kickRemaining, blend;
    bool graphReady;
    public bool HasClips { get { return graphReady && (idleClip!=null || runClip!=null); } }
    public bool HasKickClip { get { return graphReady && kickClip!=null; } }

    public void Initialize(Transform modelRoot)
    {
        animator=modelRoot.GetComponentInChildren<Animator>();
        if(animator==null || animator.avatar==null || !animator.avatar.isValid || !animator.avatar.isHuman)return;
        AnimationClip[] clips=Resources.LoadAll<AnimationClip>("Kenney/Animations");
        if(clips==null || clips.Length==0)clips=Resources.LoadAll<AnimationClip>("FootballPlayers");
        foreach(AnimationClip clip in clips)
        {
            if(clip==null || clip.length<=0.01f)continue;
            string n=clip.name.ToLowerInvariant().Replace("_"," ").Replace("-"," ");
            if(idleClip==null && (n.Contains("idle")||n.Contains("stand")))idleClip=clip;
            if(runClip==null && (n.Contains("run")||n.Contains("walk")))runClip=clip;
            if(kickClip==null && (n.Contains("kick")||n.Contains("shoot")))kickClip=clip;
        }
        if(idleClip==null && clips.Length>0)idleClip=clips[0];
        if(runClip==null)runClip=idleClip;
        if(idleClip==null)return;
        animator.applyRootMotion=false;
        graph=UnityEngine.Playables.PlayableGraph.Create("Footballer Animation "+name);
        graph.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.GameTime);
        mixer=UnityEngine.Animations.AnimationMixerPlayable.Create(graph,3,true);
        idlePlayable=UnityEngine.Animations.AnimationClipPlayable.Create(graph,idleClip);
        runPlayable=UnityEngine.Animations.AnimationClipPlayable.Create(graph,runClip);
        graph.Connect(idlePlayable,0,mixer,0);
        graph.Connect(runPlayable,0,mixer,1);
        ((UnityEngine.Playables.Playable)mixer).SetInputWeight(0,1f); ((UnityEngine.Playables.Playable)mixer).SetInputWeight(1,0f); ((UnityEngine.Playables.Playable)mixer).SetInputWeight(2,0f);
        if(kickClip!=null)
        {
            kickPlayable=UnityEngine.Animations.AnimationClipPlayable.Create(graph,kickClip);
            kickPlayable.SetApplyFootIK(true);
            graph.Connect(kickPlayable,0,mixer,2);
        }
        var output=UnityEngine.Animations.AnimationPlayableOutput.Create(graph,"Footballer Output",animator);
        ((UnityEngine.Playables.PlayableOutput)output).SetSourcePlayable((UnityEngine.Playables.Playable)mixer);
        graph.Play(); graphReady=true;
    }

    public void SetMoving(bool moving)
    {
        if(!graphReady || kickRemaining>0)return;
        blend=Mathf.MoveTowards(blend,moving?1f:0f,Time.deltaTime*5f);
        ((UnityEngine.Playables.Playable)mixer).SetInputWeight(0,1f-blend);
        ((UnityEngine.Playables.Playable)mixer).SetInputWeight(1,blend);
    }

    public void PlayKick()
    {
        if(!graphReady || kickClip==null)return;
        ((UnityEngine.Playables.Playable)kickPlayable).SetTime(0);
        ((UnityEngine.Playables.Playable)kickPlayable).SetSpeed(1);
        kickRemaining=kickClip.length;
        ((UnityEngine.Playables.Playable)mixer).SetInputWeight(2,1f);
    }

    void Update()
    {
        if(!graphReady || kickRemaining<=0)return;
        kickRemaining-=Time.deltaTime;
        if(kickRemaining<=0)((UnityEngine.Playables.Playable)mixer).SetInputWeight(2,0f);
    }

    void OnDestroy()
    {
        if(graph.IsValid())graph.Destroy();
    }
}
