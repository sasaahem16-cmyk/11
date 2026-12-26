using UnityEngine;

namespace MarkStone
{
    // A weapon table: press E to take the gun (or more ammunition for it).
    public sealed class WeaponPickup : MonoBehaviour
    {
        CampaignGame game;string id;Transform gun;bool near,taken;

        public static void Create(CampaignGame game,Transform stage,Vector3 at,string id)
        {
            var root=WorldArt.Group("Weapon table: "+id,stage,at);
            var art=game.Art;var wood=WorldArt.Hex(0x4d5a3f);
            art.Box("Table",root,new Vector3(0,.75f,0),new Vector3(1.5f,.12f,.7f),wood,true);
            art.Box("Legs",root,new Vector3(0,.35f,0),new Vector3(1.3f,.7f,.12f),wood,true);
            // Yellow marker so it can be spotted from a distance.
            art.Box("Marker",root,new Vector3(0,1.9f,0),new Vector3(.14f,.14f,.14f),WorldArt.Hex(0xffd23f)).localRotation=Quaternion.Euler(45,45,0);
            var pickup=root.gameObject.AddComponent<WeaponPickup>();pickup.game=game;pickup.id=id;
            pickup.gun=WorldArt.Group("Display gun",root,new Vector3(-.2f,.92f,0));
            pickup.gun.localRotation=Quaternion.Euler(0,90,0);
            if(!art.Licensed.SpawnWeapon(id,pickup.gun))
                art.Box("Gun",pickup.gun,new Vector3(0,0,.2f),new Vector3(.08f,.1f,.7f),WorldArt.Hex(0x252b2e));
            pickup.gun.localScale=Vector3.one*1.2f;
        }

        void Update()
        {
            near=false;
            if(taken||!game.IsPlaying||!game.Player||game.Player.IsSeated)return;
            var d=game.Player.transform.position-transform.position;d.y=0;
            near=d.magnitude<1.9f;
            if(near&&Input.GetKeyDown(KeyCode.E))
            {
                taken=true;near=false;gun.gameObject.SetActive(false);
                game.Player.Weapons.Give(id);game.Sound.Tap(.12f,420,.16f);
            }
        }
        void OnGUI(){if(near&&game.IsPlaying)GUI.Box(new Rect(Screen.width*.5f-110,Screen.height*.68f,220,28),"E  Take the "+id);}
    }
}
