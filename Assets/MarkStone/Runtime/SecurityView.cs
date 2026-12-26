using UnityEngine;

namespace MarkStone
{
    public sealed class SecurityView
    {
        readonly Transform mount, lens, statusLight; readonly CampaignGame core;
        readonly Quaternion home; float watch, scan, senseTimer, senseElapsed; bool visible;
        public SecurityView(CampaignGame core, Transform parent, Vector3 point, float yaw)
        {
            this.core=core;senseTimer=Mathf.Abs(point.x+point.z)%0.11f;mount=WorldArt.Group("Security camera",parent,point);
            mount.localRotation=home=Quaternion.Euler(10,yaw,0);
            core.Art.Box("Camera housing",mount,Vector3.zero,new Vector3(.36f,.34f,.77f),WorldArt.Hex(0xb2b1a4));
            lens=core.Art.Shape("Lens",PrimitiveType.Cylinder,mount,new Vector3(0,-.02f,.42f),new Vector3(.22f,.045f,.22f),WorldArt.Hex(0x293d47),false,true);
            lens.localRotation=Quaternion.Euler(90,0,0);
            statusLight=core.Art.Box("Status light",mount,new Vector3(.117f,.11f,.38f),new Vector3(.026f,.049f,.025f),WorldArt.Hex(0xc96847));
        }
        public void Simulate(float dt)
        {
            if(core.CamerasOff)
            {
                // Show the shutdown: lens droops and the status light dies.
                visible=false;watch=0;
                mount.localRotation=Quaternion.Slerp(mount.localRotation,home*Quaternion.Euler(38,0,0),dt*3f);
                if(statusLight&&statusLight.gameObject.activeSelf)statusLight.gameObject.SetActive(false);
                return;
            }
            // Detection range is 20 m; far cameras do no scan or raycast work.
            if(core.Player&&(lens.position-core.Player.transform.position).sqrMagnitude>784f){visible=false;watch=0;return;}
            scan+=dt;
            mount.localRotation=home*Quaternion.Euler(0,Mathf.Sin(scan*.63f)*35,0);
            senseTimer-=dt;senseElapsed+=dt;
            if(senseTimer<=0)
            {
                senseTimer=.11f;
                bool seated=core.Player.IsSeated&&core.Vehicle!=null;
                Vector3 focus=seated?core.Vehicle.transform.position+Vector3.up*2.28f:
                    core.Player.transform.position+Vector3.up*(1.48f-core.Player.Crouch*.55f);
                Vector3 to=focus-lens.position;
                float distance=to.magnitude;
                visible=distance>.15f&&distance<20&&Vector3.Dot(mount.forward,to.normalized)>.80f&&
                    !Physics.Raycast(lens.position,to.normalized,Mathf.Max(.01f,distance-.08f),StonePlayer.WorldMask|(1<<StonePlayer.VehicleLayer),QueryTriggerInteraction.Ignore);
                if(visible){watch+=senseElapsed;if(watch>1.12f){core.RaiseAlert();watch=.38f;}}
                else watch=0;
                senseElapsed=0;
            }
        }
    }
}
