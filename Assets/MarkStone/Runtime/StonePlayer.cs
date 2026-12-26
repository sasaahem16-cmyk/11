using UnityEngine;

namespace MarkStone
{
    public sealed class StonePlayer : MonoBehaviour
    {
        public const int PlayerLayer=8, GuardLayer=9, VehicleLayer=10, ViewLayer=11;
        public const int WorldMask=1;
        public CampaignGame Game {get;private set;}
        public Camera Eye {get;private set;}
        public CharacterController Controller {get;private set;}
        public float Yaw {get;private set;}
        public float Pitch {get;private set;}
        public float Health {get;private set;}=100;
        public float Stamina {get;private set;}=100;
        public bool Exhausted {get;private set;}
        public float Speed {get;private set;}
        public float Crouch {get;private set;}
        public bool IsSeated {get;private set;}
        public Vector3 LastSafe {get;private set;}
        public WeaponBelt Weapons {get;private set;}
        Transform view; Camera viewCamera; CharacterVisual legs;
        Vector3 motion;float fall,bob,injury,stepMeter,staminaDelay,airPeak,climb=1;Vector3 climbFrom,climbTo;bool prone,wasGrounded=true;
        public void SetUp(CampaignGame game,WorldArt art)
        {
            Game=game;gameObject.layer=PlayerLayer;
            Controller=gameObject.AddComponent<CharacterController>();Controller.height=1.82f;Controller.center=Vector3.up*.92f;
            Controller.radius=.37f;Controller.stepOffset=.32f;Controller.skinWidth=.045f;Controller.minMoveDistance=0;
            var eye=WorldArt.Group("Gameplay camera",null,Vector3.zero);Eye=eye.gameObject.AddComponent<Camera>();
            Eye.nearClipPlane=.065f;Eye.farClipPlane=game.Graphics!=null?game.Graphics.ViewDistance:215;Eye.allowHDR=false;Eye.clearFlags=CameraClearFlags.Skybox;
            Eye.cullingMask=~(1<<ViewLayer);eye.gameObject.AddComponent<AudioListener>();
            view=WorldArt.Group("First-person view",eye,Vector3.zero);
            viewCamera=view.gameObject.AddComponent<Camera>();viewCamera.clearFlags=CameraClearFlags.Depth;
            viewCamera.depth=Eye.depth+1;viewCamera.cullingMask=1<<ViewLayer;viewCamera.nearClipPlane=.030f;viewCamera.farClipPlane=2.4f;
            viewCamera.allowHDR=false;viewCamera.allowMSAA=false;
            eye.gameObject.AddComponent<CinematicGrade>().Setup(game,viewCamera);
            view.gameObject.AddComponent<CinematicGrade>().Setup(game,null);
            legs=new CharacterVisual(art,transform,"Visible lower body",1,"base",true);
            Weapons=new WeaponBelt(this,art,view);
        }
        public void Reposition(Vector3 pos,float yaw)
        {
            climb=1;Controller.enabled=false;transform.position=pos;transform.rotation=Quaternion.Euler(0,yaw,0);
            Controller.enabled=!IsSeated;Yaw=yaw;Pitch=0;LastSafe=pos;fall=0;motion=Vector3.zero;airPeak=0;wasGrounded=true;Speed=0;
            Eye.transform.SetPositionAndRotation(pos+Vector3.up*1.64f,Quaternion.Euler(0,yaw,0));
        }
        public void SetCamera(Vector3 point,Quaternion viewRotation,float fov,bool viewVisible)
        {
            Eye.transform.SetPositionAndRotation(point,viewRotation); Eye.fieldOfView=fov;
            viewCamera.fieldOfView=fov;viewCamera.enabled=viewVisible;
            if(!viewVisible)legs.Root.gameObject.SetActive(false);
        }
        public void RestorePlayingView(){if(!IsSeated){Eye.fieldOfView=65;viewCamera.fieldOfView=65;viewCamera.enabled=true;}}
        public void Seat(bool seat,Vector3 position,float angle)
        {
            climb=1;IsSeated=seat;Controller.enabled=false;transform.position=position;Yaw=angle;
            fall=0;airPeak=0;wasGrounded=true;Speed=0;motion=Vector3.zero;
            if(!seat){Controller.enabled=true;Pitch=0;LastSafe=position;}
            viewCamera.enabled=!seat;legs.Root.gameObject.SetActive(false);Weapons.ResetTransient();
        }
        public void Recoil(float degrees)
        {
            Pitch=Mathf.Clamp(Pitch-degrees,-77,81);Yaw+=Random.Range(-.3f,.3f)*degrees;
        }
        // Space while walking into a waist or head high obstacle climbs onto it.
        bool FindLedge()
        {
            Vector3 pos=transform.position,ahead=pos+transform.forward*.8f;
            if(!Physics.Raycast(ahead+Vector3.up*2.3f,Vector3.down,out var top,1.85f,WorldMask,QueryTriggerInteraction.Ignore))return false;
            Vector3 land=top.point+Vector3.up*.05f;
            if(top.normal.y<.7f||!Game.World.InPlayableArea(land))return false;
            if(Physics.Raycast(pos+Vector3.up,Vector3.up,1.9f,WorldMask,QueryTriggerInteraction.Ignore))return false;
            if(Physics.CheckCapsule(land+Vector3.up*.40f,land+Vector3.up*1.46f,.34f,WorldMask,QueryTriggerInteraction.Ignore))return false;
            climbFrom=pos;climbTo=land;climb=0;fall=0;airPeak=0;motion=Vector3.zero;Speed=0;
            Game.Sound.Tap(.14f,150,.12f);
            return true;
        }
        void Climb(float dt)
        {
            climb=Mathf.Min(1,climb+dt*2.4f);Controller.enabled=false;
            float up=Mathf.SmoothStep(0,1,climb*1.6f),over=Mathf.SmoothStep(0,1,(climb-.4f)/.6f);
            var p=Vector3.Lerp(climbFrom,climbTo,over);p.y=Mathf.Lerp(climbFrom.y,climbTo.y+.02f,up);
            transform.position=p;
            SetCamera(p+Vector3.up*1.6f,Quaternion.Euler(Pitch+Mathf.Sin(climb*Mathf.PI)*9f,Yaw,0),Eye.fieldOfView,true);
            if(climb>=1)Controller.enabled=true;
        }
        public void TakeDamage(float amount)
        {
            if(!Game.IsPlaying)return;
            Health=Mathf.Max(0,Health-amount);injury=0;if(Health<=0)Game.Fail("Mark is down.");
        }
        public void Heal(float amount) => Health=Mathf.Min(100,Health+amount);
        public void RestoreHealth(float value){Health=Mathf.Clamp(value,1,100);injury=0;}
        public void Simulate(float dt)
        {
            if(IsSeated||!Game.IsPlaying||dt<=0)return;
            float sensitivity=Game!=null?Game.MouseSensitivity:1f;Yaw+=Input.GetAxisRaw("Mouse X")*2.25f*sensitivity;Pitch=Mathf.Clamp(Pitch-Input.GetAxisRaw("Mouse Y")*2.05f*sensitivity,-77,81);
            transform.rotation=Quaternion.Euler(0,Yaw,0);
            if(climb<1){Climb(dt);return;}
            if(Input.GetKeyDown(KeyCode.Space)&&Input.GetKey(KeyCode.W)&&Controller.isGrounded&&Controller.height>1.7f&&FindLedge()){Climb(dt);return;}
            prone=Input.GetKey(KeyCode.Z);bool crouched=prone||Input.GetKey(KeyCode.C)||Input.GetKey(KeyCode.LeftControl);
            float wanted=MotionRules.StanceHeight(prone,crouched);
            if(wanted<=Controller.height || !Physics.CheckSphere(transform.position+Vector3.up*(wanted-.24f),.27f,WorldMask,QueryTriggerInteraction.Ignore))
            {
                Controller.height=Mathf.MoveTowards(Controller.height,wanted,dt*4.8f);Controller.center=Vector3.up*(Controller.height*.5f+.016f);
            }
            Crouch=Mathf.InverseLerp(1.82f,.74f,Controller.height);
            bool actualLow=MotionRules.LowProfile(Controller.height,crouched);
            bool crawling=MotionRules.Crawl(Controller.height,prone);
            float x=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),z=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
            bool run=MotionRules.CanSprint(z,actualLow,Input.GetKey(KeyCode.LeftShift),Input.GetMouseButton(1))&&!Exhausted&&Stamina>1f;
            Vector3 want=Vector3.ClampMagnitude(new Vector3(x,0,z),1);
            motion=Vector3.MoveTowards(motion,transform.TransformDirection(want)*MotionRules.FootSpeed(crawling,actualLow,run),dt*(Controller.isGrounded?24:7));
            if(Controller.isGrounded&&fall<=0){fall=-2;if(Input.GetKeyDown(KeyCode.Space)&&!actualLow)fall=5.15f;}
            fall-=16.3f*dt;
            var previous=transform.position;Controller.Move((motion+Vector3.up*fall)*dt);
            // Stop rising when the head hits a ceiling instead of hanging there.
            if((Controller.collisionFlags&CollisionFlags.Above)!=0&&fall>0)fall=0;
            Vector3 moved=transform.position-previous;moved.y=0;Speed=moved.magnitude/Mathf.Max(.001f,dt);
            // Sprint stamina: about 5.5 s of sprint, refills after a pause;
            // fully drained means walking until a quarter refills.
            if(run&&Speed>4.1f){Stamina=Mathf.Max(0,Stamina-18f*dt);staminaDelay=1f;if(Stamina<=0)Exhausted=true;}
            else{staminaDelay=Mathf.Max(0,staminaDelay-dt);if(staminaDelay<=0)Stamina=Mathf.Min(100,Stamina+14f*dt);if(Exhausted&&Stamina>25f)Exhausted=false;}
            // Landing: track worst downward speed while airborne; hard falls hurt.
            if(!Controller.isGrounded)airPeak=Mathf.Max(airPeak,-fall);
            else if(!wasGrounded){if(airPeak>11f){TakeDamage(Mathf.Min(35f,(airPeak-11f)*4f));Game.Sound.Tap(.09f,120,.16f);if(Health<=0)return;}airPeak=0;}
            wasGrounded=Controller.isGrounded;
            if(!Game.World.InPlayableArea(transform.position)){Game.ReturnToSafety();return;}
            // Do not record the APC roof as safe ground: it drives away.
            if(Controller.isGrounded&&transform.position.y>-.2f&&
               !Physics.Raycast(transform.position+Vector3.up*.25f,Vector3.down,.55f,1<<VehicleLayer,QueryTriggerInteraction.Ignore))
                LastSafe=transform.position;
            injury+=dt;if(injury>7&&Health<100)Health=Mathf.Min(100,Health+3.2f*dt);
            if(Controller.isGrounded&&Speed>.5f)
            {
                stepMeter+=moved.magnitude;
                if(stepMeter>(run?1.95f:actualLow?1.3f:1.62f))
                {
                    stepMeter=0;Game.Sound.Tap(.047f,Game.World.HasWater&&transform.position.z<-41?272:212,run? .09f:.047f);
                    if(!actualLow&&!run)Game.ReportNoise(transform.position,3.4f,.13f);
                }
            }
            bob+=Speed*dt*2.75f;float wobble=Mathf.Sin(bob)*(Speed>4.6f?.045f:Mathf.Min(Speed*.0029f,.023f));
            float eyeY=Controller.height-.18f;
            Vector3 cameraPoint=transform.position+Vector3.up*(eyeY+wobble);
            Vector3 aimPoint=transform.position+Vector3.up*(Controller.height-.22f);
            cameraPoint=CameraSafety.ClampArm(aimPoint,cameraPoint,.095f,WorldMask);
            float fov=Weapons.IsAiming?(Weapons.CurrentId=="sniper"?36:56):run?77:71;
            SetCamera(cameraPoint,Quaternion.Euler(Pitch,Yaw,0),Mathf.Lerp(Eye.fieldOfView,fov,dt*12),true);
            // Keep the legs in the world camera, not the depth-cleared view-model camera.
            // The frustum and scene depth decide visibility, so looking down has no pitch pop.
            // At prone height the standing leg rig would intersect the camera.
            bool showLegs=!crawling;
            if(legs.Root.gameObject.activeSelf!=showLegs)legs.Root.gameObject.SetActive(showLegs);
            legs.Root.localPosition=new Vector3(0,0,Mathf.Lerp(-.13f,-.32f,Mathf.InverseLerp(1.27f,.99f,Controller.height)));
            legs.Root.localScale=new Vector3(1,Mathf.Lerp(1,.70f,Crouch),1);
            legs.Pose(Speed,dt,false,Crouch);
            Weapons.Simulate(dt,Speed,bob);
            if(run&&Speed>4.1f)Game.ReportNoise(transform.position,11,dt);
        }
        void OnDestroy(){if(Eye)Destroy(Eye.gameObject);}
    }

    public static class CameraSafety
    {
        static readonly float[] SceneOffsets={0,.58f,-.58f,1.15f,-1.15f,3.14f};
        public static Vector3 ClampArm(Vector3 origin,Vector3 goal,float pad,int mask)
        {
            Vector3 delta=goal-origin;float distance=delta.magnitude;
            if(distance<.002f)return origin;
            Vector3 dir=delta/distance;
            if(Physics.SphereCast(origin,pad,dir,out var hit,distance,mask,QueryTriggerInteraction.Ignore))
                return origin+dir*Mathf.Max(0,hit.distance-.045f);
            if(Physics.Raycast(origin,dir,out hit,distance,mask,QueryTriggerInteraction.Ignore))
                return origin+dir*Mathf.Max(0,hit.distance-pad-.05f);
            if(Physics.CheckSphere(goal,pad,mask,QueryTriggerInteraction.Ignore))
            {
                for(int i=1;i<=8;i++)
                {
                    var sample=Vector3.Lerp(goal,origin,i/8f);
                    if(!Physics.CheckSphere(sample,pad,mask,QueryTriggerInteraction.Ignore))return sample;
                }
                return origin;
            }
            return goal;
        }
        public static Vector3 SceneShot(Vector3 target,float angle,float height,float distance,int mask)
        {
            Vector3 best=target;float score=float.MinValue;
            foreach(float offset in SceneOffsets)
            {
                float a=angle+offset;
                var dest=target+new Vector3(Mathf.Sin(a)*distance,height,Mathf.Cos(a)*distance);
                var candidate=ClampArm(target,dest,.18f,mask);float s=(candidate-target).magnitude-Mathf.Abs(offset)*.31f;
                if(s>score){score=s;best=candidate;}
            }
            return best;
        }
    }
}
