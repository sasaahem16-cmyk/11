using UnityEngine;

namespace MarkStone
{
    // Small, short-lived hit spray and ground stain. Capped for weak PCs.
    public sealed class BloodFx : MonoBehaviour
    {
        static int live;
        Vector3 velocity;float life;

        public static void Burst(WorldArt art,Transform world,Vector3 point,Vector3 direction,bool head)
        {
            var red=WorldArt.Hex(0x7d1214);
            for(int i=0,count=head?10:6;i<count&&live<48;i++)
            {
                var drop=art.Shape("Blood drop",PrimitiveType.Sphere,world,Vector3.zero,Vector3.one*Random.Range(.018f,.045f),red);
                drop.position=point;
                var fx=drop.gameObject.AddComponent<BloodFx>();
                fx.velocity=direction*Random.Range(.8f,2.6f)+Random.insideUnitSphere*1.4f;fx.life=Random.Range(.25f,.5f);live++;
            }
            if(Physics.Raycast(point+direction*.35f,Vector3.down,out var floor,2.5f,StonePlayer.WorldMask,QueryTriggerInteraction.Ignore))
            {
                float size=Random.Range(.18f,.34f)*(head?1.4f:1f);
                var stain=art.Shape("Blood stain",PrimitiveType.Cylinder,world,Vector3.zero,new Vector3(size,.002f,size*.75f),WorldArt.Hex(0x4f0d0f));
                stain.SetPositionAndRotation(floor.point+floor.normal*.006f,Quaternion.FromToRotation(Vector3.up,floor.normal));
                Destroy(stain.gameObject,20f);
            }
        }
        void Update()
        {
            velocity+=Vector3.down*9.8f*Time.deltaTime;transform.position+=velocity*Time.deltaTime;
            life-=Time.deltaTime;if(life<=0)Destroy(gameObject);
        }
        void OnDestroy(){live--;}
    }
}
