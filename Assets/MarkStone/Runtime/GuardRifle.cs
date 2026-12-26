using UnityEngine;

namespace MarkStone
{
    // Gives an imported guard a rifle and bends both arms onto it after the animation.
    public sealed class GuardRifle : MonoBehaviour
    {
        Transform rifle,body;
        Transform rightArm,rightFore,rightHand,leftArm,leftFore,leftHand;
        public bool Alerted;

        public void Setup(WorldArt art,Transform guard)
        {
            body=guard;
            foreach(var t in GetComponentsInChildren<Transform>(true))
            {
                string n=t.name;
                if(n.EndsWith("RightArm"))rightArm=t;else if(n.EndsWith("RightForeArm"))rightFore=t;else if(n.EndsWith("RightHand"))rightHand=t;
                else if(n.EndsWith("LeftArm"))leftArm=t;else if(n.EndsWith("LeftForeArm"))leftFore=t;else if(n.EndsWith("LeftHand"))leftHand=t;
            }
            rifle=WorldArt.Group("Guard rifle",guard,new Vector3(.13f,1.22f,.20f));
            if(!art.Licensed.SpawnWeapon("rifle",rifle))
                art.Box("Rifle body",rifle,new Vector3(0,.03f,.24f),new Vector3(.06f,.09f,.66f),WorldArt.Hex(0x252b2e));
            rifle.localScale=Vector3.one*1.2f;
        }

        // On death the rifle falls with the body.
        public void Drop(){if(rifle)rifle.SetParent(transform,true);enabled=false;}

        void LateUpdate()
        {
            if(!rifle)return;
            rifle.localRotation=Quaternion.Slerp(rifle.localRotation,Alerted?Quaternion.identity:Quaternion.Euler(24,-22,0),Time.deltaTime*8);
            Reach(rightArm,rightFore,rightHand,rifle.TransformPoint(new Vector3(.03f,-.03f,.05f)),body.right*.6f-body.up);
            Reach(leftArm,leftFore,leftHand,rifle.TransformPoint(new Vector3(-.03f,-.02f,.31f)),-body.right*.6f-body.up);
        }

        // Two-bone reach that does not depend on the rig's bone axes.
        static void Reach(Transform upper,Transform fore,Transform hand,Vector3 target,Vector3 elbow)
        {
            if(!upper||!fore||!hand)return;
            Turn(upper,fore.position,upper.position+(target-upper.position).normalized+elbow.normalized*.8f);
            for(int i=0;i<4;i++){Turn(fore,hand.position,target);Turn(upper,hand.position,target);}
        }

        static void Turn(Transform bone,Vector3 from,Vector3 to)
        {
            bone.rotation=Quaternion.FromToRotation(from-bone.position,to-bone.position)*bone.rotation;
        }
    }
}
