using System.Collections.Generic;
using UnityEngine;

namespace MarkStone
{
    public sealed class WeaponBelt
    {
        sealed class Spec
        {
            public readonly string Label;public readonly int Capacity,Spare,Pellets;public readonly float Rate,Reload,Damage,Range,Spread;public readonly bool Repeat;
            public Spec(string label,int capacity,int spare,float rate,float reload,float damage,float range,float spread,bool repeat=false,int pellets=1)
            {Label=label;Capacity=capacity;Spare=spare;Rate=rate;Reload=reload;Damage=damage;Range=range;Spread=spread;Repeat=repeat;Pellets=pellets;}
        }
        sealed class Slot { public int loaded, reserve; }
        static readonly Dictionary<string,Spec> specs=new Dictionary<string,Spec>
        {
            {"pistol",new Spec("Suppressed pistol",12,36,.235f,1.05f,36,55,.011f)},
            {"rifle",new Spec("Assault rifle",30,90,.12f,1.2f,29,85,.020f,true)},
            {"sniper",new Spec("Sniper rifle",5,20,.85f,1.56f,93,135,.003f)},
            {"shotgun",new Spec("Shotgun",6,24,.59f,1.2f,16,34,.065f,false,7)}
        };
        readonly StonePlayer player;readonly WorldArt art; readonly Transform holder;
        readonly Dictionary<string,Slot> slots=new Dictionary<string,Slot>();
        Transform model,supportHand; Vector3 supportRest; Quaternion supportRotation;
        int combo;float comboTimer,runBlend,aimHeight=-.13f,cooldown,reload,queued,kick,swap,melee,aimBlend,wallBlend,idlePhase; bool aim;
        public string CurrentId {get;private set;}="none";
        public string Label => specs.TryGetValue(CurrentId,out var s)?s.Label:"Hands";
        public int Loaded => slots.TryGetValue(CurrentId,out var s)?s.loaded:0;
        public int Reserve => slots.TryGetValue(CurrentId,out var s)?s.reserve:0;
        public bool IsAiming => aim;
        public bool Reloading => reload>0;
        public bool Owns(string id) => slots.ContainsKey(id);
        // Checkpoint support: exact magazine/reserve per weapon, so retrying
        // cannot refill ammunition for free.
        public string AmmoSnapshot(string id) => slots.TryGetValue(id,out var s)?id+":"+s.loaded+":"+s.reserve:null;
        public void RestoreAmmo(string snapshot)
        {
            if(string.IsNullOrEmpty(snapshot))return;
            var parts=snapshot.Split(':');
            if(parts.Length!=3||!slots.TryGetValue(parts[0],out var slot))return;
            if(int.TryParse(parts[1],out var loaded))slot.loaded=Mathf.Clamp(loaded,0,specs[parts[0]].Capacity);
            if(int.TryParse(parts[2],out var reserve))slot.reserve=Mathf.Clamp(reserve,0,specs[parts[0]].Spare*3);
        }
        public bool UsesLicensedModel {get;private set;}

