using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace MarkStone
{
    public sealed partial class LevelWorld
    {
        public Transform Root { get; }
        public Transform Gate { get; private set; }
        public Transform CellDoor { get; private set; }
        public Vector3 WireSpot => new Vector3(-23.85f, 1.0f, -11.87f);
        public Vector3 CellLock => new Vector3(-22, 1.22f, -9.98f);
        public readonly List<(string name, Vector3 pos)> Landmarks = new List<(string, Vector3)>();
        public Vector3 VehicleSpawn { get; private set; }
        public float ExitZ => -Extent + 3;
        public float Extent => spec.extent;
        public bool HasWater => coast;
        public int LicensedCrateCount {get;private set;}
        public int LicensedPrisonExteriorCount {get;private set;}
        public int LicensedPortCount {get;private set;}
        Transform checkpointVisual;
        public int LicensedTowerCount {get;private set;}
        public int LicensedBuildingCount {get;private set;}
        public int LicensedTreeCount {get;private set;}
        public int LicensedRockCount {get;private set;}
        public bool GateOpen { get; private set; }
        readonly MissionSpec spec; readonly WorldArt art; readonly bool coast, desert, farm, indoor;
        readonly Random random;
        readonly Color timber = WorldArt.Hex(0x645640), steel = WorldArt.Hex(0x3b474c), concrete = WorldArt.Hex(0x737369), rubber = WorldArt.Hex(0x303638);
        readonly Color red = WorldArt.Hex(0x824a40), cream = WorldArt.Hex(0xc3b593), glass = WorldArt.Hex(0x56717a);
        Material sky, waterMaterial;
        float[,] terrainSamples;
        float terrainSpan,terrainStep;
        public LevelWorld(MissionSpec spec, WorldArt art, Transform holder)
        {
            this.spec = spec; this.art = art; Root = WorldArt.Group(spec.title, holder, Vector3.zero);
            coast = spec.biome == "coast" || spec.biome == "dock";
            desert = spec.biome == "desert" || spec.biome == "dawn";
            farm = spec.biome == "farmland"; indoor = spec.biome == "tunnel" || spec.biome == "lab";
            random = new Random(71897 + spec.number * 7919);
            Terrain(); Light(); Exterior(); Site(); DressLocation(); PlaceApprovedUtilityArt(); PlaceApprovedMissionDressing(); PlaceApprovedInteriorSets(); PlaceApprovedCivicRooms(); PlaceApprovedHomeStationSets(); PlaceApprovedStationOperations(); PlaceApprovedDetailSweep(); PlaceApprovedRoomProps(); PlaceApprovedDeskLabArt(); PlaceExtraDressing(); BatchLandscape();
            VehicleSpawn = spec.layout == "prison" ? new Vector3(22, .15f, -29) : new Vector3(22, .15f, -40);
        }
        float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
        void Terrain()
        {
            const int n = 87; float span = Extent + 15; float step = 2 * span / (n - 1);
            var hm = new float[n,n]; var cm = new Color[n,n];
            Color a = WorldArt.Hex(desert ? 0x9c7950 : coast ? 0x95866a : farm ? 0x5b6643 : indoor ? 0x414344 : 0x59605a);
            Color b = WorldArt.Hex(desert ? 0xc4a377 : coast ? 0xb3a383 : farm ? 0x7f8152 : indoor ? 0x6a6258 : 0x797c6d);
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++)
            {
                float wx = x * step - span, wz = z * step - span;
                float q = Mathf.PerlinNoise(wx * .057f + 308 + spec.number * 4, wz * .053f + 220);
                float rim = Mathf.InverseLerp(Extent - 8, Extent + 15, Mathf.Max(Mathf.Abs(wx), Mathf.Abs(wz)));
                float dune = desert ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(37, 78, Mathf.Abs(wx))) * (.25f + q * 2.7f) : 0;
                float shore = coast ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-40, -51, wz)) : 0;
                hm[z,x] = -.022f + (coast && wz < -42 ? -3.25f * shore : (desert ? dune : 0) + rim * q * 5.5f);
                if ((desert && (Mathf.Abs(wz - 21) < 5 && spec.number == 6 || Mathf.Abs(wz - 40) < 5 && spec.number == 7 || Mathf.Abs(wz - 24) < 5 && spec.number == 20)) || !coast && Mathf.Abs(wx)<5.5f && wz < -Extent+12) hm[z,x] = -.025f;
                if(desert&&Mathf.Abs(wx-61)<8.5f&&Mathf.Abs(wz+18)<6.5f)hm[z,x]=.32f;
                cm[z,x] = Color.Lerp(a,b,Mathf.Clamp01(q * .85f + .13f * Mathf.Sin(wx * .14f + wz * .26f)));
                if (coast && wz < -41) cm[z,x] = Color.Lerp(cm[z,x],WorldArt.Hex(0x526668),shore);
            }
            terrainSamples=hm;terrainSpan=span;terrainStep=step;
            art.Surface("Procedural terrain", Root, hm, cm, step, span, indoor?4:coast?3:desert?2:farm?1:0);
            if (coast)
            {
                var water=art.Shape("Lagoon surface", PrimitiveType.Cube, Root, new Vector3(0,-.77f,-(Extent+40)*.5f),new Vector3(Extent*2,.035f,Extent-40),WorldArt.Hex(0x315c66),false,true);
                var waterShader=Shader.Find("MarkStone/Tidal Surface");
                if(waterShader){waterMaterial=new Material(waterShader){color=WorldArt.Hex(0x385d67)};water.GetComponent<Renderer>().sharedMaterial=waterMaterial;}

            }
        }
        float LandscapeHeight(float x,float z)
        {
            int hi=terrainSamples.GetLength(0)-1;
            float u=Mathf.Clamp((x+terrainSpan)/terrainStep,0,hi-.001f),v=Mathf.Clamp((z+terrainSpan)/terrainStep,0,hi-.001f);
            int i=(int)u,j=(int)v;
            return Mathf.Lerp(Mathf.Lerp(terrainSamples[j,i],terrainSamples[j,i+1],u-i),Mathf.Lerp(terrainSamples[j+1,i],terrainSamples[j+1,i+1],u-i),v-j);
        }
        void Light()
        {
            bool dawn=spec.biome=="dawn",night=spec.number==3;
            int skyTop=0x3b566d,skyHorizon=0xa2a69a,lightSky=0x9aafbc,key=0xe4e5d7,fog=0x778b92;
            float altitude=43f,heading=-38f,brightness=.92f,mist=.006f;
            if(dawn){skyTop=0x323f5e;skyHorizon=0xcb8866;lightSky=0xaf9a96;key=0xffc693;fog=0x9a7c72;altitude=14;heading=-61;brightness=1.03f;mist=.0075f;}
            else if(desert){skyTop=0x385b79;skyHorizon=0xd0a487;lightSky=0xc2ab99;key=0xffd6ac;fog=0xb29680;altitude=48;heading=-49;brightness=1.24f;mist=.0043f;}
            else if(night){skyTop=0x101e36;skyHorizon=0x45576a;lightSky=0x7c91a5;key=0xb7cbee;fog=0x4e6072;altitude=30;brightness=.71f;mist=.0078f;}
            else if(coast){skyTop=0x465f77;skyHorizon=0x9cabaa;lightSky=0x9db3ba;key=0xe2eded;fog=0x7e9298;altitude=35;brightness=.92f;mist=.0065f;}
            else if(farm){skyTop=0x4b667f;skyHorizon=0xc1b79d;lightSky=0xadb8ae;key=0xffe3b9;fog=0x879089;altitude=38;heading=-67;brightness=1.09f;mist=.0048f;}
            else if(indoor||spec.biome=="prison"){skyTop=0x1f2b3a;skyHorizon=0x54636a;lightSky=0x83959d;key=0xbdcbd3;fog=0x4e5b61;altitude=46;brightness=indoor?.54f:.82f;mist=indoor?.016f:.006f;}
            var skyShader=Shader.Find("MarkStone/Horizon");
            if(skyShader)
            {
                sky=new Material(skyShader);sky.SetColor("_Top",WorldArt.Hex(skyTop));sky.SetColor("_Horizon",WorldArt.Hex(skyHorizon));RenderSettings.skybox=sky;
            }
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=WorldArt.Hex(lightSky)*.88f;
            RenderSettings.ambientEquatorColor=WorldArt.Hex(indoor?0x4e575e:0x657274);RenderSettings.ambientGroundColor=WorldArt.Hex(desert?0x605149:0x494a43);
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=WorldArt.Hex(fog);RenderSettings.fogDensity=mist;
            var sun=WorldArt.Group(dawn?"Low dawn sun":"Sky key light",Root,Vector3.zero);sun.rotation=Quaternion.Euler(altitude,heading,0);
            var l=sun.gameObject.AddComponent<Light>();l.type=LightType.Directional;l.color=WorldArt.Hex(key);l.intensity=brightness*1.15f;l.shadows=LightShadows.Soft;l.shadowStrength=.82f;
            // Shadow distance/cascades are owned by GraphicsSettings so Low stays low.
        }
        void Exterior()
        {
            float lim = Extent - 1.1f;
            bool liteEdges=farm||desert||coast;
            var north=art.Box("North boundary",Root,new Vector3(0,1.4f,lim),new Vector3(2*lim,2.8f,.5f),steel,true);
            if(liteEdges)north.GetComponent<Renderer>().enabled=false;
            for (int side=-1;side<=1;side+=2)
            {
                var border=art.Box("Side boundary",Root,new Vector3(side*lim,1.4f,0),new Vector3(.5f,2.8f,2*lim),steel,true);
                if(liteEdges)border.GetComponent<Renderer>().enabled=false;
                var south=art.Box("South boundary",Root,new Vector3(side*(lim+3.2f)*.5f,1.4f,-lim),new Vector3(lim-3.2f,2.8f,.55f),steel,true);
                if(liteEdges)south.GetComponent<Renderer>().enabled=false;
            }
            Gate=art.Box("Exit gate",Root,new Vector3(0,1.65f,-lim),new Vector3(6.4f,3.3f,.40f),concrete,true);
            if(liteEdges)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    art.Box("Gate post",Root,new Vector3(side*3.47f,1.88f,-lim),new Vector3(.57f,3.76f,.66f),steel,true);
                    art.Box("Fence wing",Root,new Vector3(side*6.1f,1.1f,-lim),new Vector3(4.7f,2.20f,.25f),steel,true);
                }
            }
            Road(0, coast?11:0, 7.2f, coast?94:2*lim);
            if (!coast)
                for (int s=-1;s<=1;s+=2) Road(s*35,-2,4.5f,1.56f*lim);
            if (farm)
            {
                Farm();
                if(art.Licensed.PlaceBuilding(false,Root,new Vector3(-76,LandscapeHeight(-76,-14),-14),Quaternion.Euler(0,90,0)))LicensedBuildingCount++;
            }
            if (desert)
            {
                Desert();
                if(art.Licensed.PlaceBuilding(true,Root,new Vector3(61,LandscapeHeight(61,-18),-18),Quaternion.identity))LicensedBuildingCount++;
            }
            if (coast) Boardwalk();
            for (int j=0;j<14;j++)
            {
                float x=(j%2==0?1:-1)*R(32,Extent-6),z=R(-32,Extent-5);
                if (farm && x < -35 || desert || IsNearObjective(x,z,7)) continue;
                Tree(x,z,coast);
            }
            foreach (var z in new[] {-30,1,27,54})
            {
                Lamp(-6,z); Lamp(6,z);
            }
        }
        void Road(float x,float z,float width,float length)
        {
            art.Box("Gravel road",Root,new Vector3(x,.01f,z),new Vector3(width,.04f,length),WorldArt.Hex(0x575650));
            for(int s=-1;s<=1;s+=2)
                art.Box("Road edge",Root,new Vector3(x+s*(width/2-.3f),.035f,z),new Vector3(.11f,.009f,length),WorldArt.Hex(0xa79b7a));
        }
        bool IsNearObjective(float x,float z,float radius)
        {
            foreach(var o in spec.objectives)
                if(o.hasAt && (o.at.At()-new Vector3(x,0,z)).sqrMagnitude<radius*radius) return true;
            return false;
        }
        void Farm()
        {
            Road(-62,27,5.7f,81);
            Landmarks.Add(("Irrigation fields",new Vector3(-62,0,28)));
            for(int i=0;i<12;i++)
            {
                float x=-85+i*2.8f; if(Mathf.Abs(x+62)<4) continue;
                art.Box("Prepared soil",Root,new Vector3(x,.029f,24),new Vector3(2.05f,.08f,47),WorldArt.Hex(i%2==0?0x68523b:0x735d45));
                for(int k=0;k<15;k++)
                    art.Shape("Crop row",PrimitiveType.Sphere,Root,new Vector3(x,.25f,2+k*3.0f),new Vector3(1.55f,.58f,2.20f),WorldArt.Hex(i%3==0?0x82924b:0x55693e));
            }
            for(int z=-8;z<=65;z+=6)
                if(!IsNearObjective(-48,z,6)) Tree(-48,z,false);
            art.Box("Farm irrigation channel",Root,new Vector3(-72,.09f,56),new Vector3(9,.05f,2),WorldArt.Hex(0x43626b));
            art.Box("Irrigation pump",Root,new Vector3(-72.5f,.55f,59),new Vector3(1.3f,1.1f,1.6f),steel,true);
            PlaceApprovedFarmArt();
            Lamp(-73,56); art.Label("IRRIGATION PUMP",Root,new Vector3(-72,2.1f,58),5,cream);
        }
        void Desert()
        {
            bool west=spec.number==7; float x=west?-56:56,z=west?40:spec.number==20?24:21;
            Landmarks.Add((west?"Dune basin":"Dry lake apron",new Vector3(x,0,z)));
            art.Box("Dry basin crossing",Root,new Vector3(x,.036f,z),new Vector3(47,.039f,7),WorldArt.Hex(0x9b835d));
            for(int n=0;n<30;n++)
            {
                float rx=R(38,Extent-8)*(n%2==0?1:-1),rz=R(-40,Extent-9);
                if(Mathf.Abs(rz-z)<6 || IsNearObjective(rx,rz,5) || (Mathf.Abs(rx-61)<9.5f&&Mathf.Abs(rz+18)<8)) continue;
                float lift=R(.5f,1.5f),w=R(1.8f,4.5f),h=R(.7f,2.2f),d=R(1.6f,3.5f),pitch=R(0,24),yaw=R(0,180),roll=R(0,24);
                float ground=LandscapeHeight(rx,rz);
                var imported=art.Licensed.PlaceNature(false,Root,new Vector3(rx,ground-.08f,rz),Quaternion.Euler(0,yaw,0),new Vector3(w/2.53f,h/.88f,d/1.24f));
                if(imported){LicensedRockCount++;var c=imported.gameObject.AddComponent<BoxCollider>();c.center=new Vector3(0,.28f,0);c.size=new Vector3(1.80f,.56f,.75f);}
                else
                {
                    var stone=art.Shape("Sandstone outcrop",PrimitiveType.Sphere,Root,new Vector3(rx,ground+lift,rz),new Vector3(w,h,d),WorldArt.Hex(0x9d7d5a));
                    stone.localRotation=Quaternion.Euler(pitch,yaw,roll);
                }
            }
            for(int s=-1;s<=1;s+=2) for(int i=0;i<9;i++)
                art.Box("Basin guide post",Root,new Vector3(x-19+i*4.6f,.39f,z+s*3.4f),new Vector3(.12f,.78f,.12f),steel);
        }
        void Boardwalk()
        {
            float end=Mathf.Min(Extent-8,72);
            int x=spec.number==17?25:0;
            Landmarks.Add((spec.biome=="coast"?"Tidal lagoon":"Harbor breakwater",new Vector3(x,0,-54)));
            if(x!=0) art.Box("Harbor approach",Root,new Vector3(x/2f,.04f,-38),new Vector3(x+6,.08f,5.8f),concrete,true);
            for(float z=-37;z>=-end;z-=1.25f)
                art.Box("Boardwalk plank",Root,new Vector3(x,.15f,z),new Vector3(4.2f,.25f,1.24f),timber,true);
            for(float z=-38;z>=-end;z-=4)
                for(int s=-1;s<=1;s+=2) art.Box("Pier post",Root,new Vector3(x+s*1.95f,.25f,z),new Vector3(.16f,2.6f,.16f),steel);
            art.Box("Jetty platform",Root,new Vector3(x+2.5f,.15f,-end+4),new Vector3(13,.28f,11),timber,true);
            if(spec.number==16)
                art.Box("Tide shelter deck",Root,new Vector3(7,.15f,-66),new Vector3(5,.28f,5),timber,true);
            Lamp(x,-41);Lamp(x,-end+4);
        }
        void Tree(float x,float z,bool palm)
        {
            float h=R(3.3f,5.6f);
            if(!palm&&LicensedTreeCount<9)
            {
                float s=(h+1.65f)/19.5f*(.85f+Mathf.Repeat(x*.37f+z*.61f,.4f));
                var imported=art.Licensed.PlaceNature(true,Root,new Vector3(x,LandscapeHeight(x,z)-.045f,z),Quaternion.Euler(0,Mathf.Repeat(x*41f+z*57f,360f),0),Vector3.one*s);
                if(imported)
                {
                    // Keep the same layout random sequence as the procedural tree.
                    for(int k=0;k<6;k++)R(0,.5f);
                    LicensedTreeCount++;var col=imported.gameObject.AddComponent<CapsuleCollider>();col.center=new Vector3(0,1.9f,0);col.height=3.8f;col.radius=.58f;
                    return;
                }
            }
            var tr=WorldArt.Group(palm?"Coastal palm":"Orchard tree",Root,new Vector3(x,LandscapeHeight(x,z),z));
            var stem=art.Shape("Trunk",PrimitiveType.Cylinder,tr,new Vector3(0,h/2,0),new Vector3(.29f,h/2,.29f),timber);
            stem.localRotation=Quaternion.Euler(0,0,palm?9:4);
            float variety=Mathf.Repeat(x*.37f+z*.61f,1f);
            tr.localScale=Vector3.one*(.82f+variety*.42f);tr.localRotation=Quaternion.Euler(0,variety*360f,0);
            if(!palm)art.Shape("Crown",PrimitiveType.Sphere,tr,new Vector3(.12f,h+.95f,-.08f),new Vector3(1.75f,1.45f,1.7f),WorldArt.Hex(0x536a46));
            for(int k=0;k<(palm?8:6);k++)
            {
                float angle=2*Mathf.PI*k/(palm?8:6);float r=palm?1.15f:.68f;
                var leaf=art.Shape("Canopy",PrimitiveType.Sphere,tr,new Vector3(Mathf.Cos(angle)*r,h+R(0,.5f),Mathf.Sin(angle)*r),palm?new Vector3(2.45f,.24f,.54f):new Vector3(1.6f,1.5f,1.65f),WorldArt.Hex(k%2==0?0x475c42:0x586d4d));
                leaf.localRotation=Quaternion.Euler(0,-angle*Mathf.Rad2Deg,palm?-18:0);
            }
        }
        void Lamp(float x,float z)
        {
            art.Shape("Utility pole",PrimitiveType.Cylinder,Root,new Vector3(x,2.05f,z),new Vector3(.115f,2.05f,.115f),steel);
            art.Box("Fixture",Root,new Vector3(x,4.15f,z),new Vector3(.52f,.15f,.41f),cream);
        }
        void Site()
        {
            switch(spec.layout)
            {
                case "prison": Prison(); break;
                case "open": Hall("RIDGE OUTPOST",15,26,18,14,4.6f,concrete,false); break;
                case "containers": Dock(); break;
                case "airfield": Airstrip(); break;
                case "convoy": Convoy(); break;
                case "village": Houses(); break;
                case "train": Train(); break;
                case "tunnel": Tunnel(); break;
                case "island": Hall("MEETING HOUSE",18,24,23,15,5,timber,true); PortScenery();break;
                case "villa": Hall("KROLL ESTATE",0,21,29,16,6.2f,cream,true); break;
                case "hotel": Hall("GRAND HOTEL",0,23,37,18,7.4f,cream,true);break;
                case "bank": Hall("CENTRAL BANK",0,24,35,19,6.8f,concrete,true);break;
                case "office": Hall("THE DAILY TRUTH",0,24,36,18,6.5f,concrete,true);break;
                case "warehouse": Hall("COASTAL WAREHOUSE",0,24,42,20,7,steel,false);PortScenery();break;
                case "factory": Hall("PRODUCTION WORKS",0,24,44,21,7.2f,steel,false);break;
                case "tower": Tower(); break;
            }
            if(spec.number!=1)Hall("FIELD OFFICE",-43,48,13,10,3.7f,concrete,false);
            Hall("SERVICE DEPOT",43,48,14,10,3.7f,steel,false);
            for(int j=0;j<19;j++)
            {
                float x=R(-36,36),z=R(-28,52);
                if(Mathf.Abs(x)<8||IsNearObjective(x,z,6)||spec.layout=="prison"&&x<-13&&x>-30&&z<0)continue;
                art.Box("Supply crate",Root,new Vector3(x,.48f,z),new Vector3(1.43f,.96f,1.3f),j%3==0?red:timber,true);
            }
        }
        void Hall(string name,float x,float z,float w,float d,float h,Color facade,bool civic)
        {
            Landmarks.Add((name,new Vector3(x,0,z))); float f=z-d/2,r=z+d/2,door=Mathf.Min(4.5f,w*.29f);
            art.Box("Floor",Root,new Vector3(x,.015f,z),new Vector3(w,.06f,d),concrete);
            for(int s=-1;s<=1;s+=2)
            {
                float faceWidth=(w-door)*.5f;
                art.Box("Façade",Root,new Vector3(x+s*(door*.5f+faceWidth*.5f),h/2,f),new Vector3(faceWidth,h,.48f),facade,true);
                art.Box("Side wall",Root,new Vector3(x+s*w/2,h/2,z),new Vector3(.42f,h,d),facade,true);
                art.Box("Door frame",Root,new Vector3(x+s*(door/2+.16f),1.65f,f-.27f),new Vector3(.23f,3.3f,.40f),steel);
                art.Box("Rear wall",Root,new Vector3(x+s*(w*.25f+1),h/2,r),new Vector3(w*.5f-2,h,.5f),facade,true);
                for(float u=3.6f;u<w/2-1;u+=4.0f)
                {
                    art.Box("Recess surround",Root,new Vector3(x+s*u,h*.66f,f-.28f),new Vector3(1.6f,1.50f,.15f),steel);
                    art.Shape("Glass inset",PrimitiveType.Cube,Root,new Vector3(x+s*u,h*.66f,f-.38f),new Vector3(1.38f,1.26f,.084f),civic?glass:cream,false,true);
                    art.Box("Glazing bar",Root,new Vector3(x+s*u,h*.66f,f-.44f),new Vector3(.054f,1.32f,.07f),steel);
                }
            }
            art.Box("Roof",Root,new Vector3(x,h+.11f,z),new Vector3(w+.46f,.24f,d+.55f),steel,true);
            art.Box("Header",Root,new Vector3(x,(h+3.1f)*.5f,f),new Vector3(door,h-3.1f,.5f),facade,true);
            art.Box("Canopy",Root,new Vector3(x,3.28f,f-.44f),new Vector3(door+1.02f,.16f,1.28f),steel,true);
            art.Label(name,Root,new Vector3(x,Mathf.Max(3.54f,h*.82f),f-.33f),Mathf.Min(w-1,13),cream,0);
            Lamp(x+door/2+2,f-1.6f);
            // These lights are built with the room. Runtime-generated halls have no baked interior lighting.
            int rooms=w>=18?2:1;
            Color interior=civic?WorldArt.Hex(0xefd9b2):WorldArt.Hex(0xdce8ef);
            for(int i=0;i<rooms;i++)
            {
                float offset=rooms==1?0:(i==0?-1:1)*w*.22f;
                art.Box("Interior ceiling fixture",Root,new Vector3(x+offset,h-.16f,z-.8f),new Vector3(Mathf.Min(3.6f,w*.23f),.13f,.35f),interior);
                var ceilingLight=WorldArt.Group("Interior fixture light",Root,new Vector3(x+offset,h-.43f,z-.8f)).gameObject.AddComponent<Light>();
                ceilingLight.type=LightType.Point;ceilingLight.range=Mathf.Clamp(h*2.1f,8,16);
                ceilingLight.intensity=civic?1.48f:1.19f;ceilingLight.color=interior;ceilingLight.shadows=LightShadows.None;
            }
        }
        void Prison()
        {
            Hall(spec.number==1?"DETENTION / CONTROL":"MAIN BASE / CONTROL",0,26,47,23,7,concrete,false);
            Hall("CELL BLOCK A",-30,3,15,12,5.8f,concrete,false);
            Hall("ARMORY",32,44,14,13,4.7f,steel,false);
            FieldCrate(28.6f,45.8f,1.27f,9,true);
            FieldCrate(34.5f,44.1f,1.19f,-12,true);
            if(spec.number!=1)return;
            var facade=art.Licensed.PlaceScenery("Prison","TevyPrisonExterior",Root,new Vector3(-41,-.035f,32),Quaternion.Euler(0,0,0),Vector3.one*.87f,true);
            if(facade)
            {
                LicensedPrisonExteriorCount++;Landmarks.Add(("Secret Base Prison",new Vector3(-41,0,32)));
                art.Label("SECRET BASE PRISON",Root,new Vector3(-41,4.55f,18.9f),8.6f,cream,180);
            }
            checkpointVisual=art.Licensed.PlaceScenery("Prison","NolarthCheckpoint",Root,new Vector3(-.46f,.015f,-Extent+9.4f),Quaternion.identity,Vector3.one);
            if(checkpointVisual)
            {
                LicensedPrisonExteriorCount++;Landmarks.Add(("Security checkpoint",checkpointVisual.position));
                foreach(var r in checkpointVisual.GetComponentsInChildren<MeshRenderer>())
                {
                    if(r.bounds.min.x<3.55f&&r.bounds.max.x>-3.55f)continue;
                    if(r.TryGetComponent<MeshFilter>(out var f)&&f.sharedMesh)r.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;
                }
            }
            if(art.Licensed.PlaceWatchtower(Root,new Vector3(-38,LandscapeHeight(-38,-42)-.055f,-42),-155,new Vector3(-7,.3f,-21)))LicensedTowerCount++;
            if(art.Licensed.PlaceWatchtower(Root,new Vector3(34,LandscapeHeight(34,-47)-.055f,-47),160,new Vector3(3,.3f,-35)))LicensedTowerCount++;
            PlaceApprovedPrisonInterior();PlaceApprovedPrisonYard();
            var room=WorldArt.Group("Mark's cell",Root,new Vector3(-22,0,-13));
            foreach(int s in new[]{-1,1}) art.Box("Masonry side",room,new Vector3(s*2.62f,1.55f,0),new Vector3(.34f,3.1f,6.1f),concrete,true);
            art.Box("Rear wall",room,new Vector3(0,1.55f,-3.05f),new Vector3(5.5f,3.1f,.32f),concrete,true);
            art.Box("Cell ceiling",room,new Vector3(0,3.14f,0),new Vector3(5.5f,.23f,6.22f),steel,true);
            foreach(int s in new[]{-1,1})
            {
                art.Box("Cell front",room,new Vector3(s*1.9f,1.55f,3.05f),new Vector3(1.55f,3.1f,.3f),concrete,true);
            }
            CellDoor=art.Box("Cell lock and collision",room,new Vector3(0,1.5f,3.06f),new Vector3(2.33f,3,.13f),steel,true);
            CellDoor.GetComponent<MeshRenderer>().enabled=false;
            // Bars belong to their own removable root, separate from the locked collision plane.
            var bars=WorldArt.Group("Sliding barred door",room,new Vector3(0,0,3.02f));
            for(int i=-4;i<=4;i++) art.Box("Bar",bars,new Vector3(i*.25f,1.5f,0),new Vector3(.045f,2.96f,.09f),steel);
            for(int j=1;j<=3;j++)art.Box("Cross rail",bars,new Vector3(0,j*.75f,0),new Vector3(2.18f,.09f,.12f),steel);
            cellBars=bars;
            art.Box("Cell corridor ceiling",Root,new Vector3(-22,3.17f,-6.80f),new Vector3(6.5f,.26f,6.42f),steel,true);
            foreach(int side in new[]{-1,1})
            {
                art.Box("Cell corridor masonry",Root,new Vector3(-22+side*3.03f,1.53f,-6.89f),new Vector3(.29f,3.06f,6.20f),concrete,true);
                art.Box("Upper corridor lighting",Root,new Vector3(-22+side*1.15f,2.96f,-6.5f),new Vector3(.24f,.075f,1.56f),cream);
            }
            art.Label("CELL BLOCK A",Root,new Vector3(-22,2.64f,-3.54f),4,cream,180);
            Landmarks.Add(("Mark's cell",new Vector3(-22,0,-13)));
            Landmarks.Add(("Armory",new Vector3(32,0,44)));
            for(int k=0;k<2;k++)
            {
                float y=.46f+k*1.20f;
                art.Box("Bunk frame",room,new Vector3(-1.75f,y,-.95f),new Vector3(1.35f,.13f,2.35f),steel,true);
                art.Box("Mattress",room,new Vector3(-1.75f,y+.12f,-.95f),new Vector3(1.24f,.19f,2.24f),WorldArt.Hex(0x777f70));
                art.Shape("Pillow",PrimitiveType.Sphere,room,new Vector3(-1.75f,y+.25f,-1.75f),new Vector3(.94f,.24f,.54f),cream);
            }
            art.Shape("Warm cell light",PrimitiveType.Cube,room,new Vector3(0,2.96f,.3f),new Vector3(1.55f,.084f,.33f),cream);
            var l=WorldArt.Group("Cell practical light",room,new Vector3(.4f,2.55f,.25f)).gameObject.AddComponent<Light>();l.type=LightType.Point;l.range=6;l.intensity=2.2f;l.color=WorldArt.Hex(0xffd5a7);
        }
        Transform cellBars;
        public void OpenCell()
        {
            if(CellDoor)CellDoor.gameObject.SetActive(false);
            if(cellBars)cellBars.gameObject.SetActive(false);
        }
        public void OpenGate()
        {
            GateOpen=true;if(Gate)Gate.gameObject.SetActive(false);
            if(checkpointVisual)foreach(var piece in checkpointVisual.GetComponentsInChildren<Transform>())
            {
                if(piece.name.StartsWith("RollingGate",StringComparison.Ordinal))piece.localPosition+=Vector3.right*6.7f;
                else if(piece.name.StartsWith("BarrierArm",StringComparison.Ordinal))piece.Rotate(Vector3.forward,82,Space.Self);
            }
        }
        void FieldCrate(float x,float z,float scale,float yaw,bool solid)
        {
            var at=new Vector3(x,.02f,z);var rotation=Quaternion.Euler(0,yaw,0);
            if(art.Licensed.PlaceCrate(Root,at,rotation,scale,solid)){LicensedCrateCount++;return;}
            art.Box("Supply crate",Root,at+Vector3.up*.21f*scale,new Vector3(.81f,.41f,.54f)*scale,timber,solid).localRotation=rotation;
        }
        void Dock()
        {
            Hall(spec.number==17?"NAVAL SERVICE DOCK":"CARGO CHECK-IN",15,14,23,12,5.3f,steel,false);
            for(int i=0;i<8;i++)
            {
                float x=(-1+i%2*2)*(16+(i%4)*3),z=-25+9*i;
                if(IsNearObjective(x,z,7.5f))continue;
                if(!PortAsset("TevyFreightContainer",x,.015f,z,90,1.05f,true))
                    art.Box("Freight container",Root,new Vector3(x,1.35f,z),new Vector3(6.3f,2.7f,2.7f),red,true);
            }
            PortScenery();
        }
        bool PortAsset(string file,float x,float y,float z,float yaw,float scale,bool collision=false)
        {
            if(!art.Licensed.PlaceScenery("Port",file,Root,new Vector3(x,y,z),Quaternion.Euler(0,yaw,0),Vector3.one*scale,collision))return false;
            LicensedPortCount++;return true;
        }
        void PortScenery()
        {
            // Hull sits below tidal surface; player boardwalks stay clear of the vessel.
            float boatX=spec.number==16?45:spec.number==17?-19:-28;
            PortAsset("TevyTugboat",boatX,-4.8f,spec.number<=4?-51:-67,90,.76f);
            if(spec.number==16)return;
            float x=spec.number==17?49:spec.number==4?-33:33;
            float z=spec.number==4?-15:-25;
            PortAsset("TevyForklift",x-3,.015f,z+7,-22,.98f,true);
            if(spec.number==4)PortAsset("TevyFreightContainer",x+5,.015f,z+5,90,1f,true);
            if(PortAsset("PolyHavenCrane",x,7.2f,z,0,1.45f))
            {
                for(int side=-1;side<=1;side+=2)
                {
                    float sx=x+side*9.2f;
                    art.Box("Loading crane support",Root,new Vector3(sx,4.65f,z),new Vector3(.78f,9.3f,1.02f),steel,true);
                    art.Box("Crane concrete foundation",Root,new Vector3(sx,.32f,z),new Vector3(1.7f,.64f,1.45f),concrete,true);
                    art.Beam("Braced runway",Root,new Vector3(sx,6.7f,z-2),new Vector3(sx,8.96f,z+2),.30f,steel);
                }
            }
        }
        void Airstrip()
        {
            Road(10,17,13,98);
            for(int i=-5;i<=7;i++){art.Box("Runway centerline",Root,new Vector3(10,.055f,i*7),new Vector3(.34f,.013f,3.7f),cream);}
            Hall(spec.number==20?"DAMIAN AIRFIELD":"DESERT AIRFIELD",-23,31,21,16,6.7f,steel,false);
            PlaceApprovedParkingArt();
            Landmarks.Add(("Runway",new Vector3(10,0,19)));
        }
        void Convoy()
        {
            Road(0,1,10,115);
            for(int i=0;i<4;i++)
            {
                float x=i%2==0?9:-9,z=2+i*16;
                if(PlaceApprovedConvoyTruck(x,z,i%2==0?0:180))continue;
                art.Box("Truck cab",Root,new Vector3(x,1.45f,z-2.1f),new Vector3(2.45f,2.15f,2.35f),steel,true);
                art.Box("Truck body",Root,new Vector3(x,1.66f,z+1.65f),new Vector3(2.60f,2.36f,5),timber,true);
                for(int s=-1;s<=1;s+=2)for(int a=-1;a<=1;a++)
                { var wheel=art.Shape("Tire",PrimitiveType.Cylinder,Root,new Vector3(x+s*1.24f,.65f,z+a*1.99f),new Vector3(1.20f,.25f,1.20f),rubber);wheel.localRotation=Quaternion.Euler(0,0,90); }
            }
        }
        void Houses()
        {
            for(int s=-1;s<=1;s+=2)for(int j=0;j<3;j++) Hall(j==1?"WORKSHOP":"VILLAGE HOUSE",s*(13+j*2),7+j*14,9,8,4.5f,j%2==0?WorldArt.Hex(0x8f7656):concrete,true);
        }
        void Train()
        {
            var shell=WorldArt.Hex(0x2c4761);var liner=WorldArt.Hex(0xa5a7a1);var floor=WorldArt.Hex(0x41454a);
            var aluminum=WorldArt.Hex(0x727a7d);var amber=WorldArt.Hex(0xd3b67e);
            void Wall(float x,float z,float length,int bays,float sign)
            {
                // The original wall volume still owns collision. The visible liner has glass and separate trim.
                art.Box("Carriage wall collision",Root,new Vector3(x,1.75f,z),new Vector3(.26f,3.45f,length),shell,true).GetComponent<Renderer>().enabled=false;
                art.Box("Painted lower carriage shell",Root,new Vector3(x,.68f,z),new Vector3(.25f,1.28f,length),shell);
                art.Box("Upper carriage shell",Root,new Vector3(x,3.065f,z),new Vector3(.25f,.58f,length),shell);
                art.Box("Interior wall liner",Root,new Vector3(x+sign*.132f,.69f,z),new Vector3(.026f,1.10f,length),liner);
                art.Box("Interior upper liner",Root,new Vector3(x+sign*.132f,3.06f,z),new Vector3(.025f,.51f,length),liner);
                art.Box("Carriage belt stripe",Root,new Vector3(x,1.22f,z),new Vector3(.276f,.077f,length),amber);
                art.Box("Interior window sill",Root,new Vector3(x+sign*.132f,1.344f,z),new Vector3(.085f,.085f,length),aluminum);
                float pitch=length/bays;
                for(int w=0;w<bays;w++)
                {
                    float midpoint=z-length*.5f+(w+.5f)*pitch;
                    float horizontal=pitch-.43f;
                    var window=art.Shape("Carriage glass pane",PrimitiveType.Cube,Root,new Vector3(x,2.062f,midpoint),new Vector3(.064f,1.27f,horizontal),glass,false,true);
                    if(art.Licensed.WindowPaint() is Material paint&&paint)window.GetComponent<Renderer>().sharedMaterial=paint;
                    for(int edge=-1;edge<=1;edge+=2)
                    {
                        art.Box("Window frame rail",Root,new Vector3(x,2.062f+edge*.67f,midpoint),new Vector3(.28f,.10f,horizontal+.17f),aluminum);
                        art.Box("Window frame upright",Root,new Vector3(x,2.062f,midpoint+edge*(horizontal*.5f+.036f)),new Vector3(.279f,1.38f,.11f),aluminum);
                    }
                    art.Box("Carriage pillar",Root,new Vector3(x,2.06f,midpoint-pitch*.5f+.072f),new Vector3(.253f,1.38f,.144f),liner);
                }
                art.Box("Carriage rear corner pillar",Root,new Vector3(x,2.06f,z+length*.5f-.072f),new Vector3(.253f,1.38f,.144f),liner);
            }
            for(int i=0;i<3;i++)
            {
                float z=-15+i*15;
                art.Box("Car floor",Root,new Vector3(8,.09f,z),new Vector3(5,.16f,14),floor,true);
                art.Box("Textured floor runner",Root,new Vector3(8,.172f,z),new Vector3(1.59f,.008f,13.8f),WorldArt.Hex(0x62564d));
                foreach(float x in new[]{7.18f,8.82f})art.Box("Aisle edge strip",Root,new Vector3(x,.175f,z),new Vector3(.055f,.009f,13.85f),aluminum);
                art.Box("Car roof",Root,new Vector3(8,3.45f,z),new Vector3(5,.2f,14),shell,true);
                art.Box("Ceiling liner",Root,new Vector3(8,3.336f,z),new Vector3(4.74f,.035f,13.96f),liner);
                Wall(10.5f,z,14,6,-1);
                for(int side=-1;side<=1;side+=2)
                {
                    Wall(5.5f,z+side*4.7f,4.6f,2,1);
                    art.Box("Boarding door jamb trim",Root,new Vector3(5.51f,1.78f,z+side*2.42f),new Vector3(.29f,3.15f,.062f),aluminum);
                    float lampZ=z+side*3.45f;
                    art.Box("Carriage ceiling lamp",Root,new Vector3(8,3.28f,lampZ),new Vector3(.35f,.074f,2.48f),cream);
                    var light=WorldArt.Group("Carriage lamp light",Root,new Vector3(8,3.04f,lampZ)).gameObject.AddComponent<Light>();
                    light.type=LightType.Point;light.range=6.4f;light.intensity=.80f;light.color=WorldArt.Hex(0xf4e3c5);light.shadows=LightShadows.None;
                }
                art.Box("Platform board",Root,new Vector3(4.55f,.13f,z),new Vector3(2,.24f,3.9f),timber,true);
                art.Box("Boarding threshold",Root,new Vector3(5.25f,.254f,z),new Vector3(.14f,.015f,3.78f),amber);
            }
            PlaceApprovedCoachSeats();
            Landmarks.Add(("Boarding platform",new Vector3(5,0,-15)));
        }
        void Tunnel()
        {
            bool lab=spec.biome=="lab";
            for(int z=-9;z<57;z+=9)
            {
                foreach(int x in new[]{-7,7}) { art.Box("Gallery column",Root,new Vector3(x,2.5f,z),new Vector3(.8f,5,.8f),lab?steel:concrete,true); }
                art.Box("Gallery header",Root,new Vector3(0,5.15f,z),new Vector3(15,.37f,.8f),steel,true);
                art.Box("Gallery overhead light",Root,new Vector3(0,4.90f,z),new Vector3(1.1f,.15f,.48f),cream);
                if(lab)art.Box("Lab status panel",Root,new Vector3(6,1.37f,z+.8f),new Vector3(.9f,2.75f,.32f),glass);
            }
            art.Label(lab?"NETWORK CORE / LAB":"SMUGGLING TUNNEL",Root,new Vector3(0,5.16f,-9.45f),13,cream,0);
            Landmarks.Add((lab?"Laboratory gallery":"Rail gallery",new Vector3(0,0,12)));
        }
        void Tower()
        {
            Hall("TRANSMITTER",-16,21,17,12,5,steel,false);
            var p=new Vector3(10,0,34);
            foreach(float s in new[]{-1f,1f}) art.Beam("Mast rib",Root,p+new Vector3(s*2,0,0),p+new Vector3(0,15,0),.25f,steel,true);
            for(float y=1;y<13;y+=2) art.Beam("Mast crossbar",Root,p+new Vector3(-1.6f+y*.10f,y,0),p+new Vector3(1.6f-y*.10f,y,0),.16f,steel);
        }
        void BatchLandscape()
        {
            // Batch in spatial chunks. Combining the whole 134-188 m map into
            // one set of meshes would defeat frustum culling on weak GPUs.
            const float chunkSize=28f;
            var chunks=new Dictionary<(int,int),List<GameObject>>();
            foreach(var mesh in Root.GetComponentsInChildren<MeshRenderer>(false))
            {
                var tr=mesh.transform;
                if(!mesh.enabled || tr==Gate||tr==CellDoor || cellBars&&tr.IsChildOf(cellBars) || checkpointVisual&&tr.IsChildOf(checkpointVisual) || tr.name=="Procedural terrain" || tr.name=="Carriage glass pane")continue;
                if(tr.TryGetComponent<TextMesh>(out _))continue;
                if(!tr.TryGetComponent<MeshFilter>(out var filter)||!filter.sharedMesh)continue;
                var bounds=mesh.bounds;
                if(bounds.size.x>chunkSize||bounds.size.z>chunkSize)continue;
                bool transparent=false;
                foreach(var material in mesh.sharedMaterials)
                    if(material&&material.renderQueue>=3000){transparent=true;break;}
                if(transparent)continue;
                var key=(Mathf.FloorToInt((bounds.center.x+Extent)/chunkSize),Mathf.FloorToInt((bounds.center.z+Extent)/chunkSize));
                if(!chunks.TryGetValue(key,out var statics)){statics=new List<GameObject>();chunks.Add(key,statics);}
                statics.Add(tr.gameObject);
            }
            foreach(var pair in chunks)
            {
                if(pair.Value.Count<2)continue;
                var chunkRoot=WorldArt.Group("Static batch "+pair.Key.Item1+"_"+pair.Key.Item2,Root,
                    new Vector3(-Extent+(pair.Key.Item1+.5f)*chunkSize,0,-Extent+(pair.Key.Item2+.5f)*chunkSize));
                StaticBatchingUtility.Combine(pair.Value.ToArray(),chunkRoot.gameObject);
            }
        }
        public bool InPlayableArea(Vector3 p) => Mathf.Abs(p.x)<Extent-1 && p.z < Extent-1 && p.z>-Extent-2 && p.y > -1.45f;
        public void Release() { if(sky) UnityEngine.Object.Destroy(sky); if(waterMaterial) UnityEngine.Object.Destroy(waterMaterial); }
    }
}
