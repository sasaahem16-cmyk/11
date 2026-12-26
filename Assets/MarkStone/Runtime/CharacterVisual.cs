using UnityEngine;

namespace MarkStone
{
    public sealed class CharacterVisual
    {
        public readonly Transform Root;
        readonly Transform[] hips=new Transform[2], knees=new Transform[2], feet=new Transform[2], arms=new Transform[2];
        readonly Transform torso, face;
        readonly bool legsOnly;
        float phase;
        public CharacterVisual(WorldArt art, Transform root, string name, int variation, string biome, bool legsOnly=false)
        {
            this.legsOnly=legsOnly;Root=WorldArt.Group(name,root,Vector3.zero);
            Color[] tones={WorldArt.Hex(0xad795d),WorldArt.Hex(0x825643),WorldArt.Hex(0xc38c6e),WorldArt.Hex(0x6b493a)};
            Color skin=tones[variation%4], shoe=WorldArt.Hex(0x333b3b), belt=WorldArt.Hex(0x424545), shadows=Color.Lerp(skin,shoe,.43f);
            Color coat=WorldArt.Hex(biome=="desert"||biome=="dawn"?0x7e7259:biome=="coast"||biome=="dock"?0x4c6468:biome=="prison"?0x58645b:0x536261);
            coat=Color.Lerp(coat,tones[(variation+1)%4],.055f*(variation%3));
            Color pants=legsOnly?WorldArt.Hex(0x4b5860):Color.Lerp(coat,shoe,.45f);
            torso=WorldArt.Group("Spine",Root,new Vector3(0,.99f,0));
            face=WorldArt.Group("Head and face",torso,new Vector3(0,.52f,.01f));
            if(!legsOnly)
            {
                Oval(art,"Jacket",torso,new Vector3(0,.21f,0),new Vector3(.445f,.58f,.276f),coat);
                Oval(art,"Vest",torso,new Vector3(0,.239f,.074f),new Vector3(.407f,.43f,.221f),belt);
                art.Box("Vest center seam",torso,new Vector3(0,.253f,.188f),new Vector3(.016f,.33f,.012f),shoe);
                for(int k=-1;k<=1;k++) art.Box("Utility pouch",torso,new Vector3(k*.104f,.141f,.174f),new Vector3(.085f,.133f,.084f),pants);
                Oval(art,"Neck",face,new Vector3(0,-.003f,0),new Vector3(.10f,.12f,.099f),skin);
                Oval(art,"Skull",face,new Vector3(0,.144f,.009f),new Vector3(.199f,.270f,.204f),skin);
                Oval(art,"Jaw",face,new Vector3(0,.091f,.036f),new Vector3(.159f,.129f,.156f),skin);
                Oval(art,"Nose",face,new Vector3(0,.132f,.117f),new Vector3(.038f,.056f,.065f),skin);
                Oval(art,"Lips",face,new Vector3(0,.087f,.102f),new Vector3(.063f,.014f,.034f),shadows);
                for(int s=-1;s<=1;s+=2)
                {
                    Oval(art,"Ear",face,new Vector3(s*.093f,.136f,.003f),new Vector3(.038f,.069f,.041f),skin);
                    Oval(art,"Eye socket",face,new Vector3(s*.042f,.166f,.100f),new Vector3(.050f,.026f,.025f),shadows);
                    Oval(art,"Eye",face,new Vector3(s*.042f,.165f,.110f),new Vector3(.034f,.012f,.015f),WorldArt.Hex(0xc9c1ad));
                    Oval(art,"Iris",face,new Vector3(s*.041f,.165f,.118f),new Vector3(.012f,.012f,.008f),shoe);
                    var brow=art.Box("Brow",face,new Vector3(s*.041f,.187f,.103f),new Vector3(.045f,.009f,.012f),belt);brow.localRotation=Quaternion.Euler(0,0,-s*10);
                }
                var hair=Oval(art,variation%3==0?"Hair":"Helmet",face,new Vector3(0,.235f,0),new Vector3(.208f,.129f,.203f),variation%3==0?shoe:belt);
                hair.localRotation=Quaternion.Euler(-6,0,0);
            }
            for(int i=0;i<2;i++)
            {
                int side=i==0?-1:1;
                var hip=hips[i]=WorldArt.Group("Hip",Root,new Vector3(side*.111f,.905f,0));
                var knee=knees[i]=WorldArt.Group("Knee",hip,new Vector3(0,-.412f,0));
                var foot=feet[i]=WorldArt.Group("Ankle",knee,new Vector3(0,-.404f,0));
                Oval(art,"Trouser upper",hip,new Vector3(0,-.18f,.007f),new Vector3(.184f,.49f,.192f),pants);
                Oval(art,"Trouser lower",knee,new Vector3(0,-.165f,0),new Vector3(.151f,.43f,.153f),pants);
                Oval(art,"Knee reinforcement",knee,new Vector3(0,.007f,.059f),new Vector3(.13f,.133f,.082f),belt);
                Oval(art,"Boot leather",foot,new Vector3(0,-.031f,.062f),new Vector3(.151f,.135f,.283f),shoe);
                art.Box("Boot sole",foot,new Vector3(0,-.086f,.07f),new Vector3(.139f,.025f,.242f),belt);
                if(!legsOnly)
                {
                    var arm=arms[i]=WorldArt.Group("Shoulder",torso,new Vector3(side*.225f,.369f,0));
                    Oval(art,"Sleeve",arm,new Vector3(0,-.105f,0),new Vector3(.135f,.335f,.137f),coat);
                    var lower=WorldArt.Group("Elbow",arm,new Vector3(0,-.255f,0));lower.localRotation=Quaternion.Euler(-24,0,side*4);
                    Oval(art,"Forearm",lower,new Vector3(0,-.105f,.012f),new Vector3(.11f,.284f,.113f),coat);
                    Hand(art,lower,new Vector3(0,-.255f,.015f),Quaternion.Euler(75,0,side*6),skin,shoe,.89f,side);
                }
            }
        }
        static Transform Oval(WorldArt a,string n,Transform p,Vector3 x,Vector3 s,Color c) => a.Shape(n,PrimitiveType.Sphere,p,x,s,c);
        // Gloved hand: three-joint fingers curled round a grip and a tapered forearm.
        public static Transform Hand(WorldArt a,Transform p,Vector3 x,Quaternion rotation,Color tint,Color sleeve,float scale,int side)
        {
            var h=WorldArt.Group("Articulated hand",p,x); h.localRotation=rotation;h.localScale=Vector3.one*scale;
            Color pads=Color.Lerp(tint,Color.black,.10f),cuff=Color.Lerp(sleeve,Color.black,.22f);
            Oval(a,"Palm",h,new Vector3(0,0,.004f),new Vector3(.082f,.040f,.092f),tint);
            for(int i=0;i<4;i++)
            {
                float fx=(i-1.5f)*.0195f*side,reach=i==0||i==3?.90f:1f,thick=i==3?.017f:.0195f;
                var knuckle=new Vector3(fx,.004f,.040f);var middle=new Vector3(fx*1.04f,-.006f,.040f+.034f*reach);
                var joint=new Vector3(fx*1.04f,-.031f,.042f+.033f*reach);var tip=new Vector3(fx,-.046f,.026f+.028f*reach);
                Segment(a,h,knuckle,middle,thick,tint);Segment(a,h,middle,joint,thick*.93f,tint);Segment(a,h,joint,tip,thick*.86f,pads);
            }
            var root=new Vector3(side*.030f,-.004f,-.014f);var bend=new Vector3(side*.053f,-.018f,.018f);
            Segment(a,h,root,bend,.028f,tint);Segment(a,h,bend,new Vector3(side*.044f,-.036f,.043f),.022f,pads);
            Segment(a,h,new Vector3(0,-.002f,-.022f),new Vector3(0,-.012f,-.085f),.056f,tint);
            Segment(a,h,new Vector3(0,-.012f,-.078f),new Vector3(0,-.024f,-.118f),.072f,cuff);
            Segment(a,h,new Vector3(0,-.022f,-.105f),new Vector3(0,-.090f,-.320f),.082f,sleeve);
            return h;
        }
        static void Segment(WorldArt a,Transform p,Vector3 from,Vector3 to,float thick,Color c)
        {
            var t=a.Shape("Hand part",PrimitiveType.Capsule,p,(from+to)*.5f,new Vector3(thick,(to-from).magnitude*.5f+thick*.3f,thick),c);
            t.localRotation=Quaternion.FromToRotation(Vector3.up,to-from);
        }
        public void Pose(float speed,float dt,bool aim,float crouch=0)
        {
            phase+=dt*(2+speed*2.16f);float swing=Mathf.Clamp01(speed/4)*42;
            for(int i=0;i<2;i++)
            {
                float step=Mathf.Sin(phase+i*Mathf.PI)*swing;
                hips[i].localRotation=Quaternion.Euler(step+crouch*18,0,i==0?2:-2);
                knees[i].localRotation=Quaternion.Euler(-Mathf.Max(0,step)*.84f-crouch*30,0,0);
                feet[i].localRotation=Quaternion.Euler(-step*.27f,0,0);
                if(!legsOnly) arms[i].localRotation=Quaternion.Euler(aim?-54:-step*.56f,0,i==0?-7:7);
            }
            torso.localRotation=Quaternion.Euler(0,Mathf.Sin(phase)*swing*.09f,0);
            face.localRotation=Quaternion.Euler(0,Mathf.Sin(phase*.22f)*6,0);
        }
    }
}
