using UnityEngine;

namespace MarkStone
{
    // Fills empty ground with cover and adds a locked supply shed with a hidden key.
    public static class FieldWorks
    {
        public static void Build(CampaignGame game,Transform stage,Vector3 spawn)
        {
            string biome=game.Mission.biome;
            Physics.SyncTransforms();
            var gunRandom=new System.Random(71+game.Mission.number*13);
            foreach(var id in new[]{"rifle","shotgun","sniper"})
                if(Find(game,gunRandom,spawn,1.3f,out var rack)){WeaponPickup.Create(game,stage,rack,id);Physics.SyncTransforms();}
            if(biome=="prison"||biome=="lab"||biome=="tunnel")return;
            Physics.SyncTransforms();
            var random=new System.Random(517+game.Mission.number*97);
            if(game.Mission.number%4==2&&Find(game,random,spawn,4.6f,out var jail)){Buildings.Jail(game,stage,jail);Physics.SyncTransforms();}
            for(int i=0;i<3;i++)if(Find(game,random,spawn,3.8f,out var home)){Buildings.House(game.Art,stage,home,i);Physics.SyncTransforms();}
            if(Find(game,random,spawn,3.4f,out var shed)&&Find(game,random,spawn,1f,out var key,shed))
                LockedShed.Create(game,stage,shed,key);
            Physics.SyncTransforms();
            Color wood=WorldArt.Hex(0x6d5a3c),drum=WorldArt.Hex(0x455144),sack=WorldArt.Hex(0x8b7d5c);
            for(int i=0;i<16;i++)
            {
                if(!Find(game,random,spawn,2.2f,out var at))continue;
                var group=WorldArt.Group("Field cover",stage,at);
                group.localRotation=Quaternion.Euler(0,random.Next(360),0);
                switch(i%3)
                {
                    case 0:
                        game.Art.Box("Crate",group,new Vector3(0,.5f,0),Vector3.one,wood,true);
                        game.Art.Box("Crate",group,new Vector3(1.05f,.35f,.1f),Vector3.one*.7f,wood,true);
                        break;
                    case 1:
                        for(int k=0;k<3;k++)game.Art.Shape("Drum",PrimitiveType.Cylinder,group,new Vector3(k*.72f-.72f,.55f,k%2*.35f),new Vector3(.64f,.55f,.64f),drum,true);
                        break;
                    default:
                        for(int k=0;k<7;k++)game.Art.Box("Sandbag",group,new Vector3((k%4)*.62f-.93f+(k/4)*.3f,.16f+(k/4)*.3f,0),new Vector3(.6f,.3f,.42f),sack,true);
                        break;
                }
                Physics.SyncTransforms();
            }
        }

        // Level ground with nothing on it, away from spawn, objectives, vehicle and the gate lane.
        internal static bool Find(CampaignGame game,System.Random random,Vector3 spawn,float half,out Vector3 point,Vector3? near=null)
        {
            float limit=game.World.Extent-8f;
            for(int attempt=0;attempt<80;attempt++)
            {
                float x=((float)random.NextDouble()*2-1)*limit,z=((float)random.NextDouble()*2-1)*limit;
                if(near.HasValue){x=near.Value.x+random.Next(-18,19);z=near.Value.z+random.Next(-18,19);}
                point=new Vector3(x,spawn.y,z);
                if(Mathf.Abs(x)<7||!game.World.InPlayableArea(point)||game.World.HasWater&&z<-36)continue;
                if(!Physics.Raycast(point+Vector3.up*12f,Vector3.down,out var floor,16f,StonePlayer.WorldMask,QueryTriggerInteraction.Ignore))continue;
                if(floor.normal.y<.96f||Mathf.Abs(floor.point.y-spawn.y)>.6f)continue;
                point=floor.point;
                if((point-spawn).sqrMagnitude<100f||near.HasValue&&(point-near.Value).sqrMagnitude<64f)continue;
                if(game.Vehicle&&(point-game.Vehicle.transform.position).sqrMagnitude<144f)continue;
                bool blocked=false;
                foreach(var side in CampaignGame.SidePoints)
                {
                    float sx=side.x-x,sz=side.z-z;
                    if(sx*sx+sz*sz<81f){blocked=true;break;}
                }
                foreach(var objective in game.Mission.objectives)
                {
                    if(!objective.hasAt)continue;
                    float dx=objective.at.x-x,dz=objective.at.z-z;
                    if(dx*dx+dz*dz<81f){blocked=true;break;}
                }
                if(!blocked&&!Physics.CheckBox(point+Vector3.up*1.6f,new Vector3(half,1.4f,half),Quaternion.identity,StonePlayer.WorldMask,QueryTriggerInteraction.Ignore))return true;
            }
            point=spawn;return false;
        }
    }

