using UnityEngine;

namespace MarkStone
{
    public sealed partial class LevelWorld
    {
        void DressLocation()
        {
            switch(spec.number)
            {
                case 1: Casework(-37,6,10,false); HallPillars(0,27,17,6,3.8f,steel); YardStripes(0,-6,31);BreakwaterLights(-8,-17,false);break;
                case 2: DrawPumps(); HallPillars(15,26,6,5,3.9f,steel);break;
                case 3: Ship(-15,-57,0,false); CargoZone(-24,-22,6,false);break;
                case 4: FieldCrate(12.3f,22.5f,1.3f,14,true);CargoZone(5,24,14,true); Casework(9,30,5,false);break;
                case 5: Courtyard(0,5,28); Casework(7,22,7,false);break;
                case 6: if(LicensedAirfieldCount==0){Aircraft(-22,18,20);Aircraft(-18,45,-23);}TankBank(24,14,3);break;
                case 7: CargoZone(-15,12,7,false); YardStripes(0,-19,39);break;
                case 8: Market(-15,-4,11);Market(15,-4,7);break;
                case 9: Gallery(false); CargoZone(-13,17,6,false);break;
                case 10: TrainPlatform();break;
                case 11: Reception();break;
                case 12: Vault();break;
                case 13: Transmitter();break;
                case 14: Newsroom();break;
                case 15: FieldCrate(-4.5f,33.6f,1.27f,8,true);Production();break;
                case 16: Ship(17,-68,-13,false); Courtyard(18,12,16); BreakwaterLights(0,-60,true);break;
                case 17: FieldCrate(9.3f,-20.5f,1.38f,35,true);Ship(39,-66,96,true); CargoZone(-24,18,13,false);BreakwaterLights(25,-60,true);break;
                case 18: HallPillars(0,27,17,6,3.8f,steel); YardStripes(0,-6,37); Casework(14,29,7,true);break;
                case 19: Gallery(true);Casework(5,31,16,true);break;
                case 20: if(LicensedAirfieldCount==0)Aircraft(-23,31,22);Helipad(18,-5);TankBank(-4,33,2);break;
            }
        }
        void HallPillars(float x,float z,float width,float d,float h,Color col)
        {
            for(int s=-1;s<=1;s+=2)for(int i=0;i<3;i++)
            {
                float wx=x+s*width,wz=z+(i-1)*d;
                art.Box("Support column",Root,new Vector3(wx,h*.5f,wz),new Vector3(.57f,h,.62f),col,true);
                art.Box("Column foot",Root,new Vector3(wx,.16f,wz),new Vector3(.78f,.31f,.82f),concrete);
            }
        }
        void Casework(float x,float z,int count,bool lab)
        {
            for(int i=0;i<count;i++)
            {
                float wx=x+(i%2==0?0:2.5f),wz=z+i/2*2.3f;
                if(IsNearObjective(wx,wz,2))continue;
                Color top=lab?steel:timber;
                art.Box(lab?"Utility counter":"Storage worktop",Root,new Vector3(wx,.94f,wz),new Vector3(1.68f,.16f,.81f),top,true);
                art.Box("Counter base",Root,new Vector3(wx,.45f,wz),new Vector3(1.34f,.92f,.59f),Color.Lerp(top,rubber,.35f),true);
                if(lab)
                {
                    art.Box("Instrument screen",Root,new Vector3(wx,.94f+.5f,wz+.26f),new Vector3(.48f,.32f,.108f),glass);
                    art.Box("Readout",Root,new Vector3(wx,.94f+.5f,wz+.20f),new Vector3(.39f,.205f,.02f),WorldArt.Hex(0x7fa797));
                }
            }
        }
        void YardStripes(float x,float z,float d)
        {
            for(int s=-1;s<=1;s+=2)for(float k=-d/2;k<d/2;k+=3.1f)
                art.Box("Yard edge paint",Root,new Vector3(x+s*5.5f,.047f,z+k),new Vector3(.075f,.016f,2.3f),cream);
        }
        void BreakwaterLights(float x,float z,bool marine)
        {
            for(int i=0;i<7;i++)for(int s=-1;s<=1;s+=2)
            {
                var p=new Vector3(x+s*(marine?1.83f:.45f),.48f,z+i*2.8f);
                art.Box("Route edge bollard",Root,p,new Vector3(.14f,.69f,.16f),steel);
                art.Box("Route lamp glass",Root,p+Vector3.up*.31f,new Vector3(.17f,.11f,.18f),s<0?WorldArt.Hex(0x94b3ab):cream);
            }
        }
        void DrawPumps()
        {
            for(int i=0;i<5;i++)
            {
                var t=art.Shape("Water conduit",PrimitiveType.Cylinder,Root,new Vector3(-77+i*2.7f,.27f,60),new Vector3(.21f,1.37f,.21f),steel);
                t.localRotation=Quaternion.Euler(0,0,90);
            }
            art.Box("Pump shelter roof",Root,new Vector3(-74,3.1f,61),new Vector3(7,.21f,4.6f),timber,true);
            foreach(int x in new[]{-77,-71})foreach(int z in new[]{59,63})art.Box("Pump roof column",Root,new Vector3(x,1.5f,z),new Vector3(.22f,3,.22f),timber,true);
        }
        void CargoZone(float x,float z,int count,bool shelf)
        {
            for(int i=0;i<count;i++)
            {
                float atX=x+(i%3-1)*3.2f,atZ=z+(i/3)*3.0f;
                if(IsNearObjective(atX,atZ,2.6f))continue;
                if(shelf)
                {
                    for(int s=-1;s<=1;s+=2)for(int b=-1;b<=1;b+=2)art.Box("Rack upright",Root,new Vector3(atX+s*.98f,1.4f,atZ+b*.40f),new Vector3(.078f,2.8f,.11f),steel,true);
                    for(int h=0;h<3;h++)art.Box("Rack deck",Root,new Vector3(atX,.33f+h*.91f,atZ),new Vector3(2.05f,.10f,.93f),steel,true);
                }
                art.Box("Tied-down cargo",Root,new Vector3(atX,.36f,atZ),new Vector3(1.48f,.73f,.86f),i%4==0?red:timber,true);
                art.Box("Cargo strap",Root,new Vector3(atX,.728f,atZ),new Vector3(1.50f,.016f,.08f),rubber);
            }
        }
        void Courtyard(float x,float z,float width)
        {
            Color pavement=WorldArt.Hex(0x817963);
            art.Box("Arrival courtyard",Root,new Vector3(x,.034f,z),new Vector3(width,.045f,9),pavement);
            for(float i=-width/2+1;i<width/2;i+=2)art.Box("Stone joint",Root,new Vector3(x+i,.064f,z),new Vector3(.04f,.011f,9),concrete);
            foreach(int s in new[]{-1,1})
            {
                art.Box("Raised planter",Root,new Vector3(x+s*(width*.40f),.38f,z),new Vector3(3.35f,.76f,1.45f),concrete,true);
                Tree(x+s*width*.40f,z,false);
            }
        }
        void Aircraft(float x,float z,float yaw)
        {
            var root=WorldArt.Group("Parked aircraft",Root,new Vector3(x,.28f,z));root.localRotation=Quaternion.Euler(0,yaw,0);
            art.Shape("Fuselage",PrimitiveType.Sphere,root,new Vector3(0,1.15f,0),new Vector3(1.12f,1.41f,8.1f),cream);
            art.Shape("Cockpit glazing",PrimitiveType.Sphere,root,new Vector3(0,1.61f,1.35f),new Vector3(.93f,.67f,2.05f),glass,false,true);
            for(int s=-1;s<=1;s+=2)
            {
                var wing=art.Box("Wing",root,new Vector3(s*2.37f,1.08f,.13f),new Vector3(4.2f,.17f,1.49f),cream);wing.localRotation=Quaternion.Euler(0,s*9,0);
                art.Box("Tail plane",root,new Vector3(s*.72f,1.55f,-3.18f),new Vector3(1.49f,.14f,.73f),cream);
                var wheel=art.Shape("Main wheel",PrimitiveType.Cylinder,root,new Vector3(s*.80f,.35f,-.25f),new Vector3(.65f,.12f,.65f),rubber);wheel.localRotation=Quaternion.Euler(0,0,90);
            }
            art.Box("Tail fin",root,new Vector3(0,1.84f,-3.05f),new Vector3(.13f,1.17f,.93f),cream).localRotation=Quaternion.Euler(13,0,0);
            art.Box("Parked propeller",root,new Vector3(0,1.14f,4.06f),new Vector3(.087f,1.46f,.10f),steel).localRotation=Quaternion.Euler(0,0,27);
        }
        void TankBank(float x,float z,int count)
        {
            for(int i=0;i<count;i++)
            {
                var t=art.Shape("Fuel storage",PrimitiveType.Capsule,Root,new Vector3(x+i*4.3f,1.28f,z),new Vector3(2.13f,2.35f,2.13f),i%2==0?timber:steel);
                t.localRotation=Quaternion.Euler(90,0,0);
                art.Box("Tank support",Root,new Vector3(x+i*4.3f,.56f,z),new Vector3(1.57f,1.12f,3.72f),concrete,true);
            }
        }
        void Market(float x,float z,int count)
        {
            for(int i=0;i<count;i++)
            {
                float pX=x+i%3*2.8f,pZ=z+i/3*3.5f;if(IsNearObjective(pX,pZ,2))continue;
                art.Box("Market table",Root,new Vector3(pX,.75f,pZ),new Vector3(2.55f,.12f,1.16f),timber,true);
                art.Box("Canvas roof",Root,new Vector3(pX,2.53f,pZ),new Vector3(2.76f,.12f,1.61f),i%3==0?red:i%3==1?cream:glass);
                foreach(int s in new[]{-1,1})art.Box("Market pole",Root,new Vector3(pX+s*1.21f,1.27f,pZ+.66f),new Vector3(.074f,2.54f,.074f),timber);
            }
        }
        void Gallery(bool lab)
        {
            for(int s=-1;s<=1;s+=2)
            {
                art.Box("Gallery retaining wall",Root,new Vector3(s*7.55f,2.38f,23),new Vector3(.48f,4.76f,61),lab?steel:concrete,true);
                for(int i=0;i<14;i++)art.Box(lab?"Conduit run":"Rail ties",Root,new Vector3(s*(lab?6.1f:.7f),lab?2.05f:.024f,-5+i*4.0f),new Vector3(lab? .09f:1.4f,.07f,lab?3.87f:.41f),lab?glass:steel);
            }
            art.Box("Overhead gallery deck",Root,new Vector3(0,5.36f,23),new Vector3(16,.37f,61),steel,true);
            for(int i=0;i<7;i++)
            {
                var tr=WorldArt.Group("Gallery fixture",Root,new Vector3(0,4.55f,-4+i*9));
                var l=tr.gameObject.AddComponent<Light>();l.type=LightType.Point;l.range=11;l.intensity=lab?1.24f:1.39f;l.color=WorldArt.Hex(lab?0x93c9ce:0xe0ba80);
            }
        }
        void TrainPlatform()
        {
            for(int i=-25;i<30;i++)
            {
                art.Box("Track sleeper",Root,new Vector3(8,.019f,i),new Vector3(3.45f,.055f,.27f),timber);
                if(i%3==0)art.Box("Platform stripe",Root,new Vector3(4.36f,.052f,i),new Vector3(.15f,.01f,2.31f),cream);
            }
            foreach(float x in new[]{7.19f,8.81f})art.Box("Rail",Root,new Vector3(x,.069f,2),new Vector3(.08f,.10f,56),steel);
            Hall("STATION",-13,11,15,13,4.8f,concrete,true);
        }
        void Reception()
        {
            HallPillars(0,23,12,3.5f,4.5f,cream);
            Casework(-7,23,6,false);art.Label("RECEPTION",Root,new Vector3(-6,2.08f,24),4,cream,0);
            for(int i=0;i<6;i++)art.Box("Lobby carpet border",Root,new Vector3(0,.061f,17+i*2.15f),new Vector3(3.6f,.012f,2.06f),i%2==0?red:timber);
        }
        void Vault()
        {
            Casework(-9,20,6,false);HallPillars(0,24,11,5,4.3f,concrete);
            var v=art.Shape("Vault door surround",PrimitiveType.Cylinder,Root,new Vector3(0,1.53f,32.1f),new Vector3(2.89f,.24f,2.89f),steel);
            v.localRotation=Quaternion.Euler(90,0,0);
            for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI/4;art.Box("Vault rim bolt",Root,new Vector3(Mathf.Cos(a)*1.20f,1.53f+Mathf.Sin(a)*1.20f,31.84f),new Vector3(.117f,.117f,.038f),cream);
            }
        }
        void Transmitter(){Casework(5,20,9,true);TankBank(28,38,2); YardStripes(0,22,37);}
        void Newsroom(){Casework(-10,21,8,true);Casework(7,21,7,false);art.Label("EDITORIAL / ARCHIVES",Root,new Vector3(2,2.6f,31),7,cream,0);}
        void Production(){CargoZone(-10,20,12,true);Casework(5,20,10,true);TankBank(17,37,3);}
        void Ship(float x,float z,float yaw,bool service)
        {
            var hull=WorldArt.Group(service?"Service ship":"Cargo vessel",Root,new Vector3(x,-.8f,z));hull.localRotation=Quaternion.Euler(0,yaw,0);
            art.Shape("Hull",PrimitiveType.Sphere,hull,new Vector3(0,1,0),new Vector3(6.8f,3.7f,25),service?steel:red);
            art.Box("Deck",hull,new Vector3(0,2.62f,-.45f),new Vector3(5.85f,.29f,20),steel);
            art.Box("Bridge",hull,new Vector3(0,4.18f,-6.1f),new Vector3(4.60f,2.99f,4.95f),cream);
            art.Box("Bridge glazing",hull,new Vector3(0,4.69f,-3.60f),new Vector3(4.38f,.7f,.068f),glass);
            for(int i=0;i<4;i++)art.Box("Cargo",hull,new Vector3(i%2==0?-1.3f:1.3f,3.51f,-1+i*2.8f),new Vector3(2.38f,1.47f,3.35f),i%2==0?timber:glass);
            art.Shape("Antenna",PrimitiveType.Cylinder,hull,new Vector3(0,6.76f,-6.1f),new Vector3(.11f,1.62f,.11f),steel);
        }
        void Helipad(float x,float z)
        {
            art.Box("Helipad apron",Root,new Vector3(x,.059f,z),new Vector3(13,.041f,13),concrete);
            for(int s=-1;s<=1;s+=2)art.Box("Pad H leg",Root,new Vector3(x+s*1.63f,.088f,z),new Vector3(.27f,.014f,5.1f),cream);
            art.Box("Pad H crossbar",Root,new Vector3(x,.089f,z),new Vector3(3.29f,.014f,.28f),cream);
            var t=WorldArt.Group("Parked rotorcraft",Root,new Vector3(x,0,z));
            art.Shape("Helicopter cockpit",PrimitiveType.Sphere,t,new Vector3(0,1.63f,1.78f),new Vector3(2.15f,1.59f,3.14f),glass,false,true);
            art.Shape("Helicopter cabin",PrimitiveType.Sphere,t,new Vector3(0,1.61f,-.16f),new Vector3(2.18f,1.67f,4.91f),steel);
            art.Box("Tail spar",t,new Vector3(0,1.51f,-3.3f),new Vector3(.48f,.68f,4.19f),steel);
            art.Box("Rotor",t,new Vector3(0,3.12f,.15f),new Vector3(10,.092f,.18f),rubber).localRotation=Quaternion.Euler(0,19,0);
            art.Box("Rotor crossbar",t,new Vector3(0,3.11f,.15f),new Vector3(10,.083f,.15f),rubber).localRotation=Quaternion.Euler(0,109,0);
            for(int s=-1;s<=1;s+=2)art.Box("Skid",t,new Vector3(s*.89f,.24f,0),new Vector3(.12f,.14f,4.4f),steel);
        }
    }
}