        public WeaponBelt(StonePlayer player,WorldArt art,Transform root)
        {
            this.player=player;this.art=art;holder=WorldArt.Group("Weapon view model",root,Vector3.zero);
            Rebuild();
        }
        public void Give(string id,bool equip=true)
        {
            if(!specs.TryGetValue(id,out var after))return;
            if(slots.TryGetValue(id,out var prior))prior.reserve=Mathf.Min(after.Spare*3,prior.reserve+after.Capacity);
            else slots[id]=new Slot{loaded=after.Capacity,reserve=after.Spare};
            if(equip)Equip(id);
        }
        public void Refill()
        {
            foreach(var pair in slots)pair.Value.reserve=Mathf.Min(specs[pair.Key].Spare*3,pair.Value.reserve+specs[pair.Key].Capacity);
        }
        public void Equip(string id)
        {
            if(id==CurrentId||id!="none"&&!slots.ContainsKey(id))return;
            CurrentId=id;ResetTransient();swap=.18f;Rebuild();
        }
        public void ResetTransient(){aim=false;reload=0;queued=0;melee=0;cooldown=0;kick=0;aimBlend=0;wallBlend=0;}
        void Rebuild()
        {
            if(model){model.gameObject.SetActive(false);Object.Destroy(model.gameObject);}
            model=WorldArt.Group("Portable item: "+Label,holder,Vector3.zero);
            Color metal=WorldArt.Hex(0x505c61),black=WorldArt.Hex(0x303d42),trim=WorldArt.Hex(0x848a83);
            Color glove=WorldArt.Hex(CurrentId=="none"?0xaa775c:0x555851),sleeve=WorldArt.Hex(0x586b73);
            UsesLicensedModel=false;supportHand=null;
            if(CurrentId=="none")
            {
                CharacterVisual.Hand(art,model,new Vector3(-.13f,.016f,.24f),Quaternion.Euler(30,3,24),glove,sleeve,.95f,-1);
                CharacterVisual.Hand(art,model,new Vector3(.098f,.001f,.29f),Quaternion.Euler(26,-8,-18),glove,sleeve,1f,1);
            }
            else
            {
                float length=CurrentId=="pistol"? .36f:CurrentId=="sniper"? .73f:.59f;
                bool compact=CurrentId=="pistol";
                UsesLicensedModel=art.Licensed.SpawnWeapon(CurrentId,model);
                if(!UsesLicensedModel)
                {
                art.Box("Receiver",model,new Vector3(0,.045f,.21f),new Vector3(compact? .058f:.075f,.074f,compact? .245f:.31f),metal);
                art.Box("Grip",model,new Vector3(.004f,-.035f,.105f),new Vector3(.053f,.153f,.074f),black).localRotation=Quaternion.Euler(-19,0,0);
                var barrel=art.Shape("Visible barrel and shroud",PrimitiveType.Cylinder,model,new Vector3(0,.045f,.17f+length*.43f),new Vector3(.053f,length*.46f,.053f),black,false,true);
                barrel.localRotation=Quaternion.Euler(90,0,0);
                art.Box("Sight base",model,new Vector3(0,.092f,.13f),new Vector3(.032f,.025f,.056f),black);
                art.Box("Sight dot",model,new Vector3(0,.106f,.13f),new Vector3(.007f,.008f,.008f),trim);
                if(!compact)
                {
                    art.Box("Stock",model,new Vector3(0,.002f,-.015f),new Vector3(.064f,.104f,.24f),black);
                    art.Box("Fore end",model,new Vector3(0,.031f,.383f),new Vector3(.094f,.089f,.23f),metal);
                    if(CurrentId=="sniper")art.Shape("Optic",PrimitiveType.Capsule,model,new Vector3(0,.113f,.21f),new Vector3(.057f,.088f,.057f),black).localRotation=Quaternion.Euler(90,0,0);
                }
                }
                aimHeight=SightHeight();
                CharacterVisual.Hand(art,model,new Vector3(.034f,-.046f,.096f),Quaternion.Euler(-16,13,-60),glove,sleeve,.9f,1);
                supportHand=CharacterVisual.Hand(art,model,new Vector3(compact?-.042f:-.05f,-.055f,compact? .146f:.391f),Quaternion.Euler(4,-10,61),glove,sleeve,.92f,-1);
                supportRest=supportHand.localPosition;supportRotation=supportHand.localRotation;
            }
            foreach(var t in model.GetComponentsInChildren<Transform>(true))t.gameObject.layer=StonePlayer.ViewLayer;
        }
        // Holder height that puts the top of the current gun just under the
        // screen centre while aiming. Called before the hands are added.
        float SightHeight()
        {
            float top=0;
            foreach(var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                if(!filter.sharedMesh)continue;
                var b=filter.sharedMesh.bounds;
                for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)
                    top=Mathf.Max(top,model.InverseTransformPoint(filter.transform.TransformPoint(b.center+Vector3.Scale(b.extents,new Vector3(x,y,z)))).y);
            }
            return Mathf.Clamp(-top-.012f,-.19f,-.07f);
        }
        void Cycle(int step)
        {
            var order=new[]{"none","pistol","rifle","sniper","shotgun"};
            int at=System.Array.IndexOf(order,CurrentId);
            for(int i=1;i<order.Length;i++)
            {
                var id=order[((at+step*i)%order.Length+order.Length)%order.Length];
                if(id=="none"||slots.ContainsKey(id)){Equip(id);return;}
            }
        }
        void StartReload()
        {
            if(!specs.TryGetValue(CurrentId,out var spec)||reload>0||slots[CurrentId].reserve==0||slots[CurrentId].loaded==spec.Capacity)return;
            reload=spec.Reload;player.Game.Sound.Tap(.09f,320,.10f);
        }
        public void Simulate(float dt,float speed,float phase)
        {
            if(!player.Game.IsPlaying)return;
            if(Input.GetKeyDown(KeyCode.Alpha1))Equip("pistol");if(Input.GetKeyDown(KeyCode.Alpha2))Equip("rifle");
            if(Input.GetKeyDown(KeyCode.Alpha3))Equip("sniper");if(Input.GetKeyDown(KeyCode.Alpha4))Equip("shotgun");
            cooldown=Mathf.Max(0,cooldown-dt);queued=Mathf.Max(0,queued-dt);kick=Mathf.MoveTowards(kick,0,dt*5.3f);swap=Mathf.Max(0,swap-dt);
            melee=Mathf.Max(0,melee-dt);aim=CurrentId!="none"&&reload<=0&&Input.GetMouseButton(1);
            if(Input.GetKeyDown(KeyCode.R))StartReload();
            // 5 = bare hands (left click punches), wheel cycles, middle click punches with any weapon.
            if(Input.GetKeyDown(KeyCode.Alpha5))Equip("none");
            float wheel=Input.mouseScrollDelta.y;if(Mathf.Abs(wheel)>.01f)Cycle(wheel>0?-1:1);
            if(Input.GetMouseButtonDown(2)&&cooldown<=0&&melee<=0)Melee();
            if(reload>0)
            {
                reload-=dt;if(reload<=0&&slots.TryGetValue(CurrentId,out var slot))
                {int n=Mathf.Min(slot.reserve,specs[CurrentId].Capacity-slot.loaded);slot.reserve-=n;slot.loaded+=n;reload=0;}
            }
            if(Input.GetMouseButtonDown(0))queued=.2f;
            if(Input.GetKeyDown(KeyCode.F)||CurrentId=="none"&&queued>0){if(cooldown<=0&&melee<=0)Melee();queued=0;}
            comboTimer=Mathf.Max(0,comboTimer-dt);
            if(Input.GetKeyDown(KeyCode.G)&&cooldown<=0&&melee<=0)Melee(true);
            if(specs.TryGetValue(CurrentId,out var spec)&&reload<=0&&cooldown<=0&&swap<=0&&(queued>0||spec.Repeat&&Input.GetMouseButton(0)))Fire(spec);
            // Presentation only: keep aim spread, shot rays, ammo and timings unchanged.
            aimBlend=Mathf.MoveTowards(aimBlend,aim&&reload<=0?1:0,dt*(aim?6.8f:9f));
            idlePhase+=dt;
            float step=Mathf.Clamp01(speed/5)*Mathf.Lerp(.019f,.005f,aimBlend);
            float reloadArc=reload>0&&specs.TryGetValue(CurrentId,out var active)?
                Mathf.Sin(Mathf.Clamp01(1-reload/active.Reload)*Mathf.PI):0;
            float presentationKick=CurrentId=="pistol"?.76f:CurrentId=="rifle"?.62f:CurrentId=="shotgun"?1.36f:1.10f;
            Vector3 local=new Vector3(Mathf.Lerp(.15f,.008f,aimBlend),Mathf.Lerp(-.166f,aimHeight,aimBlend),.29f);
            local.y+=Mathf.Cos(phase*2)*step*.65f+Mathf.Sin(idlePhase*1.9f)*.0025f-reloadArc*.105f-swap*.17f;
            local.x+=Mathf.Sin(phase)*step*.58f-reloadArc*.025f;
            local.x+=(combo%2==0?-1:1)*Mathf.Sin(melee*10)*.09f;local.z+=Mathf.Sin(melee*10)*.16f-kick*.058f*presentationKick;
            // Weapon swings down and across while sprinting.
            runBlend=Mathf.MoveTowards(runBlend,speed>4.6f&&!aim&&reload<=0&&kick<=0?1:0,dt*6);
            local+=new Vector3(-.045f+Mathf.Sin(phase)*.016f,-.055f+Mathf.Abs(Mathf.Cos(phase))*.018f,-.03f)*runBlend;
            Vector3 dir=player.Eye.transform.forward;
            float room=0;
            if(Physics.Raycast(player.Eye.transform.position,dir,out var near,.70f,StonePlayer.WorldMask,QueryTriggerInteraction.Ignore))room=Mathf.InverseLerp(.67f,.19f,near.distance);
            wallBlend=Mathf.MoveTowards(wallBlend,room,dt*(room>wallBlend?12:6));
            local.y-=wallBlend*.096f;local.z-=wallBlend*.065f;
            float damping=1-Mathf.Exp(-dt*17);
            holder.localPosition=Vector3.Lerp(holder.localPosition,local,damping);
            holder.localRotation=Quaternion.Slerp(holder.localRotation,Quaternion.Euler(-kick*11*presentationKick+reloadArc*17+wallBlend*13,reloadArc*-9,(1-aimBlend)*-3+reloadArc*16+Mathf.Sin(phase)*step*65)*Quaternion.Euler(14*runBlend,-28*runBlend,8*runBlend),damping);
            if(supportHand)
            {
                supportHand.localPosition=supportRest+new Vector3(-.028f,-.085f,CurrentId=="pistol"?-.025f:-.11f)*reloadArc;
                supportHand.localRotation=Quaternion.Slerp(supportRotation,supportRotation*Quaternion.Euler(38,-16,11),reloadArc);
            }
        }
        // F chains two punches and a heavy finisher; G is a kick that pushes further.
        void Melee(bool kickAttack=false)
        {
            combo=comboTimer>0&&!kickAttack?(combo+1)%3:0;comboTimer=.9f;
            bool finisher=combo==2;
            melee=.32f;cooldown=kickAttack?.7f:finisher?.55f:.3f;var e=player.Eye.transform;
            if(Physics.SphereCast(e.position,.28f,e.forward,out var hit,kickAttack?2.1f:1.8f,StonePlayer.WorldMask|(1<<StonePlayer.GuardLayer)|(1<<StonePlayer.VehicleLayer),QueryTriggerInteraction.Ignore))
            {
                var guard=hit.collider.GetComponentInParent<PatrolGuard>();
                if(guard&&guard.Alive)
                {
                    guard.Shove(e.forward,kickAttack?1.1f:finisher?.8f:.25f);
                    guard.Hit(kickAttack?30:finisher?70:35,player.transform.position);
                    player.Game.Sound.Tap(.1f,finisher||kickAttack?70:120,.3f);
                }
            }
            player.Recoil(finisher||kickAttack?.9f:.35f);
            player.Game.Sound.Tap(.055f,135,.12f);player.Game.ReportNoise(player.transform.position,4,1);
        }
        void Fire(Spec spec)
        {
            queued=0;var slot=slots[CurrentId];
            if(slot.loaded<=0){StartReload();cooldown=.22f;return;}
            slot.loaded--;cooldown=spec.Rate;kick=1;bool connected=false;
            var e=player.Eye.transform;
            Vector3 muzzle=e.position+e.forward*.55f+e.right*.10f-e.up*.07f;
            for(int i=0;i<spec.Pellets;i++)
            {
                Vector2 spread=Random.insideUnitCircle*spec.Spread*(aim? .35f:1f);
                Vector3 ray=(e.forward+e.right*spread.x+e.up*spread.y).normalized;
                Vector3 end=e.position+ray*Mathf.Min(spec.Range,70f);
                if(Physics.Raycast(e.position,ray,out var hit,spec.Range,StonePlayer.WorldMask|(1<<StonePlayer.GuardLayer)|(1<<StonePlayer.VehicleLayer),QueryTriggerInteraction.Ignore))
                {
                    end=hit.point;
                    var guard=hit.collider.GetComponentInParent<PatrolGuard>();
                    if(guard!=null&&guard.Alive)
                    {
                        // Head shots reward aim; damage falls off past 60% of
                        // effective range so a pistol is not a sniper.
                        float falloff=hit.distance>spec.Range*.6f?Mathf.Lerp(1f,.55f,(hit.distance-spec.Range*.6f)/Mathf.Max(1f,spec.Range*.4f)):1f;
                        bool head=hit.point.y-guard.transform.position.y>1.42f;
                        BloodFx.Burst(art,guard.transform.parent,hit.point,ray,head);
                        guard.Hit(spec.Damage*falloff*(head?2.2f:1f),player.transform.position);connected=true;
                        if(!guard.Alive)player.Game.Sound.Tap(.12f,head?880:240,.16f);
                    }
                }
                // Short-lived tracer so the player can see where shots land.
                var tracer=art.Beam("Tracer",null,muzzle,end,.011f,WorldArt.Hex(0xffd9a0));
                Object.Destroy(tracer.gameObject,.055f);
            }
            player.Recoil((CurrentId=="shotgun"?1.6f:CurrentId=="sniper"?1.8f:CurrentId=="rifle"?.45f:.6f)*(aim?.6f:1f));
            var flash=WorldArt.Group("Muzzle flash",null,muzzle).gameObject.AddComponent<Light>();
            flash.type=LightType.Point;flash.range=CurrentId=="pistol"?3f:6f;flash.intensity=CurrentId=="pistol"?1.1f:2.2f;flash.color=WorldArt.Hex(0xffc27a);
            Object.Destroy(flash.gameObject,.05f);
            player.Game.OnPlayerShot(connected);
            player.Game.Sound.Shot(CurrentId);
            player.Game.ReportNoise(player.transform.position,CurrentId=="pistol"?9:29,1);
        }
    }
}
