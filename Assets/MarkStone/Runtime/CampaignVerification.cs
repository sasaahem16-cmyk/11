#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MarkStone
{
    public sealed partial class CampaignGame
    {
        bool QA;
        IEnumerator Start()
        {
            bool requested=Array.IndexOf(Environment.GetCommandLineArgs(),"-markstone-verify")>=0;
#if UNITY_EDITOR
            requested|=UnityEditor.SessionState.GetBool("MarkStone.RunChecks",false);
            UnityEditor.SessionState.SetBool("MarkStone.RunChecks",false);
#endif
            if(!requested)yield break;
            if(Error!=null)
            {
                Debug.LogError("[Mark Stone QA] Campaign data failed to load: "+Error);
#if UNITY_EDITOR
                UnityEditor.SessionState.SetInt("MarkStone.CompletedQaErrors",1);
#else
                Application.Quit(1);
#endif
                yield break;
            }
            QA=true;
            int errors=0,objectives=0;
            if(!Resources.Load<Texture2D>("Title/PrisonCorridor")){errors++;Debug.LogError("[Mark Stone QA] approved prison corridor title plate did not import.");}
            if(!menuCamera||!menuCamera.enabled){errors++;Debug.LogError("[Mark Stone QA] menu backing camera is unavailable.");}
            if(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                foreach(string surface in new[]{"Horizon","Foliage Cutout","Licensed Surface","Surface","Terrain Vertex","Vehicle Glass","Tidal Surface"})
                {
                    var shader=Shader.Find("MarkStone/"+surface);
                    if(!shader||!shader.isSupported){errors++;Debug.LogError("[Mark Stone QA] missing or unsupported shader: "+surface);}
                }
            }
            for(int n=0;n<Missions.Length;n++)
            {
                StartLevel(n,true,null);SetMode(CampaignMode.Pause);
                yield return null;Physics.SyncTransforms();
                var problems=new List<string>();
                if(!Player||!Player.Eye||!Player.Controller||!World.Root)problems.Add("missing player, camera or world");
                if(menuCamera&&menuCamera.enabled)problems.Add("menu camera leaked into mission view");
                if(guards.Count<4)problems.Add("missing patrols");
                if(Mission.number==14&&sarah==null)problems.Add("approved Sarah rig or legacy clips did not import");
                if(Mission.number==20)
                {
                    if(!boss||!boss.UsesLicensedModel)problems.Add("approved Damian boss rig or legacy clips did not import");
                    var markModel=Art.Licensed.SpawnCast(stage,"Mark Stone");
                    if(markModel==null)problems.Add("approved cinematic Mark rig or legacy clips did not import");
                    else {markModel.Root.gameObject.SetActive(false);Destroy(markModel.Root.gameObject);}
                }
                if(guards.Any(g=>g&&!g.Boss&&!g.UsesLicensedModel))problems.Add("approved guard model or its three Legacy clips did not import");
                if((Mission.layout=="prison"||Mission.number==4||Mission.number==15||Mission.number==17)&&World.LicensedCrateCount==0)problems.Add("approved Poly Haven crate did not import");
                if((Mission.biome=="farmland"||Mission.biome=="desert"||Mission.biome=="dawn")&&World.LicensedBuildingCount==0)problems.Add("approved environment building did not import");
                if(Mission.biome=="farmland"&&World.LicensedTreeCount==0)problems.Add("approved Jacaranda did not import");
                if((Mission.biome=="desert"||Mission.biome=="dawn")&&World.LicensedRockCount==0)problems.Add("approved Namaqualand rocks did not import");
                if(Mission.objectives.Any(o=>o.kind=="vehicle")&&!Vehicle)problems.Add("APC missing");
                if((Mission.number==3||Mission.number==4||Mission.number==17)&&World.LicensedPortCount<4||Mission.number==16&&World.LicensedPortCount<1)problems.Add("approved port scenery failed to import");
                if(Mission.biome=="farmland"&&(World.LicensedFarmCount!=5||World.LicensedVillageCount!=4))problems.Add("approved farm or village imports missing");
                if(Mission.number==6&&World.LicensedAirfieldCount!=3||Mission.number==7&&World.LicensedAirfieldCount!=4||Mission.number==20&&World.LicensedAirfieldCount!=1)problems.Add("approved airfield or convoy imports missing");
                if((Mission.number==13||Mission.number==18)&&World.LicensedVillageCount!=2)problems.Add("approved utility imports missing");
                int expectedDressing=Mission.number switch {5=>3,9=>2,10=>3,11=>2,12=>2,13=>3,14=>2,15=>2,16=>2,18=>1,19=>3,_=>0};
                if(World.LicensedMissionDressingCount!=expectedDressing)problems.Add("approved mission dressing failed to import");
                int expectedInterior=Mission.number switch {2=>2,3=>1,4=>2,6=>2,8=>2,15=>1,17=>2,_=>0};
                if(World.LicensedInteriorSetCount!=expectedInterior)problems.Add("approved warehouse/workshop dressing failed to import");
                int expectedCivic=Mission.number switch {11=>2,13=>1,14=>2,16=>1,18=>1,_=>0};
                if(World.LicensedCivicInteriorCount!=expectedCivic)problems.Add("approved reception / meeting / control dressing failed to import");
                int expectedHome=Mission.number switch {2=>1,5=>2,6=>1,8=>2,10=>1,20=>1,_=>0};
                if(World.LicensedHomeStationCount!=expectedHome)problems.Add("approved home / station / hangar dressing failed to import");
                int expectedOps=Mission.number switch {7=>1,10=>1,14=>1,17=>2,20=>1,_=>0};
                if(World.LicensedStationOperationsCount!=expectedOps)problems.Add("approved ticket hall / office / checkpoint dressing failed to import");
                int[] detailTotals={0,3,4,3,4,3,5,4,4,6,1,4,6,3,2,7,7,5,3,4,5};
                if(World.LicensedDetailCount!=detailTotals[Mission.number])problems.Add("approved location detail failed to import");
                int[] roomTotals={0,2,2,1,1,3,1,0,3,1,1,3,1,0,1,2,3,2,2,0,2};
                if(World.LicensedRoomPropCount!=roomTotals[Mission.number])problems.Add("approved room furnishings failed to import");
                if(Mission.number==10)
                {
                    if(World.LicensedPlayableSeatCount!=24)problems.Add("passenger seats missing on playable train");
                    if(!PlayableTrainClear())problems.Add("an aisle or boarding door in the playable train is blocked");
                }
                int[] deskLabTotals={0,1,0,1,1,1,1,1,1,2,1,2,2,2,3,1,2,1,2,3,1};
                if(World.LicensedDeskLabCount!=deskLabTotals[Mission.number])problems.Add("approved office and lab dressing failed to import");
                if(World.LicensedExtraDressingCount!=3)problems.Add("extra yard dressing failed to import");
                if(Mission.number==1)
                {
                    if(World.LicensedPrisonYardCount!=5)problems.Add("approved prison yard set did not import");
                    if(World.LicensedPrisonInteriorCount!=7)problems.Add("approved prison interiors failed to import");
                    if(World.LicensedPrisonExteriorCount!=2)problems.Add("approved prison exterior or checkpoint failed to import");
                    if(World.LicensedTowerCount!=2)problems.Add("approved observation tower or its collision file failed to import");
                    if(!World.CellDoor||!World.CellDoor.gameObject.activeSelf)problems.Add("cell lock missing");
                    if(!UsableFrom(Player.Eye.transform.position,World.WireSpot,.58f))problems.Add("bunk opening line blocked");
                    wire=true;SetupObjective();
                    if(!HasApproach(World.CellLock,.58f))problems.Add("locked cell has no reachable lock position");
                    World.OpenCell();Physics.SyncTransforms();cell=true;wire=false;
                }
                var route=new FootRoute(World,Player.transform.position);
                if(n==0)
                {
                    foreach(var kind in new[]{"pistol","rifle","sniper","shotgun"})
                    {
                        Player.Weapons.Give(kind,true);
                        if(!Player.Weapons.UsesLicensedModel)problems.Add("approved "+kind+" view model did not import");
                    }
                    Player.Weapons.Equip("none");
                }
                if(route.Count<90)problems.Add("spawn opens into fewer than 90 sampled standing positions");
                if(Vehicle)
                {
                    if(!Vehicle.UsesLicensedModel)problems.Add("approved tevy utility vehicle was not imported or lost its wheel pivots");
                    if(!ScoutAPC.HasHullClearance(Vehicle.transform.position,Vehicle.transform.rotation))problems.Add("full APC hull overlaps at spawn");
                    if(!GateLaneWorks())problems.Add("south gate lane does not pass the full APC hull check");
                }
                for(int i=0;i<Mission.objectives.Length;i++)
                {
                    objectiveIndex=i;SetupObjective();objectives++;
                    int step=i+1;
                    if((Objective.kind=="reach"||Objective.kind=="defend")&&!route.CanGetNear(phaseLocation,Mathf.Max(.85f,Objective.radius-.16f)))problems.Add("objective "+step+" not connected to spawn on the sampled walking route");
                    foreach(var item in targets)
                        if(!HasApproach(item.position,Objective.kind=="cell"? .58f:.27f,Objective.kind=="cell"?null:route))problems.Add("objective "+step+" approach unavailable: "+item.caption);
                    if(Objective.kind=="vehicle"&&(!Vehicle||!HasApproach(Vehicle.Door,.15f,route)))problems.Add("APC driver's door has no connected approach");
                }
                if(intelTargets.Count!=IntelTotal)problems.Add("optional intel count is not three");
                foreach(var item in intelTargets)
                    if(!HasApproach(item.position,.27f,route))problems.Add("optional intel approach unavailable");
                if(!TestCameraClearance())problems.Add("camera collision buffer did not retract before a test wall");
                if(problems.Count==0)Debug.Log($"[Mark Stone QA] {n+1:00} {Mission.title}: loaded, objective anchors checked.");
                else{errors+=problems.Count;Debug.LogError($"[Mark Stone QA] {n+1:00} {Mission.title}: "+string.Join("; ",problems));}
                ReleaseLevel();yield return null;
            }
            SetMode(CampaignMode.Menu);QA=false;
            Debug.Log($"[Mark Stone QA] Complete: {Missions.Length} maps, {objectives} objective definitions, {errors} findings. Sampled walking routes and local checks only; this is not a complete playthrough.");
#if UNITY_EDITOR
            UnityEditor.SessionState.SetInt("MarkStone.CompletedQaErrors",errors);
#endif
#if !UNITY_EDITOR
            Application.Quit(errors==0?0:1);
#endif
        }
        static bool UsableFrom(Vector3 a,Vector3 b,float cutoff)
        {
            var d=b-a;return d.magnitude<3.15f&&!Physics.Raycast(a,d.normalized,Mathf.Max(.05f,d.magnitude-cutoff),StonePlayer.WorldMask,QueryTriggerInteraction.Ignore);
        }
        bool HasStandingSpace(Vector3 p)
        {
            if(p.y<-.6f || Mathf.Abs(p.x)>=World.Extent || Mathf.Abs(p.z)>=World.Extent)return false;
            if(Physics.CheckCapsule(p+Vector3.up*.39f,p+Vector3.up*1.44f,.35f,StonePlayer.WorldMask,QueryTriggerInteraction.Ignore))return false;
            return Physics.Raycast(p+Vector3.up*.19f,Vector3.down,.35f,StonePlayer.WorldMask,QueryTriggerInteraction.Ignore);
        }
        bool HasApproach(Vector3 target,float cutoff,FootRoute route=null)
        {
            for(float distance=.7f;distance<3.01f;distance+=.39f)
                for(int a=0;a<16;a++)
                {
                    float dir=a*Mathf.PI/8;var p=target+new Vector3(Mathf.Sin(dir)*distance,0,Mathf.Cos(dir)*distance);
                    if(!Physics.Raycast(new Vector3(p.x,target.y+1.05f,p.z),Vector3.down,out var floor,4.1f,StonePlayer.WorldMask,QueryTriggerInteraction.Ignore))continue;
                    p.y=floor.point.y+.055f;if(!HasStandingSpace(p))continue;
                    if(UsableFrom(p+Vector3.up*1.64f,target,cutoff)&&(route==null||route.CanGetNear(p,1.13f)))return true;
                }
            return false;
        }
        bool PlayableTrainClear()
        {
            bool Clear(float x,float z)
            {
                if(!Physics.Raycast(new Vector3(x,1.55f,z),Vector3.down,out var floor,1.95f,StonePlayer.WorldMask,QueryTriggerInteraction.Ignore))return false;
                return HasStandingSpace(floor.point+Vector3.up*.055f);
            }
            for(int i=0;i<3;i++)
            {
                float center=-15f+i*15f;
                for(float z=center-6;z<=center+6;z+=.4f)if(!Clear(8,z))return false;
                for(float x=4.0f;x<=8.01f;x+=.33f)if(!Clear(x,center))return false;
            }
            return true;
        }
        bool GateLaneWorks()
        {
            if(!World.Gate||!World.Gate.gameObject.activeSelf)return false;
            var angle=Quaternion.Euler(0,180,0);var gate=World.Gate.gameObject;
            var sample=new Vector3(0,.08f,World.Gate.position.z);
            if(ScoutAPC.HasHullClearance(sample,angle))return false;
            gate.SetActive(false);Physics.SyncTransforms();bool clear=true;
            for(float z=World.ExitZ+6;z>-World.Extent-5;z-=.45f)
            {
                if(!ScoutAPC.TryGround(new Vector3(0,.05f,z),out var p)||!ScoutAPC.HasHullClearance(p,angle)){clear=false;break;}
            }
            gate.SetActive(true);Physics.SyncTransforms();return clear;
        }
        sealed class FootRoute
        {
            const float Pitch=.95f;
            readonly float extent,origin;
            readonly int span;
            readonly float[] floors;
            readonly byte[] cells;
            public int Count{get;private set;}
            public FootRoute(LevelWorld world,Vector3 spawn)
            {
                extent=world.Extent-1.2f;origin=-extent;span=Mathf.FloorToInt(2*extent/Pitch)+1;
                cells=new byte[span*span];floors=new float[cells.Length];
                var open=new Queue<int>();open.Enqueue(-1);
                while(open.Count>0)
                {
                    int id=open.Dequeue();var from=id<0?spawn:At(id);
                    int fx=Index(from.x),fz=Index(from.z);
                    for(int z=Mathf.Max(0,fz-1);z<=Mathf.Min(span-1,fz+1);z++)for(int x=Mathf.Max(0,fx-1);x<=Mathf.Min(span-1,fx+1);x++)
                    {
                        int next=z*span+x;
                        if(cells[next]==2||cells[next]==3)continue;
                        if(cells[next]==0)
                        {
                            var query=new Vector3(origin+x*Pitch,1.58f,origin+z*Pitch);
                            if(!FindFloor(query,out float ground)&&!FindFloor(query+Vector3.up*1.8f,out ground)){cells[next]=2;continue;}
                            floors[next]=ground;cells[next]=1;
                        }
                        var to=At(next);
                        if(!Step(from,to))continue;
                        cells[next]=3;Count++;open.Enqueue(next);
                    }
                }
            }
            static bool FindFloor(Vector3 query,out float y)
            {
                if(Physics.Raycast(query,Vector3.down,out var hit,3.96f,StonePlayer.WorldMask,QueryTriggerInteraction.Ignore))
                {
                    var p=hit.point+Vector3.up*.04f;
                    if(hit.normal.y>.63f&&!Physics.CheckCapsule(p+Vector3.up*.43f,p+Vector3.up*1.41f,.32f,StonePlayer.WorldMask,QueryTriggerInteraction.Ignore))
                    {y=p.y;return true;}
                }
                y=0;return false;
            }
            static bool Step(Vector3 from,Vector3 to)
            {
                if(Mathf.Abs(from.y-to.y)>.39f)return false;
                Vector3 d=to-from;d.y=0;
                if(d.sqrMagnitude<.001f)return true;
                var p=new Vector3(from.x,Mathf.Max(from.y,to.y),from.z);
                return !Physics.CapsuleCast(p+Vector3.up*.43f,p+Vector3.up*1.41f,.32f,d.normalized,out _,d.magnitude,StonePlayer.WorldMask,QueryTriggerInteraction.Ignore);
            }
            int Index(float p)=>Mathf.Clamp(Mathf.RoundToInt((p-origin)/Pitch),0,span-1);
            Vector3 At(int id)=>new Vector3(origin+(id%span)*Pitch,floors[id],origin+(id/span)*Pitch);
            public bool CanGetNear(Vector3 p,float radius)
            {
                int count=Mathf.CeilToInt(radius/Pitch),x0=Index(p.x),z0=Index(p.z);
                for(int z=Mathf.Max(0,z0-count);z<=Mathf.Min(span-1,z0+count);z++)for(int x=Mathf.Max(0,x0-count);x<=Mathf.Min(span-1,x0+count);x++)
                {
                    int id=z*span+x;if(cells[id]!=3)continue;
                    var at=At(id);if(Mathf.Abs(at.y-p.y)>.65f)continue;var d=at-p;d.y=0;
                    if(d.sqrMagnitude<=radius*radius&&(radius>1.2f||Step(at,p)))return true;
                }
                return false;
            }
        }
        bool TestCameraClearance()
        {
            var basePoint=new Vector3(World.Extent+18,3,0);var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
            o.name="Temporary QA wall";o.transform.position=basePoint+new Vector3(0,0,1.8f);o.transform.localScale=new Vector3(1.5f,1.5f,.3f);
            Physics.SyncTransforms();var safe=CameraSafety.ClampArm(basePoint,basePoint+Vector3.forward*4,.20f,StonePlayer.WorldMask);
            o.SetActive(false);Destroy(o);Physics.SyncTransforms();return safe.z>1f&&safe.z<1.64f;
        }
    }
}
#endif
