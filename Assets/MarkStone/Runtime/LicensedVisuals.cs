using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MarkStone
{
    public sealed class LicensedVisuals
    {
        static readonly string GuardFile="Licensed/Guard/Grab3DGuard";
        static GameObject crateModel, vehicleModel;
        static bool crateLoaded, vehicleLoaded;
        static readonly Dictionary<string,(GameObject prefab,Dictionary<string,AnimationClip> clips)> castAssets=new Dictionary<string,(GameObject,Dictionary<string,AnimationClip>)>();
        static readonly Dictionary<string,GameObject> weaponModels=new Dictionary<string,GameObject>();
        readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();

        public Transform PlaceNature(bool tree,Transform parent,Vector3 position,Quaternion rotation,Vector3 scale)
        {
            string file=tree?"JacarandaTree":"NamaqualandRock";
            string resource="Licensed/Nature/"+file;
            if(!natureModels.TryGetValue(resource,out var asset))
            {
                asset=Resources.Load<GameObject>(resource);natureModels.Add(resource,asset);
            }
            if(!asset)return null;
            var root=Object.Instantiate(asset,parent,false);
            root.name=tree?"Poly Haven Jacaranda":"Poly Haven Namaqualand rocks";
            var tr=root.transform;tr.localPosition=position;tr.localRotation=rotation;tr.localScale=scale;
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                if(!tree){r.sharedMaterial=Painted("Licensed/Nature/","Boulder",Color.white);continue;}
                var slots=r.sharedMaterials;
                for(int i=0;i<slots.Length;i++)
                {
                    var tag=slots[i]?slots[i].name.ToLowerInvariant():"";
                    string stem=tag.Contains("leaves")?"JacarandaLeaves":tag.Contains("branches")?"JacarandaBranches":"JacarandaTrunk";
                    slots[i]=Painted("Licensed/Nature/",stem,Color.white);
                }
                r.sharedMaterials=slots;
            }
            return tr;
        }
        public Transform PlaceWatchtower(Transform parent,Vector3 position,float yaw,Vector3 aim)
        {
            const string path="Licensed/Prison/";
            GameObject Load(string name)
            {
                string resource=path+name;
                if(!natureModels.TryGetValue(resource,out var obj))
                {obj=Resources.Load<GameObject>(resource);natureModels.Add(resource,obj);}
                return obj;
            }
            var prefab=Load("NolarthWatchtower");var physical=Load("NolarthWatchtowerCollision");
            if(!prefab||!physical)return null;
            var root=Object.Instantiate(prefab,parent,false);root.name="Nolarth steel observation tower";
            var tr=root.transform;tr.localPosition=position;tr.localRotation=Quaternion.Euler(0,yaw,0);
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                var slots=r.sharedMaterials;
                for(int i=0;i<slots.Length;i++)
                {
                    var n=slots[i]?slots[i].name.ToLowerInvariant():"";
                    string stem=n.Contains("grid")?"TowerGrid":n.Contains("kit")||n.Contains("emitter")?"TowerKit":"TowerFrame";
                    if(n.Contains("glass"))slots[i]=WindowPaint();
                    else slots[i]=Painted(path,stem,Color.white);
                }
                r.sharedMaterials=slots;
            }
            var hull=Object.Instantiate(physical,tr,false);hull.name="Tower collision";
            foreach(var filter in hull.GetComponentsInChildren<MeshFilter>())
            {
                if(filter.TryGetComponent<MeshRenderer>(out var invisible))invisible.enabled=false;
                if(filter.sharedMesh)filter.gameObject.AddComponent<MeshCollider>().sharedMesh=filter.sharedMesh;
            }
            var lamp=WorldArt.Group("Observation searchlight",tr,new Vector3(0,9.75f,-1.5f));
            lamp.rotation=Quaternion.LookRotation(aim-lamp.position);
            var light=lamp.gameObject.AddComponent<Light>();light.type=LightType.Spot;light.spotAngle=37;
            light.range=38;light.intensity=1.7f;light.color=new Color(.89f,.94f,1f);light.shadows=LightShadows.None;
            return tr;
        }
        public Transform PlaceScenery(string folder,string file,Transform parent,Vector3 position,Quaternion rotation,Vector3 scale,bool solid=false)
        {
            string path="Licensed/"+folder+"/";
            string resource=path+file;
            if(!natureModels.TryGetValue(resource,out var asset))
            {asset=Resources.Load<GameObject>(resource);natureModels.Add(resource,asset);}
            if(!asset)return null;
            var instance=Object.Instantiate(asset,parent,false);instance.name=file;
            var root=instance.transform;root.localPosition=position;root.localRotation=rotation;root.localScale=scale;
            foreach(var r in instance.GetComponentsInChildren<MeshRenderer>())
            {
                var slots=r.sharedMaterials;
                for(int i=0;i<slots.Length;i++)
                {
                    string tag=slots[i]?slots[i].name:"";
                    if(!tag.StartsWith("Slot",StringComparison.Ordinal)||tag.Length<17)continue;
                    int found=tag.IndexOf("Glass",StringComparison.Ordinal), prefix=found<0?0:found+11;
                    if(prefix==0){found=tag.IndexOf("Opaque",StringComparison.Ordinal);if(found<0)found=tag.IndexOf("Cutout",StringComparison.Ordinal);prefix=found<0?0:found+12;}
                    if(prefix==0||tag.Length<prefix)continue;
                    var key=tag.Substring(0,prefix);
                    if(key.Contains("Glass")){slots[i]=WindowPaint();continue;}
                    var tint=Color.white;
                    if(ColorUtility.TryParseHtmlString("#"+key.Substring(key.Length-6),out var rgba))tint=rgba;
                    slots[i]=Painted(path,file+key,tint);
                }
                r.sharedMaterials=slots;
                if(solid&&r.TryGetComponent<MeshFilter>(out var filter)&&filter.sharedMesh)
                {
                    if(folder=="Detail"){var box=r.gameObject.AddComponent<BoxCollider>();box.center=filter.sharedMesh.bounds.center;box.size=filter.sharedMesh.bounds.size;}
                    else r.gameObject.AddComponent<MeshCollider>().sharedMesh=filter.sharedMesh;
                }
            }
            return root;
        }
        public Transform PlaceBuilding(bool adobe,Transform parent,Vector3 position,Quaternion rotation)
        {
            var file=adobe?"TevyAdobeHouse":"FarmMachineryShed";
            string resource="Licensed/Buildings/"+file;
            if(!natureModels.TryGetValue(resource,out var asset))
            {
                asset=Resources.Load<GameObject>(resource);natureModels.Add(resource,asset);
            }
            if(!asset)return null;
            var root=Object.Instantiate(asset,parent,false);
            var tr=root.transform;tr.localPosition=position;tr.localRotation=rotation;
            tr.localScale=Vector3.one*(adobe?.76f:.70f);
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                if(adobe)r.sharedMaterial=Painted("Licensed/Buildings/","AdobeHouse",Color.white);
                if(r.TryGetComponent<MeshFilter>(out var filter)&&filter.sharedMesh)
                {
                    var collider=r.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=filter.sharedMesh;
                }
            }
            return tr;
        }
        static readonly Dictionary<string,GameObject> natureModels=new Dictionary<string,GameObject>();

        Material Painted(string folder,string stem,Color tint)
        {
            var key=folder+"|"+stem+"|"+ColorUtility.ToHtmlStringRGB(tint);
            if(materials.TryGetValue(key,out var existing))return existing;
            var shader=Shader.Find((stem=="JacarandaLeaves"||stem=="TowerGrid"||stem.Contains("Cutout"))?"MarkStone/Foliage Cutout":"MarkStone/Licensed Surface")??Shader.Find("Standard");
            if(!shader)return null;
            var paint=new Material(shader){name=stem+" game material",color=tint};
            var albedo=Resources.Load<Texture2D>(folder+stem+"Albedo");var normal=Resources.Load<Texture2D>(folder+stem+"Normal");
            if(stem=="TowerGrid"&&!normal)normal=Resources.Load<Texture2D>(folder+"TowerFrameNormal");
            if(albedo)paint.SetTexture("_MainTex",albedo);if(normal)paint.SetTexture("_BumpMap",normal);
            if(stem=="TowerFrame"||stem=="TowerKit"||stem.Contains("Slot"))
            {
                var emission=Resources.Load<Texture2D>(folder+stem+"Emission");
                if(emission&&paint.HasProperty("_EmissiveMap"))paint.SetTexture("_EmissiveMap",emission);
            }
            materials.Add(key,paint);
            return paint;
        }
        public GuardModel SpawnGuard(Transform holder,int variation,string biome)
        {
            Color tint=biome=="desert"||biome=="dawn"?new Color(.97f,.93f,.82f):biome=="dock"||biome=="coast"?new Color(.84f,.93f,.96f):Color.white;
            return SpawnCast(holder,"Patrol",GuardFile,"Licensed/Guard/","Guard",tint*Color.Lerp(Color.white,new Color(.83f,.90f,.94f),variation%4*.19f),variation);
        }
        public GuardModel SpawnCast(Transform holder,string name)
        {
            const string folder="Licensed/Characters/";
            return name switch
            {
                "Mark Stone"=>SpawnCast(holder,name,GuardFile,"Licensed/Guard/","Guard",Color.white,0),
                "Sarah Hale"=>SpawnCast(holder,name,folder+"SarahRig",folder,"Sarah",Color.white,0),
                "Damian Ross"=>SpawnCast(holder,name,folder+"DamianRig",folder,"Damian",Color.white,0),
                _=>null
            };
        }
        GuardModel SpawnCast(Transform holder,string name,string resource,string folder,string stem,Color tint,int variation)
        {
            if(!castAssets.TryGetValue(resource,out var asset))
            {
                var clips=new Dictionary<string,AnimationClip>(StringComparer.OrdinalIgnoreCase);
                foreach(var clip in Resources.LoadAll<AnimationClip>(resource))
                    foreach(string label in new[]{"idle","walk","run"})
                        if(clip.name.Trim().EndsWith(label,StringComparison.OrdinalIgnoreCase)&&clip.legacy)clips[label]=clip;
                asset=(Resources.Load<GameObject>(resource),clips);castAssets.Add(resource,asset);
            }
            if(!asset.prefab||asset.clips.Count!=3)return null;
            var clipByName=asset.clips;
            var root=Object.Instantiate(asset.prefab,holder,false);
            root.name=name+" / Grab3D visual";
            var meshes=root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if(meshes.Length<1){Object.Destroy(root);return null;}
            var paint=Painted(folder,stem,tint);
            foreach(var m in meshes)
            {
                m.sharedMaterial=paint;m.updateWhenOffscreen=false;
                var b=m.localBounds;b.Expand(new Vector3(.32f,.49f,.40f));m.localBounds=b;
            }
            var animation=root.GetComponent<Animation>()??root.AddComponent<Animation>();
            animation.Stop();animation.playAutomatically=false;animation.wrapMode=WrapMode.Loop;animation.cullingType=AnimationCullingType.BasedOnRenderers;
            foreach(var item in clipByName)
            {
                if(animation.GetClip(item.Key)!=item.Value){if(animation.GetClip(item.Key))animation.RemoveClip(item.Key);animation.AddClip(item.Value,item.Key);}
                animation[item.Key].wrapMode=WrapMode.Loop;
            }
            animation.Play("idle");
            var idleState=animation["idle"];idleState.normalizedTime=(variation%5)*.15f;animation.Sample();
            return new GuardModel(root.transform,animation);
        }
        public Transform PlaceCrate(Transform parent,Vector3 position,Quaternion rotation,float size,bool solid)
        {
            if(!crateLoaded){crateLoaded=true;crateModel=Resources.Load<GameObject>("Licensed/Crate/PolyHavenCrate");}
            if(!crateModel)return null;
            var model=Object.Instantiate(crateModel,parent,false);model.name="Poly Haven olive field crate";
            var tr=model.transform;tr.localPosition=position;tr.localRotation=rotation;tr.localScale=Vector3.one*size;
            var paint=Painted("Licensed/Crate/","Crate",Color.white);
            foreach(var mesh in model.GetComponentsInChildren<MeshRenderer>())mesh.sharedMaterial=paint;
            if(solid){var col=model.AddComponent<BoxCollider>();col.center=new Vector3(0,.15f,0);col.size=new Vector3(.81f,.30f,.54f);}
            return tr;
        }
        public Transform SpawnWeapon(string kind,Transform parent)
        {
            if(!weaponModels.TryGetValue(kind,out var prefab))
            {
                var file=kind.Length>0?char.ToUpperInvariant(kind[0])+kind.Substring(1)+"Model":"";
                prefab=Resources.Load<GameObject>("Licensed/Weapons/"+file);weaponModels.Add(kind,prefab);
            }
            if(!prefab)return null;
            var root=Object.Instantiate(prefab,parent,false);
            root.name="Approved "+kind+" view model";
            // Detect imported long-axis orientation with the off-center barrel end.
            var renders=root.GetComponentsInChildren<MeshRenderer>(true);
            if(renders.Length==0){Object.Destroy(root);return null;}
            float positive=0,negative=0;
            foreach(var r in renders)
            {
                if(!r.TryGetComponent<MeshFilter>(out var filter)||!filter.sharedMesh)continue;
                var b=filter.sharedMesh.bounds;var pivot=r.transform;
                for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)
                {
                    var q=b.center+Vector3.Scale(b.extents,new Vector3(x,y,z));
                    var local=parent.InverseTransformPoint(pivot.TransformPoint(q));
                    positive=Mathf.Max(positive,local.z);negative=Mathf.Max(negative,-local.z);
                }
                if(kind!="rifle")continue;
                var slots=r.sharedMaterials;
                for(int i=0;i<slots.Length;i++)
                {
                    var mat=slots[i];if(!mat)continue;var n=mat.name.ToLowerInvariant();
                    var suffix=n.Contains("riflewood")?"Wood":n.Contains("rifletrim")?"Trim":"Body";
                    slots[i]=Painted("Licensed/Weapons/","Rifle"+suffix,Color.white);
                }
                r.sharedMaterials=slots;
            }
            if(negative>positive)root.transform.localRotation=Quaternion.Euler(0,180,0)*root.transform.localRotation;
            foreach(var renderer in renders){renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;}
            return root.transform;
        }
        public VehicleModel SpawnVehicle(Transform parent)
        {
            if(!vehicleLoaded){vehicleLoaded=true;vehicleModel=Resources.Load<GameObject>("Licensed/Vehicle/MilitaryUtility4x4");}
            if(!vehicleModel)return null;
            var root=Object.Instantiate(vehicleModel,parent,false);root.name="tevy military 4x4 visual";
            var model=new VehicleModel(root.transform);
            if(!model.Valid){Object.Destroy(root);return null;}
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var slots=r.sharedMaterials;
                for(int i=0;i<slots.Length;i++)
                {
                    var old=slots[i];var n=old?old.name.ToLowerInvariant():"";var node=r.transform.name.ToLowerInvariant();
                    if(n.Contains("glass"))slots[i]=WindowPaint();
                    else if(node.Contains("wheel")||node.Contains("steer")||n.Contains("tyre")||n.Contains("tire"))slots[i]=Painted("Licensed/Vehicle/","VehicleTire",Color.white);
                    else slots[i]=Painted("Licensed/Vehicle/","VehicleBody",Color.white);
                }
                r.sharedMaterials=slots;
            }
            return model;
        }
        internal Material WindowPaint()
        {
            const string key="utility glass";
            if(materials.TryGetValue(key,out var old))return old;
            var shader=Shader.Find("MarkStone/Vehicle Glass");if(!shader)return null;
            var m=new Material(shader);materials.Add(key,m);return m;
        }
        public static void ClearLoadedCaches()
        {
            natureModels.Clear();castAssets.Clear();weaponModels.Clear();
            crateModel=null;vehicleModel=null;crateLoaded=false;vehicleLoaded=false;
        }
        public void Release(){foreach(var m in materials.Values)if(m)Object.Destroy(m);materials.Clear();}
    }
    public sealed class VehicleModel
    {
        public readonly Transform Root;
        readonly Transform[] wheels=new Transform[4],steer=new Transform[2];
        readonly Quaternion[] wheelRot=new Quaternion[4],steerRot=new Quaternion[2];
        public bool Valid {get;}
        public VehicleModel(Transform root)
        {
            Root=root;var nodes=root.GetComponentsInChildren<Transform>(true);
            Transform Find(string n)=>Array.Find(nodes,t=>string.Equals(t.name,n,StringComparison.OrdinalIgnoreCase));
            var keys=new[]{"wheel_FL","wheel_FR","wheel_RL","wheel_RR"};
            for(int i=0;i<4;i++){wheels[i]=Find(keys[i]);if(!wheels[i])return;wheelRot[i]=wheels[i].localRotation;}
            for(int i=0;i<2;i++){steer[i]=Find(i==0?"steer_FL":"steer_FR");if(!steer[i])return;steerRot[i]=steer[i].localRotation;}
            var front=Root.InverseTransformPoint(wheels[0].position);var rear=Root.InverseTransformPoint(wheels[2].position);
            if(front.z<rear.z)Root.localRotation=Quaternion.Euler(0,180,0);
            Valid=true;
        }
        public void Pose(float steering,float roll)
        {
            for(int i=0;i<2;i++)steer[i].localRotation=steerRot[i]*Quaternion.Euler(0,steering*27,0);
            for(int i=0;i<4;i++)wheels[i].localRotation=wheelRot[i]*Quaternion.Euler(roll,0,0);
        }
    }
    public sealed class GuardModel
    {
        public readonly Transform Root;
        readonly Animation animation;
        string mode="idle";
        public GuardModel(Transform root,Animation motion){Root=root;animation=motion;}
        public void Pose(float speed,bool alerted)
        {
            if(rifle)rifle.Alerted=alerted;
            var next=speed<(mode=="idle"?.45f:.2f)?"idle":alerted&&speed>2.1f?"run":"walk";
            if(next!=mode){mode=next;animation.CrossFade(mode,.15f);}
            animation[mode].speed=mode=="idle"?1:Mathf.Clamp(speed/(mode=="walk"?1.82f:3.5f),.50f,1.24f);
        }
        GuardRifle rifle;
        public void Arm(WorldArt art,Transform guard){rifle=Root.gameObject.AddComponent<GuardRifle>();rifle.Setup(art,guard);}
        public void Freeze(){animation.enabled=false;if(rifle)rifle.Drop();}
    }
}
