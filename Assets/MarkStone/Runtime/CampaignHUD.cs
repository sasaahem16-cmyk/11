using UnityEngine;

namespace MarkStone
{
    public sealed class CampaignHUD : MonoBehaviour
    {
        CampaignGame game;GUIStyle title,body,small,accent,button,center,muted,number,caption;
        Texture2D pixel,titlePlate;GUIStyle titleButtonLabel,titleButtonArrow,hitTarget,menuTitle,selectionState,sideTitle,alarmStyle;Vector2 scrolled; int selectedMission=1; bool initialized;
        const float W=1280,H=720;
        readonly Color ink=new Color32(12,19,24,238),edge=new Color32(76,98,104,205),teal=new Color32(125,179,182,255),gold=new Color32(222,188,117,255);
        readonly Color mutedInk=new Color32(165,185,185,255),faint=new Color32(27,42,49,234),alert=new Color32(228,130,110,255),light=new Color32(234,239,232,255);
        void Awake()
        {
            game=GetComponent<CampaignGame>();titlePlate=Resources.Load<Texture2D>("Title/PrisonCorridor");
            pixel=new Texture2D(1,1,TextureFormat.RGBA32,false);pixel.SetPixel(0,0,Color.white);pixel.Apply();pixel.hideFlags=HideFlags.HideAndDontSave;
        }
        void OnDestroy(){if(pixel)Destroy(pixel);}
        void Init()
        {
            if(initialized)return;
            title=Style(45,light,true);body=Style(18,light);body.wordWrap=true;
            small=Style(13,mutedInk);accent=Style(15,gold,true);accent.wordWrap=true;
            caption=Style(13,teal,true);muted=Style(12,mutedInk);
            center=Style(19,light,true,TextAnchor.MiddleCenter);center.wordWrap=true;
            number=Style(26,light,true);button=Style(16,light,true,TextAnchor.MiddleCenter);
            button.normal.background=null;button.hover.textColor=gold;button.active.textColor=teal;
            titleButtonLabel=Style(16,light,true);titleButtonArrow=Style(18,light,true,TextAnchor.MiddleRight);
            hitTarget=new GUIStyle {fontSize=16,alignment=TextAnchor.MiddleLeft};
            menuTitle=new GUIStyle(title){fontSize=78};selectionState=new GUIStyle(accent){fontSize=12,wordWrap=false};
            sideTitle=new GUIStyle(title){fontSize=31,wordWrap=true};alarmStyle=new GUIStyle(center);alarmStyle.normal.textColor=alert;
            initialized=true;
        }
        static GUIStyle Style(int size,Color color,bool bold=false,TextAnchor anchor=TextAnchor.MiddleLeft)
        {
            var s=new GUIStyle(GUI.skin.label){fontSize=size,fontStyle=bold?FontStyle.Bold:FontStyle.Normal,alignment=anchor};
            s.normal.textColor=color;return s;
        }
        void OnGUI()
        {
            if(!game)return;Init();
            float factor=Mathf.Max(.1f,Mathf.Min(Screen.width/W,Screen.height/H));
            var old=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-W*factor)*.5f,(Screen.height-H*factor)*.5f,0),Quaternion.identity,new Vector3(factor,factor,1));
            if(!string.IsNullOrEmpty(game.Error))
            {
                Backdrop();Panel(new Rect(266,248,748,204));GUI.Label(new Rect(294,270,680,62),"Campaign could not load",title);
                GUI.Label(new Rect(294,342,680,52),game.Error,body);GUI.matrix=old;return;
            }
            switch(game.Mode)
            {
                case CampaignMode.Menu:Menu();break;
                case CampaignMode.Select:Selector();break;
                case CampaignMode.Help:Help();break;
                case CampaignMode.Credits:Credits();break;
                case CampaignMode.Active:Gameplay();break;
                case CampaignMode.Pause:Pause();break;
                case CampaignMode.Map:Map();break;
                case CampaignMode.Intro:case CampaignMode.Outro:Story();break;
                case CampaignMode.Result:Result();break;
                case CampaignMode.Defeat:Defeat();break;
            }
            GUI.matrix=old;
        }
        void Fill(Rect r,Color c){var prior=GUI.color;GUI.color=c;GUI.DrawTexture(r,pixel);GUI.color=prior;}
        void Panel(Rect r){Fill(r,edge);Fill(new Rect(r.x+1,r.y+1,r.width-2,r.height-2),ink);}
        bool Button(Rect r,string text,bool enabled=true)
        {
            var before=GUI.enabled;GUI.enabled=enabled&&before;
            Fill(r,r.Contains(Event.current.mousePosition)&&enabled?new Color32(61,76,72,248):faint);
            Fill(new Rect(r.x,r.y+r.height-1,r.width,1),edge);
            bool click=GUI.Button(r,text,button);GUI.enabled=before;return click;
        }
        void Backdrop()
        {
            Fill(new Rect(0,0,W,H),new Color32(11,20,27,251));
            for(int i=0;i<15;i++)Fill(new Rect(0,i*49,W,1),new Color32(48,67,71,104));
            for(int j=0;j<26;j++)Fill(new Rect(j*49,0,1,H),new Color32(48,67,71,104));
            Fill(new Rect(62,53,92,4),gold);Fill(new Rect(62,653,1156,1),edge);
            GUI.Label(new Rect(62,661,500,24),"MARK STONE  /  CAMPAIGN OPERATIONS",small);
        }
        void Menu()
        {
            if(titlePlate)
            {
                var previous=GUI.color;GUI.color=Color.white;GUI.DrawTexture(new Rect(0,0,W,H),titlePlate,ScaleMode.StretchToFill,false);GUI.color=previous;
                if(TitleButton(0,"Play"))OpenMissionSelector();
                if(TitleButton(1,game.Unlocked>1?"Continue: mission "+game.Unlocked:"Continue campaign",game.Unlocked>1))game.Begin(game.Unlocked);
                if(TitleButton(2,"Controls"))game.OpenHelp();
                if(TitleButton(3,"Credits"))game.OpenCredits();
                if(TitleButton(4,"Quit"))game.Quit();
                GUI.Label(new Rect(68,628,520,24),"ENTER: play   |   Unlocked "+game.Unlocked+" / 20",small);
                var key=Event.current;
                if(key.type==EventType.KeyDown&&(key.keyCode==KeyCode.Return||key.keyCode==KeyCode.KeypadEnter)){key.Use();OpenMissionSelector();}
                return;
            }
            Backdrop();GUI.Label(new Rect(64,96,800,40),"CAMPAIGN  /  20 MISSIONS",caption);
            GUI.Label(new Rect(62,145,815,101),"MARK STONE",menuTitle);
            GUI.Label(new Rect(66,250,620,42),"Escape the base. Follow the shipments. Uncover the network.",body);
            if(Button(new Rect(66,338,257,44),"Play"))OpenMissionSelector();
            if(Button(new Rect(66,392,257,44),"Continue campaign",game.Unlocked>1))game.Begin(game.Unlocked);
            if(Button(new Rect(66,446,257,44),"Controls"))game.OpenHelp();
            if(Button(new Rect(66,500,257,44),"Credits"))game.OpenCredits();
            if(Button(new Rect(66,554,257,44),"Quit"))game.Quit();
            Panel(new Rect(805,197,348,292));
            GUI.Label(new Rect(825,217,297,32),"FIELD NOTES",accent);
            GUI.Label(new Rect(825,264,300,60),"Crops and irrigation trails in the north. Dry basins beyond the airfield. Tidal crossings on the coast.",body);
            GUI.Label(new Rect(825,385,310,52),"Open the mission map with M.",small);
        }
        void OpenMissionSelector()
        {
            selectedMission=game.Unlocked;
            scrolled=Vector2.up*Mathf.Max(0,((selectedMission-1)/2-5)*51);
            game.OpenSelector();
        }
        bool TitleButton(int index,string text,bool enabled=true)
        {
            var r=new Rect(68,392+index*46,258,38);
            bool hovered=enabled&&r.Contains(Event.current.mousePosition),primary=index==0;
            var orange=new Color32(254,108,75,255);var trim=new Color32(48,78,88,255);
            var baseColor=primary?(hovered?new Color32(255,138,108,255):orange):(hovered?new Color32(24,47,59,255):new Color32(11,26,36,255));
            var frame=primary||hovered?orange:trim;
            var textColor=primary?new Color32(5,14,21,255):new Color32(240,241,233,255);
            Fill(r,frame);Fill(new Rect(r.x+1,r.y+1,r.width-2,r.height-2),baseColor);
            Fill(new Rect(r.x+1,r.y+2,4,r.height-4),frame);
            titleButtonLabel.normal.textColor=enabled?textColor:mutedInk;titleButtonArrow.normal.textColor=enabled?(primary?textColor:orange):edge;
            GUI.Label(new Rect(r.x+20,r.y,r.width-43,r.height),text,titleButtonLabel);
            GUI.Label(new Rect(r.x+r.width-29,r.y,13,r.height),"›",titleButtonArrow);
            var previous=GUI.enabled;GUI.enabled=previous&&enabled;
            bool pressed=GUI.Button(r,GUIContent.none,hitTarget);GUI.enabled=previous;
            return pressed;
        }
        void Selector()
        {
            Backdrop();GUI.Label(new Rect(61,79,675,72),"Mission selection",title);
            GUI.Label(new Rect(64,151,765,34),$"{game.Unlocked} / 20 unlocked  /  Select a mission, then press Start mission.",small);
            if(Button(new Rect(1049,95,156,43),"Back"))game.ReturnMenu();
            var data=game.Missions;if(data.Length==0)return;
            var selected=data[Mathf.Clamp(selectedMission-1,0,data.Length-1)];
            var area=new Rect(62,201,720,413);int rows=(data.Length+1)/2;
            scrolled=GUI.BeginScrollView(area,scrolled,new Rect(0,0,692,rows*51));
            for(int i=0;i<data.Length;i++)
            {
                var m=data[i];bool unlocked=m.number<=game.Unlocked,active=m.number==selectedMission;
                var r=new Rect(i%2*347,i/2*51,338,45);
                Fill(r,active?gold:edge);Fill(new Rect(r.x+1,r.y+1,r.width-2,r.height-2),active?new Color32(39,55,57,255):faint);
                GUI.Label(new Rect(r.x+10,r.y,40,45),$"{m.number:00}",active?accent:caption);
                GUI.Label(new Rect(r.x+53,r.y,220,45),m.title,unlocked?caption:muted);
                GUI.Label(new Rect(r.x+265,r.y,67,45),active&&unlocked?"SELECTED":unlocked?"READY":"LOCKED",active&&unlocked?selectionState:muted);
                if(GUI.Button(r,GUIContent.none,hitTarget))selectedMission=m.number;
            }
            GUI.EndScrollView();
            Panel(new Rect(804,201,407,413));
            GUI.Label(new Rect(829,223,353,24),$"MISSION {selected.number:00}  /  BRIEFING",caption);
            GUI.Label(new Rect(828,253,351,74),selected.title,sideTitle);
            GUI.Label(new Rect(830,336,349,23),selected.chapter,accent);
            GUI.Label(new Rect(830,382,349,22),"FIRST OBJECTIVE",caption);
            GUI.Label(new Rect(830,407,349,66),selected.objectives[0].text,body);
            bool canStart=selected.number<=game.Unlocked;
            GUI.Label(new Rect(830,490,349,30),$"{selected.objectives.Length} objectives  +  3 optional intel  /  {(canStart?"Ready":"Locked")}",small);
            if(Button(new Rect(829,545,354,47),canStart?"Start mission "+selected.number.ToString("00"):"Complete earlier missions to unlock",canStart))game.Begin(selected.number);
        }
        void Help()
        {
            Backdrop();GUI.Label(new Rect(60,83,860,67),"Field controls",title);
            string[] a={"W A S D  /  Move","Mouse  /  Look","Left click  /  Attack","Right click  /  Aim","E  /  Interact, open, pick up","R  /  Reload","1–5 or wheel  /  Weapons, hands","F or middle click  /  Punch","G  /  Kick     Q  /  Block","Shift  /  Sprint","Space (+W)  /  Jump, climb, APC brake","C or Ctrl  /  Crouch","Z  /  Prone","M  /  Mission map","V  /  Switch APC camera","Esc  /  Pause"};
            for(int i=0;i<a.Length;i++)GUI.Label(new Rect(66+(i/8)*440,185+(i%8)*44,410,37),a[i],body);
            GUI.Label(new Rect(66,532,760,28),"Graphics quality is automatic on first launch. Low is recommended for 2 GB graphics cards.",small);
            if(Button(new Rect(67,575,230,43),"Graphics: "+game.Graphics.Label))game.CycleGraphics();
            if(Button(new Rect(313,575,190,43),"Volume: "+Mathf.RoundToInt(game.Sound.Volume*100)+"%"))game.CycleVolume();
            if(Button(new Rect(519,575,155,43),"Back"))game.ReturnMenu();
        }
        void Credits()
        {
            Backdrop();GUI.Label(new Rect(60,83,1040,72),"Credits and third-party art",title);
            GUI.Label(new Rect(66,176,1110,28),"Vinish: Prison Cell, Visiting Booth and Guard Desk",accent);
            GUI.Label(new Rect(66,204,1110,40),"CC BY 4.0. Adapted to FBX with texture resizing, game materials and map placements.",body);
            GUI.Label(new Rect(66,248,1110,32),"https://vinish.dev/free-3d-models/prison-kit   /   https://creativecommons.org/licenses/by/4.0/",small);
            if(Button(new Rect(66,289,206,36),"Open Vinish source"))Application.OpenURL("https://vinish.dev/free-3d-models/prison-kit");
            if(Button(new Rect(286,289,196,36),"Open license"))Application.OpenURL("https://creativecommons.org/licenses/by/4.0/");
            GUI.Label(new Rect(66,349,1110,72),"Other assets by Grab3D, Poly Haven, tevy, 3DAssets.dev, Nolarth, VerzatileDev and herio. Individual sources and license notices are in LICENSES.md alongside the Windows game.",body);
            GUI.Label(new Rect(66,444,1110,60),"Prison yard: Poly Haven searchlight, fence, concrete barrier and wall light; tevy earth-filled barrier (CC0 1.0).",body);
            GUI.Label(new Rect(66,503,1110,40),"Rail, estate, hotel, bank, communications, factory, warehouse workshops, laboratory and island art: tevy, Poly Haven, 3DAssets.dev and Mint (CC0 1.0). See LICENSES.md for each asset and its source.",body);
            GUI.Label(new Rect(66,540,1110,28),"Some character and environment assets were created with generative-AI assistance; see LICENSES.md for the asset-by-asset notices.",small);
            if(Button(new Rect(66,574,155,43),"Back"))game.ReturnMenu();
        }
        // Top bar: every weapon slot with its shape; owned ones are lit, the held one framed.
        void WeaponBar()
        {
            if(!game.Player)return;
            var belt=game.Player.Weapons;
            var ids=new[]{"pistol","rifle","sniper","shotgun","none"};
            for(int i=0;i<ids.Length;i++)
            {
                string id=ids[i];bool owned=id=="none"||belt.Owns(id),held=belt.CurrentId==id;
                float x=455+i*76,y=10;
                Fill(new Rect(x,y,72,44),held?new Color(1f,.6f,.3f,.9f):new Color(0,0,0,.45f));
                Fill(new Rect(x+2,y+2,68,40),new Color(.04f,.09f,.12f,.85f));
                Color c=owned?new Color(.93f,.93f,.88f):new Color(.35f,.38f,.4f);
                System.Action<float,float,float,float> part=(px,py,w,h)=>Fill(new Rect(x+px,y+py,w,h),c);
                if(id=="pistol"){part(24,15,26,8);part(26,23,9,12);}
                else if(id=="rifle"){part(8,19,12,11);part(20,18,26,8);part(46,20,18,4);part(34,26,7,11);part(23,26,5,7);}
                else if(id=="sniper"){part(6,20,14,10);part(20,20,24,6);part(44,22,24,3);part(24,12,20,5);part(30,17,4,3);part(26,26,5,7);}
                else if(id=="shotgun"){part(8,21,16,9);part(24,19,40,4);part(24,25,30,4);part(38,24,14,7);}
                else{part(26,18,20,16);for(int f=0;f<4;f++)part(26+f*5,11,4,8);}
                GUI.Label(new Rect(x+5,y+1,16,16),(i+1).ToString(),small);
            }
        }
        void Gameplay()
        {
            WeaponBar();
            if(game.Mission==null||game.Player==null)return;
            if(game.Player.Health<35f)
            {
                float pulse=.45f+.30f*Mathf.Sin(Time.time*5.2f);
                var edgeRed=new Color(.72f,.16f,.12f,pulse*(1f-game.Player.Health/35f)+.12f);
                Fill(new Rect(0,0,W,14),edgeRed);Fill(new Rect(0,H-14,W,14),edgeRed);
                Fill(new Rect(0,0,14,H),edgeRed);Fill(new Rect(W-14,0,14,H),edgeRed);
            }
            Panel(new Rect(19,18,435,158));Fill(new Rect(19,18,4,158),gold);
            var mission=game.Mission;
            GUI.Label(new Rect(34,24,400,23),$"MISSION {mission.number:00} / {mission.title.ToUpperInvariant()}",caption);
            GUI.Label(new Rect(34,49,400,17),$"OBJECTIVE {game.ObjectiveNumber:00} / {mission.objectives.Length:00}",muted);
            GUI.Label(new Rect(34,66,404,61),game.Objective?.text??"",body);
            GUI.Label(new Rect(34,130,400,18),game.ObjectiveNote,small);
            GUI.Label(new Rect(34,150,400,18),$"OPTIONAL INTEL  {game.IntelFound} / {CampaignGame.IntelTotal}   \u00b7   ALARMS  {game.AlarmsTriggered}",muted);
            Panel(new Rect(479,18,322,38));
            if(game.Player)
            {
                var yaw=Mathf.Repeat(game.Vehicle&&game.Vehicle.Driving?game.Vehicle.transform.eulerAngles.y:game.Player.Yaw,360);
                string[] d={"N","NE","E","SE","S","SW","W","NW"};string heading=d[Mathf.RoundToInt(yaw/45f)%8];
                GUI.Label(new Rect(483,23,314,28),$"{heading}   /   {Mathf.RoundToInt(yaw)%360:000}°   /   M MAP",center);
            }
            if(game.Alarm){Panel(new Rect(1055,18,206,37));GUI.Label(new Rect(1057,18,201,37),"ALERT",alarmStyle);}
            Panel(new Rect(19,645,211,56));GUI.Label(new Rect(32,649,183,26),$"VITALS  {game.Player.Health:0}",caption);
            Fill(new Rect(33,681,179,7),new Color32(70,47,45,255));Fill(new Rect(33,681,179*game.Player.Health/100,7),alert);
            Fill(new Rect(33,692,179,4),new Color32(45,60,58,255));Fill(new Rect(33,692,179*game.Player.Stamina/100,4),game.Player.Exhausted?alert:teal);
            bool vehicle=game.Vehicle&&game.Vehicle.Driving;
            if(vehicle)
            {
                Panel(new Rect(884,636,377,65));GUI.Label(new Rect(895,644,353,25),$"{Mathf.Abs(game.Vehicle.Speed*3.6f):00} km/h   /   {(game.Vehicle.Bonnet?"BONNET":"CHASE")}",accent);
                GUI.Label(new Rect(895,670,350,21),"W/S drive  ·  A/D steer  ·  V camera  ·  E exit",small);
            }
            else
            {
                var belt=game.Player.Weapons;
                Panel(new Rect(1041,641,220,60));GUI.Label(new Rect(1054,646,191,26),belt.CurrentId=="none"?"HANDS":$"{belt.Loaded:00}  /  {belt.Reserve:00}",number);
                GUI.Label(new Rect(1054,675,191,17),belt.Reloading?"RELOADING":belt.Label.ToUpperInvariant(),small);
                Fill(new Rect(W/2-7,H/2,14,1),light);Fill(new Rect(W/2,H/2-7,1,14),light);
                if(game.KillFlash>0||game.HitFlash>0)
                {
                    var mark=game.KillFlash>0?alert:gold;
                    Fill(new Rect(W/2-13,H/2-13,5,2),mark);Fill(new Rect(W/2+8,H/2-13,5,2),mark);
                    Fill(new Rect(W/2-13,H/2+11,5,2),mark);Fill(new Rect(W/2+8,H/2+11,5,2),mark);
                }
                string[] ids={"pistol","rifle","sniper","shotgun"};
                for(int i=0;i<4;i++)
                {
                    var slot=new Rect(446+i*98,668,91,28);Panel(slot);
                    GUI.Label(new Rect(slot.x+6,slot.y,84,28),(i+1)+"  "+ids[i].ToUpperInvariant(),belt.CurrentId==ids[i]?accent:belt.Owns(ids[i])?caption:muted);
                }
            }
            if(!string.IsNullOrWhiteSpace(game.Prompt)){Panel(new Rect(336,554,608,47));GUI.Label(new Rect(341,557,598,40),game.Prompt+"   "+game.HoldProgress,center);}
            if(!string.IsNullOrWhiteSpace(game.Status)){Panel(new Rect(430,502,420,35));GUI.Label(new Rect(438,504,404,30),game.Status,center);}
        }
        void Pause()
        {
            Fill(new Rect(0,0,W,H),new Color32(5,11,16,182));Panel(new Rect(432,76,416,588));GUI.Label(new Rect(460,104,350,64),"Paused",title);
            if(Button(new Rect(460,186,359,45),"Resume"))game.TogglePause();
            if(Button(new Rect(460,243,359,45),"Graphics: "+game.Graphics.Label))game.CycleGraphics();
            if(Button(new Rect(460,300,359,45),"Volume: "+Mathf.RoundToInt(game.Sound.Volume*100)+"%"))game.CycleVolume();
            if(Button(new Rect(460,357,359,45),"Mouse sensitivity: "+game.MouseSensitivity.ToString("0.00")+"x"))game.CycleMouseSensitivity();
            if(Button(new Rect(460,414,359,45),"Retry checkpoint"))game.Retry();
            if(Button(new Rect(460,471,359,45),"Restart mission"))game.Restart();
            if(Button(new Rect(460,528,359,45),"Main menu"))game.ReturnMenu();
            GUI.Label(new Rect(460,584,359,42),"Low disables shadows and MSAA for weak graphics cards.",small);
        }
        void Defeat()
        {
            Fill(new Rect(0,0,W,H),new Color32(32,12,13,191));Panel(new Rect(424,204,433,303));GUI.Label(new Rect(452,233,374,65),"Mission failed",title);
            if(Button(new Rect(453,332,375,47),"Retry checkpoint"))game.Retry();
            if(Button(new Rect(453,395,375,47),"Main menu"))game.ReturnMenu();
        }
        void Story()
        {
            Fill(new Rect(0,0,W,70),Color.black);Fill(new Rect(0,633,W,87),Color.black);
            var m=game.Mission;
            if(m!=null)
            {
                GUI.Label(new Rect(38,12,838,21),$"MISSION {m.number:00}  /  {(game.Mode==CampaignMode.Intro?"BRIEFING":"DEBRIEF")}",caption);
                GUI.Label(new Rect(38,30,900,29),m.title+"  /  "+m.chapter,body);
            }
            if(game.OpeningShot&&m!=null)
            {
                float fade=Mathf.Clamp01(game.OpeningProgress*4f);
                var prior=GUI.color;GUI.color=new Color(1,1,1,fade);
                GUI.Label(new Rect(64,430,900,30),$"MISSION {m.number:00}",caption);
                GUI.Label(new Rect(62,462,1100,100),m.title.ToUpperInvariant(),menuTitle);
                GUI.Label(new Rect(66,570,900,30),m.chapter,body);
                GUI.color=prior;
            }
            var dialogue=game.OpeningShot?null:game.StoryLine;
            if(dialogue!=null)
            {
                Panel(new Rect(218,552,844,76));GUI.Label(new Rect(238,557,799,22),dialogue.speaker.ToUpperInvariant(),caption);
                GUI.Label(new Rect(238,581,799,39),dialogue.text,body);
            }
            if(Button(new Rect(1082,24,167,34),"Skip  /  Space"))game.SkipStory();
        }
        void Result()
        {
            Backdrop();Panel(new Rect(317,112,646,500));GUI.Label(new Rect(349,139,583,38),$"MISSION {game.Mission.number:00} / DEBRIEF",caption);
            GUI.Label(new Rect(347,184,580,75),"Mission complete",title);
            GUI.Label(new Rect(349,280,580,41),$"{game.Mission.title}  ·  {Mathf.FloorToInt(game.Elapsed/60):00}:{Mathf.FloorToInt(game.Elapsed)%60:00}",body);
            GUI.Label(new Rect(349,318,580,25),$"{game.Kills} guards  •  {game.Hits} hits / {game.Shots} shots",small);
            GUI.Label(new Rect(349,348,580,23),"RECOVERED  /  "+game.Mission.evidence,accent);
            GUI.Label(new Rect(349,374,580,34),game.Mission.lead,body);
            GUI.Label(new Rect(349,416,580,30),$"RANK  {game.MissionRank}    SCORE  {game.MissionScore}    INTEL  {game.IntelFound} / {CampaignGame.IntelTotal}    ALARMS  {game.AlarmsTriggered}",accent);
            if(Button(new Rect(349,458,580,47),game.Mission.number==20?"Return to main menu":"Next mission"))game.Next();
            if(Button(new Rect(349,522,580,42),"Main menu"))game.ReturnMenu();
        }
        void Map()
        {
            Fill(new Rect(0,0,W,H),new Color32(7,13,17,228));Panel(new Rect(110,57,1060,601));
            GUI.Label(new Rect(139,79,930,62),"Mission map",title);
            GUI.Label(new Rect(142,141,710,27),game.Mission.title.ToUpperInvariant(),caption);
            var r=new Rect(144,185,525,433);Fill(r,new Color32(34,52,51,255));
            float ex=game.World.Extent;
            Vector2 At(Vector3 p)=>new Vector2(Mathf.Lerp(r.x,r.xMax,Mathf.InverseLerp(-ex,ex,p.x)),Mathf.Lerp(r.yMax,r.y,Mathf.InverseLerp(-ex,ex,p.z)));
            Rect Area(float x0,float z0,float x1,float z1){Vector2 a=At(new Vector3(x0,0,z1)),b=At(new Vector3(x1,0,z0));return Rect.MinMaxRect(a.x,a.y,b.x,b.y);}
            if(game.World.HasWater)
            {
                float boardX=game.Mission.number==17?25:0, end=Mathf.Min(ex-8,72);
                Fill(Area(-ex,-ex,ex,-40),new Color32(50,91,108,255));
                Fill(Area(boardX-2.1f,-end,boardX+2.1f,-37),new Color32(174,148,95,255));
                Fill(Area(boardX-4,-end-1.5f,boardX+9,-end+9.5f),new Color32(174,148,95,255));
            }
            if(game.Mission.biome=="farmland")Fill(Area(-86,-5,-49,57),new Color32(94,115,65,255));
            if(game.Mission.biome=="desert"||game.Mission.biome=="dawn")
            {Fill(Area(-ex,-ex,-37,ex),new Color32(131,105,75,255));Fill(Area(37,-ex,ex,ex),new Color32(146,116,81,255));}
            for(int i=1;i<10;i++)
            {Fill(new Rect(r.x+i*r.width/10,r.y,1,r.height),edge);Fill(new Rect(r.x,r.y+i*r.height/10,r.width,1),edge);}
            foreach(var place in game.World.Landmarks)
            {
                Vector2 p=At(place.pos);Fill(new Rect(p.x-3,p.y-3,6,6),teal);
                if(p.x<r.xMax-104&&p.y<r.yMax-17)GUI.Label(new Rect(p.x+7,p.y-10,110,21),place.name,muted);
            }
            foreach(var v in game.Markers)
            {if(Mathf.Abs(v.x)>ex||Mathf.Abs(v.z)>ex)continue;var p=At(v);Fill(new Rect(p.x-5,p.y-5,10,10),gold);}
            foreach(var v in game.IntelMarkers)
            {if(Mathf.Abs(v.x)>ex||Mathf.Abs(v.z)>ex)continue;var p=At(v);Fill(new Rect(p.x-4,p.y-4,8,8),new Color32(99,199,201,255));}
            var player=At(game.Player.transform.position);Fill(new Rect(player.x-5,player.y-5,10,10),light);
            float yaw=game.Vehicle&&game.Vehicle.Driving?game.Vehicle.transform.eulerAngles.y:game.Player.Yaw;
            var forward=new Vector2(Mathf.Sin(yaw*Mathf.Deg2Rad),-Mathf.Cos(yaw*Mathf.Deg2Rad));
            var tip=player+forward*11;Fill(new Rect(tip.x-2,tip.y-2,4,4),light);
            GUI.Label(new Rect(703,192,405,40),"ROUTE NOTES",accent);
            GUI.Label(new Rect(703,248,411,74),game.Objective?.text??"",body);
            GUI.Label(new Rect(704,360,397,42),"White: Mark   Gold: objective   Cyan: optional intel",small);
            GUI.Label(new Rect(704,412,405,65),game.World.HasWater?"Follow the raised pier or boardwalk across blue areas.":game.Mission.biome=="farmland"?"Follow the irrigation lane through the farm to the relay.":"Use the roads and marked structures to plan your route.",body);
            GUI.Label(new Rect(704,485,390,22),$"INTEL  {game.IntelFound} / {CampaignGame.IntelTotal}   \u00b7   CASE FILE  /  "+game.Mission.chapter,accent);
            if(Button(new Rect(704,544,383,44),"Return to mission  /  M"))game.ToggleMap();
        }
    }
}
