using UnityEngine;

namespace MarkStone
{
    public sealed class PatrolGuard : MonoBehaviour
    {
        public bool Alive => health>0&&!incapacitated;
        public bool Boss {get;private set;}
        public static readonly System.Collections.Generic.List<PatrolGuard> Active=new System.Collections.Generic.List<PatrolGuard>();
        public bool Alerted => search>0;
        public SquadRole Role;
        void OnEnable(){Active.Add(this);}
        void OnDisable(){Active.Remove(this);}
        // A punch or kick knocks him back and interrupts him.
        public void Shove(Vector3 direction,float force)
        {
            if(!Alive)return;direction.y=0;body.Move(direction.normalized*force);stagger=Mathf.Max(stagger,.55f);attack=Mathf.Max(attack,.7f);
        }
        // Damian must survive the finale to testify against Hale, so the
        // boss is subdued at zero health instead of killed.
        public bool Incapacitated => incapacitated;
        bool incapacitated;
        CampaignGame game;CharacterController body;CharacterVisual visual;GuardModel guardModel;
        public bool UsesLicensedModel=>guardModel!=null;
        Transform VisualRoot=>guardModel?.Root??visual?.Root;
        Vector3 home,waypoint,lastKnown,smoothed,cachedAvoid,lastAvoidDirection,separation;
        float fallSide=-1,health=100,attack,seen,search,phase,dead,senseTimer,senseElapsed,avoidTimer,farAccum,stagger,stuckTime,sidestep;
        Vector3 stuckAnchor,tactic,fallFrom;Quaternion fallTurn;
        bool cachedSee;
        static readonly Collider[] nearby=new Collider[10];
        static readonly float[] AvoidEven={0f,38,-38,72,-72,105,-105};
        static readonly float[] AvoidOdd={0f,-38,38,-72,72,-105,105};
        int route,index;
        public void Setup(CampaignGame game,Vector3 at,int variation,bool boss)
        {
            this.game=game;Boss=boss;health=boss?380:100;index=variation;phase=variation*.633f;senseTimer=(variation%7)*.013f;
            transform.position=at;home=at;waypoint=at;gameObject.layer=StonePlayer.GuardLayer;
            body=gameObject.AddComponent<CharacterController>();body.radius=.33f;body.height=1.81f;body.center=Vector3.up*.91f;body.stepOffset=.31f;body.minMoveDistance=0;
            guardModel=boss?game.Art.Licensed.SpawnCast(transform,"Damian Ross"):game.Art.Licensed.SpawnGuard(transform,variation,game.Mission.biome);
            guardModel?.Arm(game.Art,transform);
            if(guardModel==null)visual=new CharacterVisual(game.Art,transform,boss?"Damian Ross":"Guard",variation,game.Mission.biome);
        }
        public void Hear(Vector3 place)
        {
            if(!Alive)return;lastKnown=place;search=Mathf.Max(search,5.5f);
        }
        public void Hit(float damage,Vector3 from)
        {
            if(!Alive)return;
            // Shot from the front falls backwards, from behind falls forwards.
            fallSide=Vector3.Dot(transform.forward,from-transform.position)>0?-1:1;
            if(Boss&&health-damage<=0)
            {
                health=1;incapacitated=true;body.enabled=false;guardModel?.Freeze();game.OnGuardDown(this);return;
            }
            health=Mathf.Max(0,health-damage);Hear(from);
            // A solid hit interrupts the guard briefly instead of letting him
            // fire back through it at full speed.
            if(Alive&&damage>=18f){stagger=Mathf.Max(stagger,Boss?.12f:.28f);attack=Mathf.Max(attack,.35f);}
            if(Alive)return;
            body.enabled=false;guardModel?.Freeze();game.OnGuardDown(this);
        }
        public void Simulate(float dt)
        {
            if(!Alive)
            {
                if(dead>1.6f)return;
                var r=VisualRoot;if(r&&dead==0){fallTurn=r.localRotation;fallFrom=r.localPosition;}
                dead+=dt;if(r){float t=Mathf.SmoothStep(0,1,dead/.55f);r.localRotation=Quaternion.Slerp(fallTurn,Quaternion.Euler(88*fallSide,0,0)*fallTurn,t);
                r.localPosition=Vector3.Lerp(fallFrom,new Vector3(0,.18f,0),t);}return;
            }
            // Distant, unalerted guards patrol at about 5 Hz instead of every
            // frame. They cannot see the player past 31 m, so this only saves
            // movement/animation/avoidance work on weak CPUs.
            if(search<=0&&game.Player&&(transform.position-game.Player.transform.position).sqrMagnitude>2704f)
            {
                farAccum+=dt;if(farAccum<.2f)return;
                dt=Mathf.Min(farAccum,.2f);farAccum=0;
            }
            else farAccum=0;
            phase+=dt;attack=Mathf.Max(0,attack-dt);search=Mathf.Max(0,search-dt);stagger=Mathf.Max(0,stagger-dt);sidestep=Mathf.Max(0,sidestep-dt);
            Vector3 follow=game.Player.transform.position,eye=transform.position+Vector3.up*1.52f;
            bool seated=game.Player.IsSeated&&game.Vehicle!=null;
            if(seated)follow=game.Vehicle.transform.position;
            // Aim sight at the cab roof while driving. The old target was
            // inside the hull, so the APC's own collider hid the player
            // from every guard and camera.
            Vector3 delta=follow+Vector3.up*(seated?2.28f:Mathf.Lerp(1.54f,.60f,game.Player.Crouch))-eye;
            float d=delta.magnitude;
            // Stagger line-of-sight raycasts across guards. Movement uses the
            // cached result for at most about a tenth of a second; firing
            // still requires a fresh line-of-sight check.
            senseTimer-=dt;senseElapsed+=dt;avoidTimer=Mathf.Max(0,avoidTimer-dt);
            bool freshSee=false;
            if(senseTimer<=0)
            {
                senseTimer=.09f+(index%5)*.012f;
                cachedSee=d<31 && (d<5 || Vector3.Dot(transform.forward,delta.normalized)>.38f || search>1) && !Physics.Raycast(eye+transform.forward*.15f,delta.normalized,Mathf.Max(.01f,d-.16f),StonePlayer.WorldMask|(1<<StonePlayer.VehicleLayer),QueryTriggerInteraction.Ignore);
                freshSee=cachedSee;
                if(cachedSee){seen+=senseElapsed;lastKnown=follow;if(seen>.43f){search=7;game.RaiseAlert();}}
                else seen=Mathf.Max(0,seen-1.9f*senseElapsed);
                senseElapsed=0;
                if(search>0)tactic=Tactic(cachedSee,d);
                // Cheap separation so patrols do not stack inside each
                // other or inside the player while converging.
                separation=Vector3.zero;
                int found=Physics.OverlapSphereNonAlloc(transform.position+Vector3.up*.9f,.86f,nearby,
                    (1<<StonePlayer.GuardLayer)|(1<<StonePlayer.PlayerLayer),QueryTriggerInteraction.Ignore);
                for(int i=0;i<found;i++)
                {
                    var other=nearby[i].transform;
                    if(other==transform)continue;
                    Vector3 away=transform.position-other.position;away.y=0;
                    float gap=away.magnitude;
                    if(gap>.01f&&gap<.86f)separation+=away.normalized*(.86f-gap)*1.9f;
                }
            }
            bool see=cachedSee;
            // Within arm's reach he strikes; holding Q blocks most of it.
            if(see&&search>0&&!seated&&d<1.8f&&attack<=0)
            {
                attack=Boss?.8f:1.2f;
                game.Player.TakeDamage((Boss?18f:12f)*(Input.GetKey(KeyCode.Q)?.25f:1f));
                game.Sound.Tap(.08f,100,.2f);
            }
            if(freshSee&&search>0&&seen>.28f&&d<19&&attack<=0)
            {
                attack=(Boss? .50f:.88f)+(index%5)*.075f;
                float hit=Boss?15:9;if(d>13)hit*=.65f;if(game.Player.IsSeated)hit*=.35f;
                float accuracy=Mathf.Clamp01((Boss?.82f:.68f)-d*.018f-game.Player.Speed*.035f-(game.Player.Crouch>.5f?.14f:0f));
                bool hitPlayer=Random.value<accuracy;
                if(hitPlayer)game.Player.TakeDamage(hit);
                // Visible enemy tracer: shows the player where fire comes from.
                Vector3 from=eye+transform.forward*.45f-Vector3.up*.12f;
                Vector3 to=follow+Vector3.up*(seated?1.72f:1.15f)+(hitPlayer?Vector3.zero:new Vector3(Random.Range(-1.1f,1.1f),Random.Range(-.5f,.9f),Random.Range(-1.1f,1.1f)));
                var tracer=game.Art.Beam("Guard tracer",null,from,to,.013f,WorldArt.Hex(0xff9a6b));
                Object.Destroy(tracer.gameObject,.07f);
                game.Sound.Shot("enemy",.3f*Mathf.Clamp01(1.15f-d/24f));
            }
            if(search<=0&&((waypoint-transform.position).sqrMagnitude<2.1f||phase>9))
            {
                route++;phase=0;float a=(route%4)*Mathf.PI*.5f+index*.41f;
                waypoint=home+new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*(5+index%4);
                if(!Standable(waypoint))waypoint=home;
            }
            Vector3 target=sidestep>0?waypoint:search>0?(tactic==Vector3.zero?lastKnown:tactic):waypoint;
            if(search<=0)tactic=Vector3.zero;
            Vector3 move=target-transform.position;move.y=0;
            var dir=move.sqrMagnitude>.55f?Avoid(move.normalized):Vector3.zero;
            Vector3 want=(move.sqrMagnitude>.55f?dir*(search>0?Boss?3.5f:2.95f:1.62f)*(stagger>0?.25f:1f):Vector3.zero)+separation;
            smoothed=Vector3.MoveTowards(smoothed,want,dt*11);
            Vector3 prior=transform.position;body.Move((smoothed+Vector3.down*3.4f)*dt);
            var step=transform.position-prior;step.y=0;
            // Stuck recovery: without a NavMesh a guard can wedge on a corner
            // forever. If he wants to move but barely does for 1.2 s, send
            // him to a side point and clear the cached avoidance.
            if(want.sqrMagnitude>.4f&&step.magnitude<.22f*dt)
            {
                if(stuckTime==0)stuckAnchor=transform.position;
                stuckTime+=dt;
                if(stuckTime>1.2f)
                {
                    stuckTime=0;avoidTimer=0;smoothed=Vector3.zero;
                    Vector3 side=Vector3.Cross(Vector3.up,dir)*(index%2==0?1f:-1f);
                    waypoint=transform.position+side*4.5f+dir*1.5f;
                    if(!Standable(waypoint))waypoint=transform.position-side*4.5f+dir*1.5f;
                    if(!Standable(waypoint))waypoint=home;
                    sidestep=1.6f;
                }
            }
            else stuckTime=0;
            Vector3 look=see?delta:smoothed;look.y=0;
            if(look.sqrMagnitude>.04f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(look),dt*7);
            float pace=step.magnitude/Mathf.Max(.001f,dt);
            if(guardModel!=null)guardModel.Pose(pace,search>0);else visual.Pose(pace,dt,see&&search>0);
        }
        // Where an alerted guard goes: strafe in a firefight, back off when
        // badly hurt, flank from his own side, then sweep the last known spot.
        Vector3 Tactic(bool see,float distance)
        {
            Vector3 to=lastKnown-transform.position;to.y=0;
            float range=to.magnitude;
            Vector3 forward=range>.01f?to/range:transform.forward;
            Vector3 side=Vector3.Cross(Vector3.up,forward)*(index%2==0?1f:-1f);
            Vector3 point,fallback=lastKnown;
            if(see&&distance<19)
            {
                fallback=transform.position;
                if(!Boss&&health<40&&distance<16)point=transform.position-forward*4f+side*2f;
                else point=transform.position+side*(Mathf.Sin(Time.time*1.4f+index*1.7f)>0?2.5f:-2.5f);
            }
            else if(Role==SquadRole.Hold&&range<16f)point=transform.position;
            else if(Role==SquadRole.Flank&&range>4f)point=lastKnown+side*7f;
            else if(range>6f)point=lastKnown+side*Mathf.Min(3f,range*.2f);
            else
            {
                float a=Mathf.Floor(Time.time/2f)*2.1f+index;
                point=lastKnown+new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*4f;
            }
            return Standable(point)?point:fallback;
        }
        bool Standable(Vector3 point)
        {
            if(!game.World.InPlayableArea(point)||game.World.HasWater&&point.z<-42)return false;
            if(!Physics.Raycast(new Vector3(point.x,transform.position.y+1.65f,point.z),Vector3.down,out var floor,3.4f,StonePlayer.WorldMask,QueryTriggerInteraction.Ignore))return false;
            if(floor.normal.y<.62f||floor.point.y<-.65f||Mathf.Abs(floor.point.y-transform.position.y)>1.65f)return false;
            Vector3 at=floor.point+Vector3.up*.06f;
            return !Physics.CheckCapsule(at+Vector3.up*.36f,at+Vector3.up*1.46f,.34f,StonePlayer.WorldMask,QueryTriggerInteraction.Ignore);
        }
        Vector3 Avoid(Vector3 dir)
        {
            if(dir.sqrMagnitude<.001f)return Vector3.zero;
            if(avoidTimer>0&&Vector3.Dot(dir,lastAvoidDirection)>.92f)return cachedAvoid;
            avoidTimer=.12f;lastAvoidDirection=dir;cachedAvoid=Vector3.zero;
            var from=transform.position+Vector3.up*.75f;
            foreach(float a in (index%2==0?AvoidEven:AvoidOdd))
            {
                Vector3 check=Quaternion.Euler(0,a,0)*dir;
                var next=transform.position+check*1.2f;
                if(!game.World.InPlayableArea(next)||game.World.HasWater&&next.z<-42)continue;
                if(!Physics.SphereCast(from,.34f,check,out _,.91f,StonePlayer.WorldMask,QueryTriggerInteraction.Ignore)){cachedAvoid=check;break;}
            }
            return cachedAvoid;
        }
    }
}