    public sealed class LockedShed : MonoBehaviour
    {
        CampaignGame game;Transform key,door,supplies;bool hasKey,open,taken;
        string prompt="";

        public static void Create(CampaignGame game,Transform stage,Vector3 at,Vector3 keyAt)
        {
            var root=WorldArt.Group("Locked supply shed",stage,at);
            var shed=root.gameObject.AddComponent<LockedShed>();shed.game=game;
            var art=game.Art;Color wall=WorldArt.Hex(0x6f6a5c),roof=WorldArt.Hex(0x4a3f36),metal=WorldArt.Hex(0x3d4a4f),gold=WorldArt.Hex(0xe0b53c);
            art.Box("Back wall",root,new Vector3(0,1.35f,2f),new Vector3(4.25f,2.7f,.25f),wall,true);
            art.Box("Left wall",root,new Vector3(-2f,1.35f,0),new Vector3(.25f,2.7f,4f),wall,true);
            art.Box("Right wall",root,new Vector3(2f,1.35f,0),new Vector3(.25f,2.7f,4f),wall,true);
            art.Box("Front left",root,new Vector3(-1.4f,1.35f,-2f),new Vector3(1.45f,2.7f,.25f),wall,true);
            art.Box("Front right",root,new Vector3(1.4f,1.35f,-2f),new Vector3(1.45f,2.7f,.25f),wall,true);
            art.Box("Roof",root,new Vector3(0,2.8f,0),new Vector3(4.6f,.2f,4.6f),roof,true);
            shed.door=art.Box("Locked door",root,new Vector3(0,1.3f,-2f),new Vector3(1.36f,2.6f,.14f),metal,true);
            shed.supplies=art.Box("Supplies",root,new Vector3(0,.4f,1.3f),new Vector3(1.2f,.8f,.7f),WorldArt.Hex(0x40603f),true);
            shed.key=WorldArt.Group("Shed key",stage,keyAt+Vector3.up*.9f);
            art.Box("Key blade",shed.key,Vector3.zero,new Vector3(.06f,.34f,.04f),gold);
            art.Box("Key head",shed.key,new Vector3(0,.22f,0),new Vector3(.2f,.14f,.05f),gold);
        }

        void Update()
        {
            prompt="";
            if(!game.IsPlaying||!game.Player||game.Player.IsSeated)return;
            var player=game.Player.transform.position;
            if(!hasKey)key.Rotate(0,90f*Time.deltaTime,0);
            bool press=Input.GetKeyDown(KeyCode.E);
            if(!hasKey&&Flat(player,key.position)<1.7f)
            {
                prompt="E  Pick up the shed key";
                if(press){hasKey=true;key.gameObject.SetActive(false);game.Sound.Tap(.12f,900,.14f);}
            }
            else if(!open&&Flat(player,door.position)<2f)
            {
                prompt=hasKey?"E  Unlock the door":"Locked. Find the key nearby";
                if(press&&hasKey){open=true;door.gameObject.SetActive(false);game.Sound.Tap(.25f,110,.2f);}
            }
            else if(open&&!taken&&Flat(player,supplies.position)<1.9f)
            {
                prompt="E  Take supplies";
                if(press){taken=true;game.Player.Heal(50);game.Player.Weapons.Refill();supplies.gameObject.SetActive(false);game.Sound.Tap(.15f,520,.16f);}
            }
        }
        static float Flat(Vector3 a,Vector3 b){a.y=b.y=0;return Vector3.Distance(a,b);}
        void OnGUI()
        {
            if(prompt.Length==0||!game.IsPlaying)return;
            var style=new GUIStyle(GUI.skin.box){fontSize=18,alignment=TextAnchor.MiddleCenter};
            GUI.Box(new Rect(Screen.width*.5f-180,Screen.height*.68f,360,34),prompt,style);
        }
    }
}
