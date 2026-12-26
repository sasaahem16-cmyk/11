using UnityEngine;

namespace MarkStone
{
    public sealed class ScoutAPC : MonoBehaviour
    {
        public bool Driving {get;private set;}
        public bool Bonnet {get;private set;}
        public float Speed {get;private set;}
        public Vector3 Door => transform.TransformPoint(new Vector3(-1.73f,.6f,-.28f));
        CampaignGame game; BoxCollider hull;
        Transform wheelHead, wheelTail;
        float steering,rollDegrees; VehicleModel imported;
        public bool UsesLicensedModel=>imported!=null;
        bool cameraReset;float orbitYaw,orbitPitch,lookIdle;
        public static readonly Vector3 HullHalf=new Vector3(1.19f,.90f,2.71f);
        public static readonly Vector3 HullCenter=Vector3.up*1.08f;
        public static bool HasHullClearance(Vector3 position,Quaternion rotation) =>
            !Physics.CheckBox(position+HullCenter,HullHalf,rotation,StonePlayer.WorldMask,QueryTriggerInteraction.Ignore);
        public static bool TryGround(Vector3 position,out Vector3 grounded)
        {
            grounded=position;
            if(!Physics.Raycast(position+Vector3.up*2.1f,Vector3.down,out var hit,3.5f,StonePlayer.WorldMask,QueryTriggerInteraction.Ignore)||hit.normal.y<.75f||hit.point.y<-.75f)return false;
            grounded.y=hit.point.y+.08f;
            return true;
        }
        public void Setup(CampaignGame g,Vector3 position)
        {
            game=g;transform.position=position;transform.rotation=Quaternion.Euler(0,180,0);gameObject.layer=StonePlayer.VehicleLayer;
            hull=gameObject.AddComponent<BoxCollider>();hull.center=new Vector3(0,1.04f,0);hull.size=new Vector3(2.48f,2.05f,5.63f);
            var art=g.Art;imported=art.Licensed.SpawnVehicle(transform);if(imported!=null)return;
            Color body=WorldArt.Hex(0x707c68),trim=WorldArt.Hex(0x4f5850),rubber=WorldArt.Hex(0x252c2e),glass=WorldArt.Hex(0x4b646a);
            var cabin=art.Box("Angled cabin",transform,new Vector3(0,1.37f,.65f),new Vector3(2.30f,1.32f,2.82f),body);
            art.Box("Lower hull",transform,new Vector3(0,.79f,0),new Vector3(2.47f,.61f,5.56f),trim);
            art.Box("Cargo compartment",transform,new Vector3(0,1.51f,-1.59f),new Vector3(2.17f,1.48f,2.03f),body);
            var bonnet=art.Box("Slope bonnet",transform,new Vector3(0,1.23f,1.97f),new Vector3(2.32f,.35f,1.43f),body);bonnet.localRotation=Quaternion.Euler(10,0,0);
            var windshield=art.Shape("Windscreen",PrimitiveType.Cube,transform,new Vector3(0,1.69f,1.72f),new Vector3(1.77f,.59f,.105f),glass,false,true);
            windshield.localRotation=Quaternion.Euler(-20,0,0);
            art.Box("Bumper",transform,new Vector3(0,.67f,2.74f),new Vector3(2.46f,.18f,.24f),trim);
            art.Box("Roof rack",transform,new Vector3(0,2.3f,-.95f),new Vector3(1.96f,.13f,2.15f),trim);
            wheelHead=WorldArt.Group("Front wheel set",transform,new Vector3(0,.55f,1.77f));wheelTail=WorldArt.Group("Rear wheel set",transform,new Vector3(0,.55f,-1.72f));
            foreach(int s in new[]{-1,1})
            {
                foreach(var bar in new[]{wheelHead,wheelTail})
                {
                    var wheel=art.Shape("Tire",PrimitiveType.Cylinder,bar,new Vector3(s*1.18f,0,0),new Vector3(1.09f,.22f,1.09f),rubber);
                    wheel.localRotation=Quaternion.Euler(0,0,90);
                    var rim=art.Shape("Hubs",PrimitiveType.Cylinder,bar,new Vector3(s*1.38f,0,0),new Vector3(.60f,.035f,.60f),trim);rim.localRotation=Quaternion.Euler(0,0,90);
                }
                art.Box("Headlamp",transform,new Vector3(s*.86f,1.0f,2.84f),new Vector3(.32f,.20f,.081f),WorldArt.Hex(0xccbb93));
                art.Box("Rear lamp",transform,new Vector3(s*.86f,.95f,-2.84f),new Vector3(.26f,.16f,.065f),WorldArt.Hex(0x92544d));
                art.Box("Side viewing port",transform,new Vector3(s*1.18f,1.72f,.38f),new Vector3(.070f,.44f,.70f),glass);
                art.Box("Slatted side trim",transform,new Vector3(s*1.31f,.93f,-.55f),new Vector3(.23f,.14f,1.4f),trim);
            }
        }
        public void Enter()
        {
            if(Driving)return;Driving=true;Bonnet=false;Speed=0;steering=0;cameraReset=true;orbitYaw=orbitPitch=lookIdle=0;
            game.Player.Seat(true,transform.position,transform.eulerAngles.y);UpdateCamera(0);
        }
        public bool Exit()
        {
            if(!Driving||Mathf.Abs(Speed)>2f)return false;
            foreach(float side in new[]{-2.02f,2.05f})
            {
                var candidate=transform.TransformPoint(new Vector3(side,.22f,-.25f));
                if(!game.World.InPlayableArea(candidate)||!TryGround(candidate,out var safe)||!game.World.InPlayableArea(safe))continue;
                if(Physics.CheckCapsule(safe+Vector3.up*.34f,safe+Vector3.up*1.50f,.34f,
                    StonePlayer.WorldMask|(1<<StonePlayer.VehicleLayer)|(1<<StonePlayer.GuardLayer),QueryTriggerInteraction.Ignore))continue;
                Driving=false;Speed=0;steering=0;game.Player.Seat(false,safe,transform.eulerAngles.y);return true;
            }
            return false;
        }
        public void Simulate(float dt)
        {
            if(!Driving)return;
            if(Input.GetKeyDown(KeyCode.V)){Bonnet=!Bonnet;cameraReset=true;orbitYaw=orbitPitch=0;}
            // Mouse look; drifts back behind the vehicle after a pause while moving.
            float mx=Input.GetAxisRaw("Mouse X")*2.25f*game.MouseSensitivity,my=Input.GetAxisRaw("Mouse Y")*2.05f*game.MouseSensitivity;
            orbitYaw=Mathf.Repeat(orbitYaw+mx+180f,360f)-180f;orbitPitch=Mathf.Clamp(orbitPitch-my,-18f,35f);
            lookIdle=Mathf.Abs(mx)+Mathf.Abs(my)>.01f?0:lookIdle+dt;
            if(lookIdle>2.5f&&Mathf.Abs(Speed)>2f){orbitYaw=Mathf.MoveTowards(orbitYaw,0,dt*70f);orbitPitch=Mathf.MoveTowards(orbitPitch,0,dt*30f);}
            float push=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0),turn=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
            bool brake=Input.GetKey(KeyCode.Space);
            Speed=MotionRules.VehicleSpeed(Speed,push,brake,dt);
            steering=Mathf.MoveTowards(steering,turn,dt*4.8f);
            float rotation=MotionRules.VehicleYaw(steering,Speed,dt);
            var rot=transform.rotation*Quaternion.Euler(0,rotation,0);
            var pos=transform.position;
            if(HasHullClearance(pos,rot))transform.rotation=rot;
            Vector3 advance=transform.forward*(Speed*dt), nose=pos+transform.forward*2.8f;
            if(MotionRules.VehicleHitsGate(Speed,transform.forward.z,nose.x,nose.z,game.World.ExitZ,game.World.GateOpen))
            {game.World.OpenGate();Physics.SyncTransforms();game.Sound.Tap(.10f,156,.22f);}
            if(advance.sqrMagnitude>.000001f)
            {
                if(Physics.BoxCast(pos+HullCenter,HullHalf,advance.normalized,out var hit,transform.rotation,advance.magnitude+.045f,StonePlayer.WorldMask,QueryTriggerInteraction.Ignore))
                {
                    advance=advance.normalized*Mathf.Max(0,hit.distance-.05f);Speed=Mathf.MoveTowards(Speed,0,dt*20);
                }
                var next=pos+advance;
                if(TryGround(next,out var grounded)&&Mathf.Abs(grounded.y-pos.y)<.49f&&HasHullClearance(grounded,transform.rotation))
                    transform.position=grounded;
                else Speed=Mathf.MoveTowards(Speed,0,dt*20);
                float roll=(transform.position-pos).magnitude*Mathf.Sign(Speed)*101;
                rollDegrees=Mathf.Repeat(rollDegrees+roll,360);
                if(imported!=null)imported.Pose(steering,rollDegrees);
                else{wheelHead.Rotate(roll,0,0,Space.Self);wheelTail.Rotate(roll,0,0,Space.Self);}
                game.Player.transform.position=transform.position;
                game.VehicleRam(transform.position,transform.forward,Speed);
                if(!game.IsPlaying)return;
            }
            if(MotionRules.VehicleClearedGate(transform.position.x,transform.position.z,game.World.Extent,game.World.GateOpen)){game.FinishVehicleObjective();if(!game.IsPlaying)return;}
            UpdateCamera(dt);
        }
        void UpdateCamera(float dt)
        {
            float speed=Mathf.Abs(Speed);Vector3 origin=transform.TransformPoint(new Vector3(0,2.12f,.05f));
            var orbit=Quaternion.Euler(orbitPitch,orbitYaw,0);Vector3 pivot=new Vector3(0,2.12f,.05f);
            Vector3 goal=Bonnet?transform.TransformPoint(new Vector3(0,2.41f,1.66f)):transform.TransformPoint(pivot+orbit*(new Vector3(.64f,4.14f,-6.85f-speed*.10f)-pivot));
            goal=CameraSafety.ClampArm(origin,goal,.24f,StonePlayer.WorldMask);
            if(!Bonnet&&!cameraReset)
            {
                goal=Vector3.Lerp(game.Player.Eye.transform.position,goal,1-Mathf.Exp(-dt*7.7f));
                goal=CameraSafety.ClampArm(origin,goal,.24f,StonePlayer.WorldMask);
            }
            Vector3 aim=Bonnet?goal+transform.TransformDirection(orbit*new Vector3(0,-.29f,14.3f))
                :transform.TransformPoint(pivot+orbit*(new Vector3(0,1.38f,4.5f)-pivot));
            game.Player.SetCamera(goal,Quaternion.LookRotation(aim-goal,Vector3.up),Bonnet?67:63+Mathf.Min(speed*.32f,5),false);
            cameraReset=false;
        }
    }
}
