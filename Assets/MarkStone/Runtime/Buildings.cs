using UnityEngine;

namespace MarkStone
{
    public static class Buildings
    {
        public static void House(WorldArt art,Transform stage,Vector3 at,int style)
        {
            var root=WorldArt.Group("Village house",stage,at);
            Color wall=WorldArt.Hex(style==0?0xb8a583:style==1?0x9b8f80:0x8f6e58),wood=WorldArt.Hex(0x5b4330),tile=WorldArt.Hex(0x7a3b30),glass=WorldArt.Hex(0x223746);
            // Front wall leaves a walk-in doorway.
            art.Box("Back",root,new Vector3(0,1.4f,2.5f),new Vector3(6f,2.8f,.25f),wall,true);
            art.Box("Left",root,new Vector3(-3f,1.4f,0),new Vector3(.25f,2.8f,5f),wall,true);
            art.Box("Right",root,new Vector3(3f,1.4f,0),new Vector3(.25f,2.8f,5f),wall,true);
            art.Box("Front L",root,new Vector3(-1.9f,1.4f,-2.5f),new Vector3(2.2f,2.8f,.25f),wall,true);
            art.Box("Front R",root,new Vector3(1.9f,1.4f,-2.5f),new Vector3(2.2f,2.8f,.25f),wall,true);
            art.Box("Lintel",root,new Vector3(0,2.55f,-2.5f),new Vector3(1.6f,.5f,.25f),wall,true);
            art.Box("Ceiling",root,new Vector3(0,2.88f,0),new Vector3(6.3f,.16f,5.3f),wood,true);
            for(int s=-1;s<=1;s+=2)
            {
                art.Box("Roof slope",root,new Vector3(0,3.55f,s*1.4f),new Vector3(6.6f,.14f,3.15f),tile).localRotation=Quaternion.Euler(s*27,0,0);
                art.Box("Window",root,new Vector3(s*1.9f,1.55f,-2.64f),new Vector3(.9f,.8f,.04f),glass);
                art.Box("Window bar",root,new Vector3(s*1.9f,1.55f,-2.67f),new Vector3(.06f,.8f,.03f),wood);
                art.Box("Sill",root,new Vector3(s*1.9f,1.1f,-2.68f),new Vector3(1.05f,.08f,.14f),wood);
            }
            art.Box("Chimney",root,new Vector3(1.9f,3.9f,1.1f),new Vector3(.5f,1.1f,.5f),wall);
            art.Box("Table top",root,new Vector3(-1.5f,.8f,1.3f),new Vector3(1.3f,.09f,.8f),wood,true);
            art.Box("Table base",root,new Vector3(-1.5f,.4f,1.3f),new Vector3(.14f,.8f,.14f),wood);
            art.Box("Bed",root,new Vector3(2.2f,.3f,.9f),new Vector3(1.1f,.6f,2.2f),WorldArt.Hex(0x59636b),true);
            art.Box("Pillow",root,new Vector3(2.2f,.66f,1.75f),new Vector3(.8f,.14f,.4f),WorldArt.Hex(0xd8d3c4));
        }

        public static void Jail(CampaignGame game,Transform stage,Vector3 at)
        {
            var art=game.Art;var root=WorldArt.Group("Detention block",stage,at);
            Color concrete=WorldArt.Hex(0x6d7071),iron=WorldArt.Hex(0x2f3639);
            art.Box("Back",root,new Vector3(0,1.5f,3f),new Vector3(8f,3f,.3f),concrete,true);
            art.Box("Roof",root,new Vector3(0,3.1f,1.2f),new Vector3(8.4f,.2f,4f),concrete,true);
            for(int i=0;i<4;i++)art.Box("Divider",root,new Vector3(-4f+i*2.667f,1.5f,1.5f),new Vector3(.25f,3f,3f),concrete,true);
            for(int cell=0;cell<3;cell++)
            {
                float x=-2.667f+cell*2.667f;
                var gate=WorldArt.Group("Cell gate",root,new Vector3(x,0,0));
                for(int b=0;b<9;b++)art.Box("Bar",gate,new Vector3(-1.1f+b*.275f,1.4f,0),new Vector3(.06f,2.8f,.06f),iron,true);
                art.Box("Rail",gate,new Vector3(0,2.1f,0),new Vector3(2.4f,.08f,.08f),iron);
                art.Box("Bunk",root,new Vector3(x,.35f,2.3f),new Vector3(1.7f,.2f,.8f),iron,true);
                var prisoner=new CharacterVisual(art,root,"Prisoner",cell,"prison");
                prisoner.Root.localPosition=new Vector3(x,0,1.4f);prisoner.Root.localRotation=Quaternion.Euler(0,180,0);
                gate.gameObject.AddComponent<CellGate>().Setup(game);
            }
        }
    }

    // Cell doors slide up when the player presses E beside them.
    public sealed class CellGate : MonoBehaviour
    {
        CampaignGame game;bool open,near;float lift,thanks;
        public void Setup(CampaignGame owner){game=owner;}
        void Update()
        {
            near=false;thanks=Mathf.Max(0,thanks-Time.deltaTime);
            if(!game.IsPlaying||!game.Player)return;
            if(open){if(lift<2.6f){float step=Mathf.Min(2.6f-lift,Time.deltaTime*2f);lift+=step;transform.localPosition+=Vector3.up*step;}return;}
            var d=game.Player.transform.position-transform.position;d.y=0;
            near=d.magnitude<1.7f;
            if(near&&Input.GetKeyDown(KeyCode.E)){open=true;thanks=4f;game.Player.Heal(20);game.Player.Weapons.Refill();game.Sound.Tap(.35f,85,.2f);game.ReportNoise(transform.position,12,1);}
        }
        void OnGUI()
        {
            if(!game.IsPlaying)return;
            if(near)GUI.Box(new Rect(Screen.width*.5f-100,Screen.height*.68f,200,28),"E  Open the cell");
            else if(thanks>0)GUI.Box(new Rect(Screen.width*.5f-230,Screen.height*.74f,460,28),"Prisoner: Thank you. Take these, I hid them from the guards.");
        }
    }
}
