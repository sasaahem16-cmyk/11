using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MarkStone
{
    public enum CampaignMode { Menu, Select, Intro, Active, Pause, Map, Outro, Result, Defeat, Help, Credits }

    public sealed partial class CampaignGame : MonoBehaviour
    {
        sealed class UseTarget
        {
            public string caption;public Vector3 position;public float seconds;public Transform mesh;public bool done;
        }
        
        sealed class Checkpoint
        {
            public int objective,kills,shots,hits;public float seconds;public Vector3 position;public float yaw;
            public bool wire,cell,cameras,gate;public int intelMask,alarms;public bool reinforced; public string equipped;public List<string> inventory;public float health=100;public List<string> ammo;
        }
        public WorldArt Art {get;private set;}
        public LevelWorld World {get;private set;}
        public StonePlayer Player {get;private set;}
        public ScoutAPC Vehicle {get;private set;}
        public GameSound Sound {get;private set;}
        public GraphicsSettings Graphics {get;private set;}
        public float MouseSensitivity {get;private set;}=1f;
        public CampaignMode Mode {get;private set;}=CampaignMode.Menu;
        public bool IsPlaying => Mode==CampaignMode.Active;
        public bool CamerasOff {get;private set;}
        public MissionSpec Mission => data?.missions?[missionIndex];
        public ObjectiveSpec Objective => Mission!=null&&objectiveIndex<Mission.objectives.Length?Mission.objectives[objectiveIndex]:null;
        public MissionSpec[] Missions => data?.missions??Array.Empty<MissionSpec>();
        public int ObjectiveNumber=>objectiveIndex+1;
        public int Unlocked {get;private set;}=1;
        public int Kills {get;private set;}
        public int Shots {get;private set;}
        public int Hits {get;private set;}
        public float Elapsed {get;private set;}
        public bool Alarm => alert>0;
        public float HitFlash {get;private set;}
        public float KillFlash {get;private set;}
        public string Status {get;private set;}="";
        public string Prompt {get;private set;}="";
        public string HoldProgress => holdTarget!=null?$"{Mathf.Clamp(Mathf.RoundToInt(100*holding/Mathf.Max(.02f,holdTarget.seconds)),0,100)}%":"";
        public string Error {get;private set;}
        public DialogueLine StoryLine => story!=null&&line<story.Length?story[line]:null;
        public IReadOnlyList<Vector3> Markers => markerPositions;
        public const int IntelTotal=3;
        public int IntelFound=>intelTargets.Count(t=>t.done);
        public int AlarmsTriggered=>alarmsTriggered;
        public IReadOnlyList<Vector3> IntelMarkers=>intelTargets.Where(t=>!t.done).Select(t=>t.position).ToList();
        public int MissionScore=>Mathf.Max(0,1000+IntelFound*250+Kills*10+(Shots>0?Hits*300/Shots:150)+Mathf.Max(0,500-alarmsTriggered*100)-Mathf.Min(400,Mathf.RoundToInt(Elapsed*.5f)));
        public string MissionRank=>MissionScore>=1900?"S":MissionScore>=1650?"A":MissionScore>=1400?"B":"C";
        public string ObjectiveNote
        {
            get
            {
                if(Objective==null)return "";
                switch(Objective.kind)
                {
                    case "cell":return wire?"Use the wire on the cell lock":"Search the marked bunk for a wire";
                    case "eliminate":return $"{Mathf.Min(phaseKills,Objective.count)} / {Objective.count} guards";
                    case "collect":case "destroy":return $"{targets.Count(t=>t.done)} / {targets.Count} targets / {NearestMarker():0} m";
                    case "defend":return Player&&Vector3.Distance(Player.transform.position,phaseLocation)>=Objective.radius?
                        $"Return to the marked area / {Vector3.Distance(Player.transform.position,phaseLocation):0} m":
                        $"{Mathf.CeilToInt(defend)} s remaining / stay in the marked area";
                    case "vehicle":return Vehicle&&Vehicle.Driving?"Drive through the south gate":"Board the marked APC";
                    default:return markerPositions.Count>0?$"{Vector3.Distance(Player.transform.position,markerPositions[0]):0} m":"";
                }
            }
        }
        float NearestMarker()
        {
            if(!Player)return 0;
            float best=float.MaxValue;
            foreach(var marker in markerPositions)
            {
                if(Mathf.Abs(marker.x)>9000f)continue;
                best=Mathf.Min(best,Vector3.Distance(Player.transform.position,marker));
            }
            return best==float.MaxValue?0:best;
        }
        CampaignData data;Transform stage,objectiveArt,intelArt;Camera menuCamera;readonly List<PatrolGuard> guards=new List<PatrolGuard>();
        readonly List<SecurityView> cameras=new List<SecurityView>();readonly List<UseTarget> targets=new List<UseTarget>();
        readonly List<Vector3> markerPositions=new List<Vector3>();readonly List<(Transform marker,Vector3 basePos)> markerArt=new List<(Transform,Vector3)>();
        readonly List<UseTarget> intelTargets=new List<UseTarget>();readonly List<Transform> intelMarkerArt=new List<Transform>();int intelMask,alarmsTriggered;bool reinforcedThisMission;
        PatrolGuard boss; GuardModel sarah, storyMark, storyDamian; int missionIndex,objectiveIndex,phaseKills;float defend,holding,alert,noticeTime,noiseGate,storyTime;
        float ramCooldown,fpsWindow,defendWave,displayTimer;int fpsFrames;bool autoTuned;
        bool wire,cell;UseTarget holdTarget;Checkpoint checkpoint;DialogueLine[] story;int line;bool changing;
        Vector3 phaseLocation;public static System.Collections.Generic.IReadOnlyList<Vector3> SidePoints=>sidePoints;static readonly Vector3[] sidePoints={new Vector3(-29,0,12),new Vector3(29,0,20),new Vector3(-30,0,36),new Vector3(29,0,39),new Vector3(-20,0,-31),new Vector3(21,0,-32)};
        void Awake()
        {
            menuCamera=WorldArt.Group("Menu backing camera",transform,Vector3.zero).gameObject.AddComponent<Camera>();
            menuCamera.clearFlags=CameraClearFlags.SolidColor;menuCamera.backgroundColor=WorldArt.Hex(0x0a1118);
            menuCamera.cullingMask=0;menuCamera.depth=-100;menuCamera.allowHDR=false;menuCamera.allowMSAA=false;
            Graphics=new GraphicsSettings();MouseSensitivity=Mathf.Clamp(PlayerPrefs.GetFloat("MarkStone.Unity.MouseSensitivity",1f),.4f,2f);
            Sound=new GameSound(gameObject);Sound.Volume=PlayerPrefs.GetFloat("MarkStone.Unity.Volume",.81f);
            var asset=Resources.Load<TextAsset>("Campaign");
            if(asset==null){Error="Campaign.json is missing from Resources.";}
            else
            {
                try { data=JsonUtility.FromJson<CampaignData>(asset.text); }
                catch(ArgumentException) { Error="Campaign.json is not valid Unity JSON."; }
                if(Error==null&&!Valid(data))Error="Campaign data is incomplete or has an unsupported objective.";
            }
            Unlocked=Mathf.Clamp(PlayerPrefs.GetInt("MarkStone.Unity.Unlocked",1),1,20);
            gameObject.AddComponent<CampaignHUD>();SetMode(CampaignMode.Menu);
        }
        static bool Finite(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
        static bool Valid(CampaignData d)
        {
            if(d==null||d.missions==null||d.missions.Length!=20)return false;
            var allowed=new HashSet<string>{"cell","reach","interact","eliminate","collect","destroy","defend","vehicle","boss"};
            var openings=new HashSet<string>{"none","pistol","rifle","sniper","shotgun"};
            var layouts=new HashSet<string>{"prison","open","containers","airfield","convoy","village","train","tunnel","island","villa","hotel","bank","office","warehouse","factory","tower"};
            var items=new HashSet<string>{"","pistol","rifle","alarmOff"};
            return d.missions.Select((m,i)=>m!=null&&m.number==i+1&&!string.IsNullOrWhiteSpace(m.title)&&
                !string.IsNullOrWhiteSpace(m.biome)&&layouts.Contains(m.layout)&&openings.Contains(m.opening??"")&&
                Finite(m.extent)&&m.extent>=40&&m.extent<=120&&m.guardCount>=0&&m.guardCount<=40&&
                Finite(m.spawn.x)&&Finite(m.spawn.z)&&Mathf.Abs(m.spawn.x)<m.extent&&Mathf.Abs(m.spawn.z)<m.extent&&
                m.objectives!=null&&m.objectives.Length>=6&&
                m.objectives.All(o=>o!=null&&allowed.Contains(o.kind)&&!string.IsNullOrWhiteSpace(o.text)&&
                    items.Contains(o.item??"")&&o.count>=0&&o.count<=40&&((o.kind!="eliminate"&&o.kind!="collect"&&o.kind!="destroy")||o.count>=1)&&Finite(o.seconds)&&o.seconds>=0&&o.seconds<=300&&(o.kind!="defend"||o.seconds>0)&&
                    Finite(o.radius)&&o.radius>0&&o.radius<=20&&Finite(o.height)&&Mathf.Abs(o.height)<=20&&
                    (!o.hasAt||Finite(o.at.x)&&Finite(o.at.z)&&Mathf.Abs(o.at.x)<=m.extent&&Mathf.Abs(o.at.z)<=m.extent))&&
                !string.IsNullOrWhiteSpace(m.chapter)&&!string.IsNullOrWhiteSpace(m.evidence)&&!string.IsNullOrWhiteSpace(m.lead)&&
                m.intro!=null&&m.intro.Length>0&&m.intro.All(line=>line!=null&&!string.IsNullOrWhiteSpace(line.speaker)&&!string.IsNullOrWhiteSpace(line.text))&&
                m.outro!=null&&m.outro.Length>0&&m.outro.All(line=>line!=null&&!string.IsNullOrWhiteSpace(line.speaker)&&!string.IsNullOrWhiteSpace(line.text))).All(good=>good);
        }
        public void OpenSelector(){if(Error==null)SetMode(CampaignMode.Select);}
        public void OpenHelp()=>SetMode(CampaignMode.Help);
        public void OpenCredits()=>SetMode(CampaignMode.Credits);
        public void ReturnMenu(){ReleaseLevel();LicensedVisuals.ClearLoadedCaches();Resources.UnloadUnusedAssets();SetMode(CampaignMode.Menu);}
        public void CycleGraphics(){autoTuned=true;Graphics.Cycle();if(Player&&Player.Eye)Player.Eye.farClipPlane=Graphics.ViewDistance;ShowStatus("Graphics: "+Graphics.Label);}
        public void CycleMouseSensitivity(){MouseSensitivity=MouseSensitivity<.85f?1f:MouseSensitivity<1.2f?1.35f:.7f;PlayerPrefs.SetFloat("MarkStone.Unity.MouseSensitivity",MouseSensitivity);PlayerPrefs.Save();}
        public void CycleVolume(){float next=Sound.Volume>.75f?.45f:Sound.Volume>.3f?.12f:.81f;Sound.Volume=next;PlayerPrefs.SetFloat("MarkStone.Unity.Volume",next);PlayerPrefs.Save();}
        public void TogglePause(){if(Mode==CampaignMode.Active)SetMode(CampaignMode.Pause);else if(Mode==CampaignMode.Pause||Mode==CampaignMode.Map)SetMode(CampaignMode.Active);}
        public void ToggleMap(){if(Mode==CampaignMode.Active)SetMode(CampaignMode.Map);else if(Mode==CampaignMode.Map)SetMode(CampaignMode.Active);}
        public void Quit(){Application.Quit();}
        void SetMode(CampaignMode mode)
        {
            Mode=mode;Time.timeScale=mode==CampaignMode.Pause||mode==CampaignMode.Map?0f:1f;bool control=mode==CampaignMode.Active;
            Cursor.visible=!control;Cursor.lockState=control?CursorLockMode.Locked:CursorLockMode.None;
            if(!control){holdTarget=null;holding=0;Player?.Weapons?.ResetTransient();}
        }
        public void Begin(int number,bool skipIntro=false)
        {
            if(Error!=null||number<1||number>Unlocked||changing)return;
            StartLevel(number-1,skipIntro,null);
        }
        void StartLevel(int idx,bool skipIntro,Checkpoint restore)
        {
            // A failed stage construction must not leave every menu action
            // permanently blocked by the changing flag.
            try { StartLevelInner(idx,skipIntro,restore); }
            finally { changing=false; }
        }
        void StartLevelInner(int idx,bool skipIntro,Checkpoint restore)
        {
            changing=true;ReleaseLevel();SetMode(CampaignMode.Menu);missionIndex=idx;objectiveIndex=restore?.objective??0;
            Kills=restore?.kills??0;Shots=restore?.shots??0;Hits=restore?.hits??0;Elapsed=restore?.seconds??0;
            alert=0;noticeTime=0;noiseGate=0;Prompt="";Status="";HitFlash=0;KillFlash=0;ramCooldown=0;fpsWindow=0;fpsFrames=0;autoTuned=false;
            wire=restore?.wire??false;cell=restore?.cell??false;CamerasOff=restore?.cameras??false;intelMask=restore?.intelMask??0;alarmsTriggered=restore?.alarms??0;reinforcedThisMission=restore?.reinforced??false;
            stage=WorldArt.Group("Current mission",transform,Vector3.zero);Art=new WorldArt();World=new LevelWorld(Mission,Art,stage);Sound.Ambient(Mission.biome);
            if(cell)World.OpenCell();if(restore?.gate==true)World.OpenGate();
            Physics.SyncTransforms();
            Player=WorldArt.Group("Mark Stone",stage,Vector3.zero).gameObject.AddComponent<StonePlayer>();Player.SetUp(this,Art);
            if(menuCamera&&Player.Eye)menuCamera.enabled=false;
            if(restore!=null)
            {
                foreach(var item in restore.inventory)Player.Weapons.Give(item,false);if(restore.ammo!=null)foreach(var snap in restore.ammo)Player.Weapons.RestoreAmmo(snap);Player.Weapons.Equip(restore.equipped);Player.RestoreHealth(restore.health);
            }
            else
            {
                if(Mission.opening!="none")Player.Weapons.Give(Mission.opening);
                if(Mission.opening=="rifle")Player.Weapons.Give("pistol",false);
                if(new[]{7,13,17,20}.Contains(Mission.number))Player.Weapons.Give("sniper",false);
                if(new[]{4,8,15,18}.Contains(Mission.number))Player.Weapons.Give("shotgun",false);
            }
            var spawn=restore?.position??(Mission.number==1?Mission.spawn.At(.055f):FindFree(Mission.spawn.At(),14,.43f));
            Player.Reposition(spawn,restore?.yaw??(Mission.number==1?315:0));
            if(Mission.objectives.Any(o=>o.kind=="vehicle"))
            {
                Vehicle=WorldArt.Group("Scout APC",stage,Vector3.zero).gameObject.AddComponent<ScoutAPC>();
                Vehicle.Setup(this,FindVehicleBay(World.VehicleSpawn));
            }
            FieldWorks.Build(this,stage,spawn);
            stage.gameObject.AddComponent<SquadDirector>().Game=this;
            var rnd=new System.Random(9+Mission.number*341);
            for(int i=0;i<Mission.guardCount;i++)
            {
                float x=((float)rnd.NextDouble()*2-1)*52,z=-24+(float)rnd.NextDouble()*84;
                if(Mathf.Abs(x)<5)x=x<0?-11:11;
                if(Mission.number==1&&x<-10&&z<2)z+=25;
                var where=FindFree(new Vector3(x,0,z),6,.39f);
                var guard=WorldArt.Group("Patrol "+(i+1),stage,Vector3.zero).gameObject.AddComponent<PatrolGuard>();guard.Setup(this,where,i,false);guards.Add(guard);
            }
            if(Mission.objectives.Any(o=>o.kind=="boss"))
            {
                boss=WorldArt.Group("Damian Ross",stage,Vector3.zero).gameObject.AddComponent<PatrolGuard>();
                boss.Setup(this,FindFree(new Vector3(15,0,35),10,.48f),7,true);boss.gameObject.SetActive(Objective.kind=="boss");guards.Add(boss);
            }
            foreach(var pt in new[]{new Vector3(-8,3.6f,17),new Vector3(9,3.6f,26),new Vector3(26,3.6f,-6)})
                cameras.Add(new SecurityView(this,stage,pt,pt.x<0?28:188));
            if(Mission.number==14)sarah=Art.Licensed.SpawnCast(stage,"Sarah Hale");
            SetupIntel();SetupObjective();if(reinforcedThisMission)SpawnReinforcements(2);SaveCheckpoint();changing=false;
            if(skipIntro)StartPlaying();else SetStory(Mission.intro,false);
        }
        void ReleaseLevel()
        {
            if(stage){stage.gameObject.SetActive(false);Destroy(stage.gameObject);}
            if(Player&&Player.Eye){Player.Eye.gameObject.SetActive(false);Destroy(Player.Eye.gameObject);}
            Sound?.StopAmbient();World?.Release();Art?.Release();World=null;Art=null;stage=null;Player=null;Vehicle=null;boss=null;sarah=null;storyMark=null;storyDamian=null;
            cameras.Clear();guards.Clear();targets.Clear();markerPositions.Clear();markerArt.Clear();intelTargets.Clear();intelMarkerArt.Clear();objectiveArt=null;intelArt=null;checkpoint=null;
            RenderSettings.skybox=null;RenderSettings.fog=false;if(menuCamera)menuCamera.enabled=true;
        }
        Vector3 FindFree(Vector3 desired,float distance,float radius)
        {
            for(float ring=0;ring<=distance;ring+=.75f)
            {
                int steps=ring<.1f?1:16;
                for(int i=0;i<steps;i++)
                {
                    float a=i*Mathf.PI*2/steps; Vector3 p=desired+new Vector3(Mathf.Sin(a)*ring,0,Mathf.Cos(a)*ring);
                    if(Mathf.Abs(p.x)>World.Extent-3 || Mathf.Abs(p.z)>World.Extent-3)continue;
                    if(!Physics.Raycast(new Vector3(p.x,desired.y+1.48f,p.z),Vector3.down,out var ground,Mathf.Max(2.75f,desired.y+2.1f),StonePlayer.WorldMask,QueryTriggerInteraction.Ignore))continue;
                    if(ground.normal.y<.62f||ground.point.y<-.65f||ground.point.y>Mathf.Max(1.9f,desired.y+1.2f))continue;
                    p.y=ground.point.y+.058f;
                    if(Physics.CheckCapsule(p+Vector3.up*Mathf.Max(radius,.39f),p+Vector3.up*Mathf.Max(radius,1.42f),radius,
                        StonePlayer.WorldMask|(1<<StonePlayer.PlayerLayer)|(1<<StonePlayer.GuardLayer),QueryTriggerInteraction.Ignore))continue;
                    return p;
                }
            }
            return desired+Vector3.up*.09f;
        }
        Vector3 FindVehicleBay(Vector3 desired)
        {
            for(int r=0;r<=8;r++)for(int i=0;i<(r==0?1:16);i++)
            {
                float angle=i*Mathf.PI/8;
                var p=desired+new Vector3(Mathf.Sin(angle)*r,0,Mathf.Cos(angle)*r);
                if(ScoutAPC.TryGround(p,out var grounded)&&ScoutAPC.HasHullClearance(grounded,Quaternion.Euler(0,180,0)))return grounded;
            }
            Debug.LogError("[Mark Stone] No clear APC staging bay for mission "+Mission.number);
            return desired;
        }
        void SetupIntel()
        {
            intelArt=WorldArt.Group("Optional intel",stage,Vector3.zero);intelTargets.Clear();intelMarkerArt.Clear();
            // Three optional files per mission reward exploring the side
            // yards. They use the same proven side points as collect
            // objectives, never block the required route, and each one
            // restores a little health and reserve ammunition.
            for(int i=0;i<IntelTotal;i++)
            {
                Vector3 anchor=sidePoints[(Mission.number+i*2)%sidePoints.Length];
                Vector3 spot=FindFree(anchor,4,.38f)+Vector3.up*.57f;
                var tint=WorldArt.Hex(0x63c7c9);
                Art.Box("Intel stand",intelArt,spot-Vector3.up*.32f,new Vector3(.56f,.36f,.45f),WorldArt.Hex(0x3d5558));
                var mesh=Art.Box("Optional intel file",intelArt,spot,new Vector3(.53f,.28f,.34f),tint);
                var target=new UseTarget{caption="Collect optional intel",position=spot,seconds=.88f,mesh=mesh,done=(intelMask&(1<<i))!=0};
                if(target.done)mesh.gameObject.SetActive(false);
                intelTargets.Add(target);
                var marker=WorldArt.Group("Intel guide",intelArt,new Vector3(spot.x,Mathf.Max(.08f,spot.y-.78f),spot.z)+Vector3.up*.075f);
                for(int k=0;k<10;k++)
                {
                    float a=k*Mathf.PI*2/10,b=(k+1)*Mathf.PI*2/10;
                    Vector3 u=new Vector3(Mathf.Cos(a)*.71f,0,Mathf.Sin(a)*.71f),v=new Vector3(Mathf.Cos(b)*.71f,0,Mathf.Sin(b)*.71f);
                    Art.Beam("Intel guide segment",marker,u,v,.048f,tint);
                }
                if(target.done)marker.gameObject.SetActive(false);
                intelMarkerArt.Add(marker);
            }
        }
        void SetupObjective()
        {
            if(objectiveArt){objectiveArt.gameObject.SetActive(false);Destroy(objectiveArt.gameObject);}
            objectiveArt=WorldArt.Group("Objective "+ObjectiveNumber,stage,Vector3.zero);
            targets.Clear();markerPositions.Clear();markerArt.Clear();holdTarget=null;holding=0;phaseKills=0;Prompt="";
            var o=Objective;if(o==null)return;
            phaseLocation=o.hasAt?FindFree(o.at.At(o.height),5,.37f):Vector3.zero;
            defend=o.seconds;defendWave=14f;
            if(sarah!=null)
            {
                bool present=objectiveIndex==1||objectiveIndex==2;
                sarah.Root.gameObject.SetActive(present);
                if(present)
                {
                    var desired=phaseLocation+new Vector3(objectiveIndex==1?1.05f:-1.15f,0,.36f);
                    sarah.Root.SetPositionAndRotation(FindFree(desired,2,.37f),Quaternion.Euler(0,objectiveIndex==1?208:182,0));
                    sarah.Pose(0,false);
                }
            }
            switch(o.kind)
            {
                case "cell":
                    var at=wire?World.CellLock:World.WireSpot;AddTarget(wire?"Pick the cell lock":"Search the bunk",at,wire?1.6f:1f,wire?"lock":"wire");break;
                case "interact":AddTarget(ActionLabel(o),phaseLocation+Vector3.up*.98f,1.1f,"terminal");break;
                case "collect":case "destroy":
                    for(int i=0;i<Mathf.Max(1,o.count);i++)
                    {
                        Vector3 p=sidePoints[(i+objectiveIndex+Mission.number)%sidePoints.Length];
                        if(Mission.number==6&&o.text.Contains("fuel"))p=new Vector3(25+i*6,0,12+i*12);
                        if(Mission.number==19&&o.text.Contains("fuel"))p=new Vector3(i%2==0?-5.8f:5.8f,0,15+i*15);
                        var spot=FindFree(p,4,.38f)+Vector3.up*.57f;
                        AddTarget(o.kind=="collect"?"Collect evidence":"Disable target",spot,o.kind=="collect"? .88f:1.32f,o.kind=="collect"?"case":"charge");
                    }
                    break;
                case "eliminate":
                    // Guards already down before this objective count toward it.
                    phaseKills=Mathf.Min(Mathf.Max(1,o.count),guards.Count(g=>g&&!g.Alive&&!g.Boss));
                    int remaining=guards.Count(g=>g&&g.Alive&&!g.Boss);
                    for(int i=remaining;i<Mathf.Max(0,o.count-phaseKills);i++)
                    {
                        Vector3 anchor=sidePoints[(i+objectiveIndex)%sidePoints.Length];
                        if(Player&&(anchor-Player.transform.position).sqrMagnitude<144)anchor*= -1;
                        var entrant=WorldArt.Group("Reinforcement",stage,Vector3.zero).gameObject.AddComponent<PatrolGuard>();
                        entrant.Setup(this,FindFree(anchor,8,.45f),guards.Count,false);guards.Add(entrant);
                    }
                    break;
                case "reach":AddMarker(phaseLocation,WorldArt.Hex(0xe3c078));break;
                case "defend":AddMarker(phaseLocation,WorldArt.Hex(0x86cad0));break;
                case "boss":if(boss){boss.gameObject.SetActive(true);AddMarker(boss.transform.position,WorldArt.Hex(0xe6816c));}break;
                case "vehicle":if(Vehicle)AddMarker(Vehicle.Door,WorldArt.Hex(0x86cad0));break;
            }
        }
        static string ActionLabel(ObjectiveSpec o)
        {
            if(!string.IsNullOrEmpty(o.item))switch(o.item){case "pistol":return "Take the suppressed pistol";case "rifle":return "Take the rifle";case "alarmOff":return "Disable cameras and alarm";}
            return o.text;
        }
        void AddTarget(string caption,Vector3 position,float seconds,string form)
        {
            var scale=form=="wire"?new Vector3(.17f,.065f,.12f):form=="lock"?new Vector3(.19f,.30f,.11f):form=="terminal"?new Vector3(.48f,.30f,.28f):new Vector3(.53f,.28f,.34f);
            var color=WorldArt.Hex(form=="charge"?0xa75945:form=="case"?0x77967a:0xaeb18a);
            if(form=="terminal"||form=="case"||form=="charge")
            {
                artStand(form,position,color);
            }
            var mesh=Art.Box(form,objectiveArt,position,scale,color);
            targets.Add(new UseTarget{caption=caption,position=position,seconds=seconds,mesh=mesh});
            AddMarker(new Vector3(position.x,Mathf.Max(.08f,position.y-.78f),position.z),color);
        }
        void artStand(string mode,Vector3 at,Color tint)
        {
            float h=mode=="terminal"? .78f:.36f;
            Art.Box("Target stand",objectiveArt,at-Vector3.up*(h*.5f+.14f),new Vector3(.56f,h,.45f),WorldArt.Hex(0x526260));
            Art.Box("Target outline",objectiveArt,at-new Vector3(0,.11f,0),new Vector3(.58f,.032f,.49f),tint);
        }
        void AddMarker(Vector3 at,Color tint)
        {
            var marker=WorldArt.Group("Objective guide",objectiveArt,at+Vector3.up*.075f);
            for(int i=0;i<10;i++)
            {
                float a=i*Mathf.PI*2/10,b=(i+1)*Mathf.PI*2/10;
                Vector3 p=new Vector3(Mathf.Cos(a)*.71f,0,Mathf.Sin(a)*.71f),q=new Vector3(Mathf.Cos(b)*.71f,0,Mathf.Sin(b)*.71f);
                Art.Beam("Guide segment",marker,p,q,.048f,tint);
            }
            markerPositions.Add(at);markerArt.Add((marker,at));
        }
        void MoveMarker(Vector3 to)
        {
            if(markerPositions.Count<1)return;
            markerPositions[0]=to;var first=markerArt[0];markerArt[0]=(first.marker,to);
        }
        void Use(UseTarget target)
        {
            if(target.done)return;target.done=true;if(target.mesh)target.mesh.gameObject.SetActive(false);Sound.Tap(.10f,525,.11f);
            int intelIndex=intelTargets.IndexOf(target);
            if(intelIndex>=0)
            {
                intelMask|=1<<intelIndex;
                if(intelIndex<intelMarkerArt.Count&&intelMarkerArt[intelIndex])intelMarkerArt[intelIndex].gameObject.SetActive(false);
                Player.Heal(8);Player.Weapons.Refill();
                ShowStatus($"Intel recovered {IntelFound} / {IntelTotal}");
                return;
            }
            var o=Objective;if(o==null)return;
            if(o.kind=="cell")
            {
                if(!wire){wire=true;ShowStatus("Wire found. Go to the marked lock.");SetupObjective();SaveCheckpoint();return;}
                cell=true;World.OpenCell();Physics.SyncTransforms();
            }
            if(o.kind=="interact")
            {
                if(o.item=="pistol"||o.item=="rifle")Player.Weapons.Give(o.item);
                if(o.item=="alarmOff"||(o.text.IndexOf("disable",StringComparison.OrdinalIgnoreCase)>=0&&o.text.IndexOf("camera",StringComparison.OrdinalIgnoreCase)>=0)){CamerasOff=true;alert=0;}
            }
            if((o.kind=="collect"||o.kind=="destroy")&&!targets.All(t=>t.done))
            {
                int i=targets.IndexOf(target); if(i>=0&&i<markerArt.Count){markerArt[i].marker.gameObject.SetActive(false);markerPositions[i]=new Vector3(9999,0,9999);}
                return;
            }
            CompleteObjective();
        }
        void ProcessInteraction(float dt)
        {
            Prompt="";
            if(Vehicle&&Vehicle.Driving)
            {
                if(Input.GetKeyDown(KeyCode.E)&&!Vehicle.Exit())ShowStatus("No room to exit here.");
                return;
            }
            UseTarget nearest=null;float best=3.15f;
            Vector3 eye=Player.Eye.transform.position;
            foreach(var t in targets.Concat(intelTargets))
            {
                Vector3 d=t.position-eye;float range=d.magnitude;
                if(t.done||range>=best)continue;
                // The surface the lock is on is allowed; intervening walls
                // and the APC hull still block interactions.
                if(Physics.Raycast(eye,d.normalized,Mathf.Max(.1f,range-(Objective?.kind=="cell"? .58f:.27f)),StonePlayer.WorldMask|(1<<StonePlayer.VehicleLayer),QueryTriggerInteraction.Ignore))continue;
                best=range;nearest=t;
            }
            if(nearest!=null)
            {
                Prompt="Hold E  /  "+nearest.caption;
                if(Input.GetKey(KeyCode.E))
                {
                    if(holdTarget!=nearest){holding=0;holdTarget=nearest;}holding+=dt;
                    if(holding>=nearest.seconds){holdTarget=null;holding=0;Use(nearest);}
                }
                else{holdTarget=null;holding=0;}
                return;
            }
            holdTarget=null;holding=0;
            if(Objective?.kind=="vehicle"&&Vehicle&&Vector3.Distance(Vehicle.Door,Player.transform.position)<2.45f)
            {
                Vector3 d=Vehicle.Door-eye;
                if(!Physics.Raycast(eye,d.normalized,Mathf.Max(.05f,d.magnitude-.15f),StonePlayer.WorldMask|(1<<StonePlayer.VehicleLayer),QueryTriggerInteraction.Ignore))
                {
                    Prompt="E  /  Enter APC";
                    if(Input.GetKeyDown(KeyCode.E)){Vehicle.Enter();MoveMarker(new Vector3(0,0,World.ExitZ));}
                }
            }
        }
        public void ReturnToSafety()
        {
            if(!IsPlaying)return;Vector3 safe=World.InPlayableArea(Player.LastSafe)?Player.LastSafe:FindFree(Mission.spawn.At(),14,.43f);Player.Reposition(safe,Player.Yaw);Player.TakeDamage(11);ShowStatus("Back on solid ground. Use the marked crossing.");
        }
        public void RaiseAlert(){if(!IsPlaying)return;if(alert<=0){alarmsTriggered++;ShowStatus("ALERT / You have been seen");}alert=4.7f;Vector3 at=Vehicle&&Vehicle.Driving?Vehicle.transform.position:Player.transform.position;foreach(var g in guards)if(g&&g.Alive&&(g.transform.position-at).sqrMagnitude<2025f)g.Hear(at);}
        public void ReportNoise(Vector3 at,float reach,float weight)
        {
            if(weight<.3f&&noiseGate>0)return;noiseGate=.34f;
            foreach(var g in guards) if(g&&g.isActiveAndEnabled&&g.Alive&&(g.transform.position-at).sqrMagnitude<reach*reach)g.Hear(at);
        }
        public void OnPlayerShot(bool hit){Shots++;if(hit){Hits++;HitFlash=.18f;}}
        public void VehicleRam(Vector3 center,Vector3 forward,float speed)
        {
            if(!IsPlaying||ramCooldown>0||Mathf.Abs(speed)<3.5f)return;
            ramCooldown=.35f;bool struck=false;
            Vector3 nose=center+forward*2.45f;
            for(int i=0,existing=guards.Count;i<existing;i++)
            {
                if(!IsPlaying)return;
                var g=guards[i];if(!g||!g.Alive||!g.isActiveAndEnabled)continue;
                Vector3 at=g.transform.position;
                float dx=at.x-center.x,dz=at.z-center.z,nx=at.x-nose.x,nz=at.z-nose.z;
                if(dx*dx+dz*dz>6.8f&&nx*nx+nz*nz>2.6f)continue;
                struck=true;g.Hit(g.Boss?55f:999f,center);
            }
            if(struck){Sound.Tap(.12f,110,.20f);ShowStatus("Guard down");}
        }
        public void OnGuardDown(PatrolGuard g)
        {
            // Damian is subdued alive to testify, so he never counts as a kill.
            if(!g.Boss)Kills++;else ShowStatus("Damian subdued - alive");
            KillFlash=.38f;Player.Weapons.Refill();Player.Heal(3.5f);
            if(Objective?.kind=="eliminate"&&!g.Boss){phaseKills++;if(phaseKills>=Mathf.Max(1,Objective.count))CompleteObjective();}
            else if(Objective?.kind=="boss"&&g.Boss)CompleteObjective();
        }
        public void FinishVehicleObjective(){if(IsPlaying&&Objective?.kind=="vehicle")CompleteObjective();}
        static readonly string[] RadioLines={"Radio: Good work, Mark.","Radio: Keep moving, they are searching.","Radio: Watch your flanks.","Radio: Check for intel before you leave.","Radio: Stay low and stay alive."};
        void CompleteObjective()
        {
            if(!IsPlaying||Objective==null)return;
            ShowStatus("Objective "+ObjectiveNumber+" / "+Mission.objectives.Length+" complete  |  "+RadioLines[objectiveIndex%RadioLines.Length]);Sound.Tap(.092f,640,.14f);Player.Heal(12);objectiveIndex++;
            if(objectiveIndex>=Mission.objectives.Length){SetStory(Mission.outro,true);return;}
            SetupObjective();
            // One mid-mission reinforcement pair keeps the second half
            // active instead of letting the map empty out. It is capped,
            // announced, and never added to the Damian boss fight.
            bool reinforced=Mission.number>=3&&Objective.kind!="boss"&&objectiveIndex==(Mission.objectives.Length+1)/2&&SpawnReinforcements(2);if(reinforced)reinforcedThisMission=true;
            if(reinforced)ShowStatus("Objective complete - reinforcements inbound");
            SaveCheckpoint();
        }
        bool SpawnReinforcements(int wanted)
        {
            int alive=guards.Count(g=>g&&g.Alive&&!g.Boss);
            int count=Mathf.Min(wanted,Mathf.Max(0,14-alive));
            for(int i=0;i<count;i++)
            {
                Vector3 anchor=sidePoints[(guards.Count+Mission.number+i)%sidePoints.Length];
                if(Player&&(anchor-Player.transform.position).sqrMagnitude<400)anchor*=-1;
                var entrant=WorldArt.Group("Mid-mission reinforcement",stage,Vector3.zero).gameObject.AddComponent<PatrolGuard>();
                entrant.Setup(this,FindFree(anchor,8,.45f),guards.Count,false);guards.Add(entrant);
                entrant.Hear(Player.transform.position);
            }
            return count>0;
        }
        void SaveCheckpoint()
        {
            var goods=new List<string>();var ammo=new List<string>();
            foreach(var id in new[]{"pistol","rifle","sniper","shotgun"})if(Player.Weapons.Owns(id)){goods.Add(id);ammo.Add(Player.Weapons.AmmoSnapshot(id));}
            // Never checkpoint the seated transform: retrying would spawn
            // Mark inside the APC hull instead of beside its door.
            Vector3 at=Player.IsSeated&&Vehicle?FindFree(Vehicle.Door,4,.43f):Player.transform.position;
            float yaw=Player.IsSeated&&Vehicle?Vehicle.transform.eulerAngles.y:Player.Yaw;
            checkpoint=new Checkpoint{objective=objectiveIndex,position=at,yaw=yaw,wire=wire,cell=cell,cameras=CamerasOff,
            kills=Kills,shots=Shots,hits=Hits,seconds=Elapsed,gate=World.GateOpen,intelMask=intelMask,alarms=alarmsTriggered,reinforced=reinforcedThisMission,inventory=goods,equipped=Player.Weapons.CurrentId,
            health=Mathf.Max(35f,Player.Health),ammo=ammo};
        }
        public void Retry(){if(checkpoint!=null&&!changing)StartLevel(missionIndex,true,checkpoint);}
        public void Restart(){if(!changing)StartLevel(missionIndex,false,null);}
        public void Fail(string why){ShowStatus(why);SetMode(CampaignMode.Defeat);}
        public void Next()
        {
            if(Mode!=CampaignMode.Result)return;
            if(missionIndex+1>=Missions.Length){ReturnMenu();return;}
            Begin(missionIndex+2);
        }
        // Establishing shot shown before the dialogue of every mission.
        const float OpeningLength=6f;
        float opening;
        public bool OpeningShot=>Mode==CampaignMode.Intro&&opening>0;
        public float OpeningProgress=>1f-Mathf.Clamp01(opening/OpeningLength);
        void SetStory(DialogueLine[] script,bool end)
        {
            story=script;line=0;storyTime=0;opening=end?0:OpeningLength;
            if(Mission.number!=1&&storyMark==null)storyMark=Art.Licensed.SpawnCast(stage,"Mark Stone");
            if(Mission.number==20&&!end&&storyDamian==null)storyDamian=Art.Licensed.SpawnCast(stage,"Damian Ross");
            SetMode(end?CampaignMode.Outro:CampaignMode.Intro);
            if(script==null||script.Length==0){SkipStory();return;}
            UpdateSceneCamera(1);
        }
        public void SkipStory(){if(Mode==CampaignMode.Intro)StartPlaying();else if(Mode==CampaignMode.Outro)ShowResult();}
        void StartPlaying()
        {
            if(!Player)return;
            HideStoryCast();Player.Reposition(Player.transform.position,Player.Yaw);Player.RestorePlayingView();SetMode(CampaignMode.Active);
        }
        void HideStoryCast()
        {
            if(storyMark!=null)storyMark.Root.gameObject.SetActive(false);
            if(storyDamian!=null)storyDamian.Root.gameObject.SetActive(false);
        }
        void ShowResult()
        {
            HideStoryCast();
            Unlocked=Mathf.Clamp(Mathf.Max(Unlocked,missionIndex+2),1,Missions.Length);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(!QA){PlayerPrefs.SetInt("MarkStone.Unity.Unlocked",Unlocked);PlayerPrefs.Save();}
#else
            PlayerPrefs.SetInt("MarkStone.Unity.Unlocked",Unlocked);PlayerPrefs.Save();
#endif
            SetMode(CampaignMode.Result);
        }
        void UpdateSceneCamera(float dt)
        {
            if(!Player)return;
            Vector3 focus;float angle=Mode==CampaignMode.Intro?-.71f:.85f,distance=4.8f;
            GuardModel actor=null;
            if(OpeningShot)
            {
                HideStoryCast();
                float t=Mathf.SmoothStep(0,1,OpeningProgress);
                Vector3 target=Player.transform.position+Vector3.up*1.4f;
                Vector3 from=CameraSafety.SceneShot(target,Mission.number*.9f+t*1.8f,Mathf.Lerp(16f,2.2f,t),Mathf.Lerp(24f,6f,t),StonePlayer.WorldMask);
                Player.SetCamera(from,Quaternion.LookRotation(target-from,Vector3.up),Mathf.Lerp(64,54,t),false);
                return;
            }
            // Each dialogue line gets its own camera side.
            angle+=line%3*.85f;distance-=line%2*1.1f;
            if(Vehicle&&Vehicle.Driving)focus=Vehicle.transform.position+Vector3.up*1.45f;
            else if(Mission.number==1&&Mode==CampaignMode.Intro){focus=World.WireSpot+new Vector3(.4f,.43f,-.1f);distance=2.4f;}
            else
            {
                focus=Player.transform.position+Vector3.up*1.36f;
                if(Mission.number==20&&Mode==CampaignMode.Intro&&StoryLine?.speaker=="Damian Ross")actor=storyDamian;
                else if(StoryLine?.speaker=="Mark Stone")actor=storyMark;
            }
            if(storyMark!=null)storyMark.Root.gameObject.SetActive(actor==storyMark);
            if(storyDamian!=null)storyDamian.Root.gameObject.SetActive(actor==storyDamian);
            Vector3 point=CameraSafety.SceneShot(focus,angle+Mathf.Sin(storyTime*.21f)*.19f,.22f,actor!=null?2.9f:distance,StonePlayer.WorldMask);
            if((focus-point).sqrMagnitude<.04f)point=CameraSafety.SceneShot(focus,angle+3.14f,.35f,1.8f,StonePlayer.WorldMask);
            Vector3 look=focus-point;if(look.sqrMagnitude<.004f)look=Player.transform.forward;
            if(actor!=null)
            {
                var facing=point-focus;facing.y=0;
                actor.Root.SetPositionAndRotation(focus-Vector3.up*1.36f,facing.sqrMagnitude>.012f?Quaternion.LookRotation(facing):Player.transform.rotation);
                actor.Pose(0,false);
            }
            Player.SetCamera(point,Quaternion.LookRotation(look,Vector3.up),54,false);
        }
        void ShowStatus(string message){Status=message;noticeTime=2.65f;}
        void Update()
        {
            if(Error!=null||changing)return;
            float dt=Mathf.Min(Time.deltaTime,.075f);
            // Alt+Enter after launch must still get the Low render scale.
            displayTimer-=Time.unscaledDeltaTime;
            if(displayTimer<=0){displayTimer=1f;Graphics.RefreshDisplay();}
            if(Mode==CampaignMode.Intro||Mode==CampaignMode.Outro)
            {
                if(Input.GetKeyDown(KeyCode.Escape)){SkipStory();return;}
                if(Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Return))
                {
                    // First press ends the flyover, the next one skips the briefing.
                    if(OpeningShot){opening=0;return;}
                    SkipStory();return;
                }
                if(OpeningShot){opening-=dt;UpdateSceneCamera(dt);return;}
                storyTime+=dt;UpdateSceneCamera(dt);var current=StoryLine;
                if(current==null){SkipStory();return;}
                if(storyTime>Mathf.Max(2.8f,current.text.Length*.054f)){storyTime=0;line++;}
                return;
            }
            if(Input.GetKeyDown(KeyCode.Escape)&&(Mode==CampaignMode.Active||Mode==CampaignMode.Map||Mode==CampaignMode.Pause)){TogglePause();return;}
            if(Input.GetKeyDown(KeyCode.M)&&(Mode==CampaignMode.Active||Mode==CampaignMode.Map)){ToggleMap();return;}
            if(!IsPlaying||Player==null)return;
            Elapsed+=dt;alert=Mathf.Max(0,alert-dt);noiseGate=Mathf.Max(0,noiseGate-dt);noticeTime=Mathf.Max(0,noticeTime-dt);if(noticeTime==0)Status="";
            HitFlash=Mathf.Max(0,HitFlash-dt);KillFlash=Mathf.Max(0,KillFlash-dt);ramCooldown=Mathf.Max(0,ramCooldown-dt);
            // Automatic performance guard: one quality step down if a full
            // six-second window averages under 32 FPS. A manual choice in
            // Pause disables it for the rest of the mission.
            if(!autoTuned&&Elapsed>4f)
            {
                fpsWindow+=Time.unscaledDeltaTime;fpsFrames++;
                if(fpsWindow>=6f)
                {
                    if(fpsFrames/Mathf.Max(.01f,fpsWindow)<32f&&Graphics.StepDown())
                    {
                        autoTuned=true;
                        if(Player&&Player.Eye)Player.Eye.farClipPlane=Graphics.ViewDistance;
                        ShowStatus("Graphics lowered to "+Graphics.Label+" for smoother play");
                    }
                    fpsWindow=0;fpsFrames=0;
                }
            }
            if(Vehicle&&Vehicle.Driving)Vehicle.Simulate(dt);else Player.Simulate(dt);
            if(!IsPlaying)return;
            for(int i=0,existing=guards.Count;i<existing;i++){var g=guards[i];if(g&&g.isActiveAndEnabled)g.Simulate(dt);if(!IsPlaying)return;}
            foreach(var c in cameras)c.Simulate(dt);
            ProcessInteraction(dt);if(!IsPlaying)return;
            var o=Objective;if(o==null)return;
            if(o.kind=="reach")
            {
                var delta=Player.transform.position-phaseLocation;delta.y=0;if(delta.magnitude<o.radius&&Mathf.Abs(Player.transform.position.y-phaseLocation.y)<1.05f)CompleteObjective();
            }
            else if(o.kind=="eliminate"&&phaseKills>=Mathf.Max(1,o.count))CompleteObjective();
            else if(o.kind=="defend")
            {
                // Pressure waves so defending is a fight, not a waiting timer.
                defendWave-=dt;
                if(defendWave<=0)
                {
                    defendWave=18f;
                    if(guards.Count(g=>g&&g.Alive&&!g.Boss)<14)
                    {
                        Vector3 anchor=sidePoints[(guards.Count+Mission.number)%sidePoints.Length];
                        if((anchor-Player.transform.position).sqrMagnitude<400)anchor*=-1;
                        var entrant=WorldArt.Group("Defend wave",stage,Vector3.zero).gameObject.AddComponent<PatrolGuard>();
                        entrant.Setup(this,FindFree(anchor,8,.45f),guards.Count,false);guards.Add(entrant);
                        entrant.Hear(phaseLocation);ShowStatus("Hostiles closing in");
                    }
                }
                if(Vector3.Distance(Player.transform.position,phaseLocation)<o.radius){defend-=dt;if(defend<=0)CompleteObjective();}
            }
            else if(o.kind=="boss"&&boss)MoveMarker(boss.transform.position);
            if(o.kind=="vehicle"&&Vehicle&&!Vehicle.Driving)MoveMarker(Vehicle.Door);
            foreach(var entry in markerArt)
            {
                if(entry.marker)entry.marker.position=entry.basePos+Vector3.up*(.075f+Mathf.Sin(Time.time*2.6f)*.031f);
            }
            for(int i=0;i<intelMarkerArt.Count;i++)
                if(intelMarkerArt[i]&&intelMarkerArt[i].gameObject.activeSelf)
                    intelMarkerArt[i].position=new Vector3(intelTargets[i].position.x,Mathf.Max(.155f,intelTargets[i].position.y-.705f)+Mathf.Sin(Time.time*2.6f+1.3f)*.031f,intelTargets[i].position.z);
        }
        void OnApplicationFocus(bool focused){if(focused&&Mode==CampaignMode.Active){Cursor.visible=false;Cursor.lockState=CursorLockMode.Locked;}}
        void OnDestroy(){Time.timeScale=1f;ReleaseLevel();Sound?.Release();Cursor.visible=true;Cursor.lockState=CursorLockMode.None;}
    }
}
