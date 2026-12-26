using UnityEngine;

namespace MarkStone
{
    public sealed partial class LevelWorld
    {
        public int LicensedFarmCount {get;private set;}
        public int LicensedAirfieldCount {get;private set;}
        public int LicensedPrisonInteriorCount {get;private set;}
        public int LicensedVillageCount {get;private set;}
        public int LicensedPrisonYardCount {get;private set;}

        bool EnvironmentModel(string folder,string file,float x,float z,float heading,float scale,bool solid=true,float lift=0)
        {
            var at=new Vector3(x,LandscapeHeight(x,z)+lift,z);
            return art.Licensed.PlaceScenery(folder,file,Root,at,Quaternion.Euler(0,heading,0),Vector3.one*scale,solid)!=null;
        }
        void PlaceApprovedFarmArt()
        {
            if(EnvironmentModel("Farm","TevyFarmTractor",-71,-8,-16,.85f))LicensedFarmCount++;
            if(EnvironmentModel("Farm","TevyGrainTrailer",-64,-7,21,.78f))LicensedFarmCount++;
            if(EnvironmentModel("Farm","IrrigationSpan",-76,37,90,.90f))LicensedFarmCount++;
            if(EnvironmentModel("Farm","GrainSilo",-79,-23,0,.72f))LicensedFarmCount++;
            if(EnvironmentModel("Farm","PolyPortableGenerator",-73.7f,60.5f,10,1.2f))LicensedFarmCount++;
            if(EnvironmentModel("Buildings","TevyTwoStoreyHouse",54,39,155,.71f))LicensedVillageCount++;
            if(EnvironmentModel("Buildings","TevyTimberHouse",66,15,200,.65f))LicensedVillageCount++;
            if(EnvironmentModel("Buildings","TevyRedCottage",55,9,178,.76f))LicensedVillageCount++;
            if(EnvironmentModel("Buildings","TevyUtilityPole",48,34,0,.7f))LicensedVillageCount++;
        }
        void PlaceApprovedUtilityArt()
        {
            if(spec.number==13||spec.number==18)
            {
                if(EnvironmentModel("Buildings","TevySubstation",35,-6,180,.51f))
                {LicensedVillageCount++;Landmarks.Add(("Electrical substation",new Vector3(35,0,-6)));}
                if(EnvironmentModel("Buildings","TevyUtilityPole",28,5,180,.70f))LicensedVillageCount++;
            }
        }
        void PlaceApprovedParkingArt()
        {
            if(spec.number==6)
            {
                if(EnvironmentModel("Airfield","TevyTransportPlane",-35,-20,-12,.58f))LicensedAirfieldCount++;
                if(EnvironmentModel("Airfield","TevyAircraftHangar",-51,44,180,.43f,true,.05f))LicensedAirfieldCount++;
                if(EnvironmentModel("Airfield","TevyFuelTruck",20,-20,92,.84f))LicensedAirfieldCount++;
                Landmarks.Add(("Aircraft apron",new Vector3(-35,0,-20)));
            }
            if(spec.number==20&&EnvironmentModel("Airfield","TevyBusinessJet",-28,-17,15,.87f))
            {LicensedAirfieldCount++;Landmarks.Add(("Damian's jet",new Vector3(-28,0,-17)));}
        }
        bool PlaceApprovedConvoyTruck(float x,float z,float heading)
        {
            if(!EnvironmentModel("Airfield","TevyConvoySemi",x,z,heading,.72f))return false;
            LicensedAirfieldCount++;return true;
        }
        public int LicensedMissionDressingCount {get;private set;}

        void PlaceApprovedMissionDressing()
        {
            bool Ground(string folder,string id,float x,float z,float yaw,float scale=1,bool solid=true,float lift=0)
            {
                if(!EnvironmentModel(folder,id,x,z,yaw,scale,solid,lift))return false;
                LicensedMissionDressingCount++;return true;
            }
            bool Fixed(string folder,string id,Vector3 at,Quaternion turn,float scale=1,bool solid=false)
            {
                if(!art.Licensed.PlaceScenery(folder,id,Root,at,turn,Vector3.one*scale,solid))return false;
                LicensedMissionDressingCount++;return true;
            }
            switch(spec.number)
            {
                case 5:
                    Ground("Civic","PolyEstateChair",-7.7f,20.5f,23,.91f);
                    EnvironmentModel("Civic","PolyEstateChair",-7.7f,23.5f,143,.91f);
                    Fixed("Civic","PolyEstateChandelier",new Vector3(-3.2f,5.30f,23),Quaternion.identity,.95f);
                    Ground("Buildings","MintCountryManor",31,37,172,12.3f,true,-.045f);
                    break;
                case 9:
                    Fixed("Rail","PolyTunnelCable",new Vector3(7.21f,2.4f,-3.8f),Quaternion.Euler(90,0,0),2.8f);
                    for(int i=1;i<8;i++)art.Licensed.PlaceScenery("Rail","PolyTunnelCable",Root,new Vector3(7.21f,2.4f,-3.8f+i*1.72f),Quaternion.Euler(90,0,0),Vector3.one*2.8f);
                    Fixed("Rail","PolyTunnelBreaker",new Vector3(7.02f,1.27f,10),Quaternion.Euler(0,-90,0),1.38f);
                    break;
                case 10:
                    Ground("Rail","TevyDiesel",16.45f,-31.8f,0,.79f,true,.105f);
                    Ground("Rail","TevyCoach",16.45f,-12.82f,0,.79f,true,.105f);
                    EnvironmentModel("Rail","TevyCoach",16.45f,8.63f,0,.79f,true,.105f);
                    Ground("Rail","TevyStation",-35.6f,6.6f,180,.89f,true);
                    for(int i=-42;i<22;i++)art.Box("Siding sleeper",Root,new Vector3(16.45f,.015f,i),new Vector3(3.3f,.068f,.25f),timber);
                    foreach(float x in new[]{15.76f,17.14f})art.Box("Siding rail",Root,new Vector3(x,.078f,-10),new Vector3(.080f,.10f,63),steel);
                    Landmarks.Add(("Static rail siding",new Vector3(16.45f,0,-14)));
                    break;
                case 11:
                    Ground("Civic","HotelBellTrolley",-8.2f,17.7f,32,1.15f);
                    Ground("Buildings","TevyRoadsideMotel",36,33,176,.67f,true);
                    break;
                case 12:
                    Ground("Civic","TevyVaultDoor",5.8f,29.4f,180,.95f);
                    Ground("Civic","TevyTellerCounter",10.8f,22,0,1.02f);
                    EnvironmentModel("Civic","TevyTellerCounter",13.0f,22,0,1.02f);
                    break;
                case 13:
                    if(Ground("Comms","ArcticCommsMast",20.6f,37.1f,78,1.27f))Landmarks.Add(("Relay mast",new Vector3(20.6f,0,37.1f)));
                    Ground("Comms","ParabolicDish",23.6f,19.35f,-133,1.8f);
                    Fixed("Comms","PolyFieldRadio",new Vector3(5.0f,1.025f,20.0f),Quaternion.Euler(0,174,0),1.32f);
                    break;
                case 14:
                    Ground("Comms","PolyMetalDesk",-2.75f,19.6f,180,1.06f);
                    EnvironmentModel("Comms","PolyMetalDesk",-2.75f,23.7f,180,1.06f);
                    Ground("Comms","VaultServerRack",-14.6f,27.2f,180,1.19f);
                    break;
                case 15:
                    Ground("Industry","TevyFactoryConsole",-16.9f,32.2f,170,.84f);
                    Ground("Industry","PolyToolCart",13.9f,18.8f,21,1.18f);
                    break;
                case 16:
                    if(Ground("Buildings","TevyIslandLighthouse",39,-26.1f,68,.75f,true,-.08f))Landmarks.Add(("Island lighthouse",new Vector3(39,0,-26.1f)));
                    if(Fixed("Buildings","TevyIslandBoathouse",new Vector3(31,-1.66f,-43.5f),Quaternion.Euler(0,0,0),.91f,true))Landmarks.Add(("Boathouse",new Vector3(31,0,-43.5f)));
                    break;
                case 18:
                    Ground("Comms","ParabolicDish",-31,-28,125,1.25f);
                    break;
                case 19:
                    Ground("Industry","TevyLabBench",-4.6f,20.2f,0,1.06f);
                    EnvironmentModel("Industry","TevyLabBench",-4.6f,26.4f,0,1.06f);
                    Ground("Industry","TevyStasisTank",-4.9f,38.8f,135,1.08f);
                    Ground("Comms","VaultServerRack",-5.8f,29.0f,90,1.12f);
                    break;
            }
        }
        public int LicensedInteriorSetCount {get;private set;}
        void PlaceApprovedInteriorSets()
        {
            bool Prop(string name,float x,float z,float yaw,float scale=1,float lift=0)
            {
                if(!EnvironmentModel("Industry",name,x,z,yaw,scale,true,lift))return false;
                LicensedInteriorSetCount++;return true;
            }
            switch(spec.number)
            {
                case 2:
                    Prop("RepairToolBench",19.7f,23.2f,180,1,.045f);
                    Prop("PolySteelShelves",21.5f,29.0f,-90,.103f,.045f);
                    break;
                case 3:
                    Prop("LoadedWarehouseRack",20.1f,15.0f,180,.84f,.045f);
                    EnvironmentModel("Industry","LoadedWarehouseRack",23.4f,15,180,.84f,true,.045f);
                    break;
                case 4:
                    if(Prop("TevyOldWarehouse",-35.8f,21.4f,0,.86f,-.32f))Landmarks.Add(("Old storage warehouse",new Vector3(-35.8f,0,21.4f)));
                    Prop("LoadedWarehouseRack",-12.6f,25.3f,90,.88f,.045f);
                    EnvironmentModel("Industry","LoadedWarehouseRack",-12.6f,30.25f,90,.88f,true,.045f);
                    break;
                case 6:
                    Prop("RepairToolBench",-48.8f,41.4f,90,1.07f,.10f);
                    Prop("PolySteelShelves",-49.7f,45.5f,-90,.107f,.10f);
                    break;
                case 8:
                    Prop("RepairToolBench",17.1f,21,180,1,.045f);
                    Prop("PolySteelShelves",17.9f,23.4f,-90,.103f,.045f);
                    break;
                case 15:
                    Prop("PolySteelShelves",16.2f,24.4f,-90,.113f,.045f);
                    EnvironmentModel("Industry","PolySteelShelves",16.2f,27.2f,-90,.113f,true,.045f);
                    break;
                case 17:
                    if(Prop("TevyOldWarehouse",-38.5f,-13.2f,0,.86f,-.32f))Landmarks.Add(("Old service warehouse",new Vector3(-38.5f,0,-13.2f)));
                    Prop("LoadedWarehouseRack",20.1f,15.0f,180,.84f,.045f);
                    EnvironmentModel("Industry","LoadedWarehouseRack",23.4f,15,180,.84f,true,.045f);
                    break;
            }
        }
        public int LicensedCivicInteriorCount {get;private set;}
        void PlaceApprovedCivicRooms()
        {
            bool Room(string id,float x,float z,float yaw,float scale=1,float lift=.045f)
            {
                if(!EnvironmentModel("Civic",id,x,z,yaw,scale,true,lift))return false;
                LicensedCivicInteriorCount++;return true;
            }
            switch(spec.number)
            {
                case 11:
                    Room("TevyLobbySet",-10.1f,23.5f,12,1.05f);
                    if(Room("TevyLiftLobby",12.2f,29.5f,180,1.16f))Landmarks.Add(("Hotel lift lobby",new Vector3(12.2f,0,29.5f)));
                    break;
                case 13:
                    Room("TevyBunkerControl",-21.7f,23,90,.89f,-.038f);
                    break;
                case 14:
                    Room("TevyLobbySet",-10.8f,19.9f,0,.92f);
                    if(Room("TevyMeetingRoom",12.5f,28.8f,-90,1.0f))Landmarks.Add(("Editorial meeting room",new Vector3(12.5f,0,28.8f)));
                    break;
                case 16:
                    Room("TevyMeetingRoom",23.1f,26.4f,0,1.10f);
                    break;
                case 18:
                    if(Room("TevyBunkerControl",-12.9f,29.1f,90,1.34f,-.073f))Landmarks.Add(("Base control bunker",new Vector3(-12.9f,0,29.1f)));
                    break;
            }
        }
        public int LicensedHomeStationCount {get;private set;}
        void PlaceApprovedHomeStationSets()
        {
            bool Prop(string id,float x,float z,float yaw,float size=1,float lift=.045f)
            {
                if(!EnvironmentModel("Buildings",id,x,z,yaw,size,true,lift))return false;
                LicensedHomeStationCount++;return true;
            }
            switch(spec.number)
            {
                case 2:
                    Prop("TevyPineTable",11.4f,24.7f,90,1.10f);
                    break;
                case 5:
                    Prop("TevyFurnishedRoom",8.55f,26.3f,0,1.08f);
                    Prop("TevyPineTable",-9.15f,28.1f,90,1.14f);
                    break;
                case 6:
                    Prop("AirfieldPowerCart",-46.8f,44.1f,90,1,.10f);
                    break;
                case 8:
                    Prop("TevyPineTable",-11.1f,7.5f,90,1.04f);
                    Prop("TevyFurnishedRoom",19.2f,36.0f,180,1f);
                    break;
                case 10:
                    Prop("TevyRailBench",3.1f,-12.15f,15,1.06f);
                    EnvironmentModel("Buildings","TevyRailBench",3.1f,11.85f,15,1.06f,true,.045f);
                    break;
                case 20:
                    Prop("AirfieldPowerCart",-27.7f,28.65f,90,1.05f);
                    break;
            }
        }
        public int LicensedStationOperationsCount {get;private set;}
        void PlaceApprovedStationOperations()
        {
            bool SiteProp(string folder,string id,float x,float z,float heading,float size,float lift=.045f)
            {
                if(!EnvironmentModel(folder,id,x,z,heading,size,true,lift))return false;
                LicensedStationOperationsCount++;return true;
            }
            switch(spec.number)
            {
                case 7:
                    Hall("CONVOY SERVICE STOP",-25,37,16,12,4.3f,steel,false);
                    SiteProp("Civic","SecurityIntakeProps",-24.4f,38.1f,0,.79f);
                    break;
                case 10:
                    if(SiteProp("Civic","TevyTicketHall",-21.9f,19.1f,0,.86f))Landmarks.Add(("Station ticket hall",new Vector3(-21.9f,0,19.1f)));
                    EnvironmentModel("Buildings","TevyRailBench",-26.4f,19.2f,90,1,true,.045f);
                    break;
                case 14:
                    SiteProp("Civic","TevyCubicles",7.4f,20.1f,0,1.09f);
                    EnvironmentModel("Civic","TevyCubicles",8.0f,24.5f,90,1.09f,true,.045f);
                    break;
                case 17:
                    SiteProp("Civic","TevyCubicles",-43.0f,49.6f,0,1.03f);
                    SiteProp("Civic","SecurityIntakeProps",11.5f,14.4f,0,.59f);
                    break;
                case 20:
                    SiteProp("Industry","TevyFactoryConsole",-35.6f,39.5f,0,.91f);
                    break;
            }
        }
        public int LicensedDetailCount {get;private set;}
        void PlaceApprovedDetailSweep()
        {
            void Detail(string id,float x,float z,float yaw,float size,bool solid,float height=.068f)
            {
                if(!EnvironmentModel("Detail",id,x,z,yaw,size,solid,height))return;
                LicensedDetailCount++;
            }
            switch(spec.number)
            {
            case 1:
                Detail("PolyHangingLamp",-32.4f,4.6f,0f,0.62f,false,4.94f);
                Detail("PolyToolbox",28.05f,45.69f,10f,1f,false,0.57f);
                Detail("PolyUtilityCabinet",-13.5f,31.8f,180f,1.12f,true);
                break;
            case 2:
                Detail("PolyCardboardBox",19.2f,26f,-20f,1.28f,false);
                Detail("PolyToolbox",19.35f,23.36f,180f,0.95f,false,0.91f);
                Detail("TevyFarmCupboard",9.3f,27.6f,90f,1f,true);
                Detail("TevyPineChair",11.09f,25.54f,0f,1f,true);
                break;
            case 3:
                Detail("DriverCheckin",10.65f,15.83f,0f,1f,true);
                Detail("PolyCardboardBox",21.1f,13.9f,-11f,1.26f,false);
                Detail("PolyUtilityCabinet",6.4f,18.45f,0f,1.2f,true);
                break;
            case 4:
                Detail("PolyHangingLamp",-13.5f,28.2f,0f,0.78f,false,5.94f);
                Detail("PolyCardboardBox",-10.3f,29.2f,12f,1.38f,false);
                Detail("PolyRedToolChest",-10.9f,24.3f,90f,1.17f,true);
                Detail("PolyUtilityCabinet",-14.3f,20.9f,90f,1.18f,true);
                break;
            case 5:
                Detail("PolyDrawerShelf",-10.8f,25.7f,90f,1.12f,true);
                Detail("TevyPineChair",-8.91f,27.2f,180f,1f,true);
                Detail("TevyTableLamp",-9.31f,28.18f,0f,1f,false,0.9f);
                break;
            case 6:
                Detail("AirportCheckin",-27.8f,32.9f,0f,0.96f,true);
                Detail("PolyHangingLamp",-18.36f,34.9f,0f,0.76f,false,5.64f);
                Detail("PolyToolbox",-48.9f,41.36f,90f,0.86f,false,0.92f);
                Detail("PolyRedToolChest",-28.26f,36.78f,96f,1.03f,true);
                Detail("PolyShopStool",-26.11f,33.54f,0f,1.03f,true);
                break;
            case 7:
                Detail("DriverCheckin",-29.4f,36.2f,88f,1f,true);
                Detail("PolyCardboardBox",-29.8f,39.6f,17f,1.37f,false);
                Detail("PolyToolbox",-28.1f,38.2f,15f,1.19f,false);
                Detail("PolyUtilityCabinet",-31.8f,40.4f,90f,1.14f,true);
                break;
            case 8:
                Detail("TevyFarmCupboard",-15.88f,7.4f,90f,1f,true);
                Detail("PolyCardboardBox",14.5f,22.85f,36f,1.19f,false);
                Detail("TevyPineChair",-11.23f,8.5f,0f,0.99f,true);
                Detail("TevyTableLamp",-11.02f,7.39f,0f,1f,false,0.801f);
                break;
            case 9:
                Detail("TunnelPump",-5.08f,20.8f,90f,1f,true);
                Detail("PolyHangingLamp",2.8f,27.0f,0f,0.58f,false,4.18f);
                Detail("PolyToolbox",-4.85f,24.3f,11f,1.23f,false);
                Detail("PolyRedToolChest",-5.64f,24.9f,88f,1.2f,true);
                Detail("PolyShopStool",-3.93f,24.8f,0f,1.05f,true);
                Detail("PolyUtilityCabinet",6.4f,14.8f,-90f,1.36f,true);
                break;
            case 10:
                Detail("PolyCardboardBox",-26.16f,21.8f,11f,0.92f,false);
                break;
            case 11:
                Detail("PolyCardboardBox",-6.28f,23.7f,22f,1.21f,false);
                Detail("PolyDrawerShelf",-14.7f,26f,90f,1f,true);
                Detail("TevyPineChair",-12.0f,25.85f,192f,1f,true);
                Detail("TevyTableLamp",-9.8f,23.6f,0f,1f,false,0.86f);
                break;
            case 12:
                Detail("VaultDepositWall",-12.7f,31.6f,180f,1.16f,true);
                Detail("VaultDepositWall",-11.53f,31.6f,180f,1.16f,true);
                Detail("VaultDepositWall",-10.36f,31.6f,180f,1.16f,true);
                Detail("VaultDepositWall",-9.19f,31.6f,180f,1.16f,true);
                Detail("VaultRoomSafe",-14.24f,30.9f,160f,1.23f,true);
                Detail("PolyDrawerShelf",-13.92f,22.5f,90f,1.09f,true);
                break;
            case 13:
                Detail("PolyToolbox",-14f,24.4f,0f,0.92f,false);
                Detail("PolyShopStool",-12.1f,24.1f,90f,1.05f,true);
                Detail("PolyUtilityCabinet",-9.1f,21.7f,-90f,1.19f,true);
                break;
            case 14:
                Detail("PolyDrawerShelf",-16.6f,21.0f,90f,1.07f,true);
                Detail("PolyCardboardBox",-14.8f,21.5f,17f,1.4f,false);
                break;
            case 15:
                Detail("FactoryConveyor",11.1f,24.8f,0f,1f,true);
                Detail("FactoryConveyor",11.1f,26.8f,0f,1f,true);
                Detail("FactoryConveyor",11.1f,28.8f,0f,1f,true);
                Detail("FactoryConveyor",11.1f,30.8f,0f,1f,true);
                Detail("PolyHangingLamp",9.1f,29.5f,0f,0.82f,false,6.1f);
                Detail("PolyRedToolChest",14.2f,26.6f,90f,1.19f,true);
                Detail("PolyShopStool",12.8f,28.8f,0f,1.08f,true);
                break;
            case 16:
                Detail("PolyCardboardBox",24.5f,20.13f,5f,1.23f,false);
                Detail("PolyToolbox",28.3f,23.2f,12f,1.1f,false);
                Detail("PolyRedToolChest",28.4f,26.2f,90f,1.09f,true);
                Detail("PolyUtilityCabinet",27.3f,29.6f,180f,1.1f,true);
                Detail("PolyDrawerShelf",10.7f,28.7f,90f,1.08f,true);
                Detail("TevyFarmCupboard",10.12f,23.92f,90f,1.02f,true);
                Detail("TevyPineChair",12.55f,23.72f,67f,1.04f,true);
                break;
            case 17:
                Detail("DriverCheckin",22.75f,11.5f,0f,0.98f,true);
                Detail("PolyHangingLamp",19.7f,17.1f,0f,0.65f,false,4.44f);
                Detail("PolyCardboardBox",23.3f,13.3f,12f,1.4f,false);
                Detail("PolyShopStool",21.2f,10.5f,18f,1.06f,true);
                Detail("PolyUtilityCabinet",6.1f,14.82f,90f,1.31f,true);
                break;
            case 18:
                Detail("PolyHangingLamp",18.6f,28.3f,0f,0.85f,false,5.85f);
                Detail("PolyToolbox",35.0f,45.34f,-2f,1.12f,false);
                Detail("PolyUtilityCabinet",-19.5f,31.3f,180f,1.23f,true);
                break;
            case 19:
                Detail("LabCorridorCorner",-6.25f,42.8f,90f,0.86f,true);
                Detail("PolyHangingLamp",2.9f,36f,0f,0.58f,false,4.18f);
                Detail("PolyShopStool",-3.05f,27.64f,0f,1.06f,true);
                Detail("PolyUtilityCabinet",6.63f,28.06f,-90f,1.19f,true);
                break;
            case 20:
                Detail("AirportCheckin",-19.3f,31.65f,0f,1.05f,true);
                Detail("AirportDepartures",-18.45f,37.8f,180f,1.08f,true);
                Detail("PolyHangingLamp",-18.42f,27.6f,0f,0.75f,false,5.7f);
                Detail("PolyRedToolChest",-29.6f,33.4f,90f,1.1f,true);
                Detail("PolyUtilityCabinet",-30.8f,36.5f,90f,1.11f,true);
                break;
            }
        }
        public int LicensedRoomPropCount {get;private set;}
        public int LicensedPlayableSeatCount {get;private set;}
        void PlaceApprovedRoomProps()
        {
            void RoomItem(string id,float x,float z,float yaw,float size)
            {
                if(EnvironmentModel("Detail",id,x,z,yaw,size,true,.068f))LicensedRoomPropCount++;
            }
            switch(spec.number)
            {
                case 1:
                    RoomItem("TevyTallLockers",34.80f,47.85f,180f,1.04f);
                    RoomItem("TevyTallLockers",36.08f,47.85f,180f,1.04f);
                    break;
                case 2:
                    RoomItem("TevyKitchenUnit",8.95f,26.06f,90f,1.02f);
                    RoomItem("PolyWoodChest",10.35f,29.1f,90f,1.1f);
                    break;
                case 3:
                    RoomItem("TevyBreakRoom",-45.2f,48.6f,0f,0.91f);
                    break;
                case 4:
                    RoomItem("PolyWoodChest",-12.5f,27.81f,90f,1.12f);
                    break;
                case 5:
                    RoomItem("TevyWoodDresser",6.2f,27.9f,90f,1.13f);
                    RoomItem("TevyKitchenUnit",-12.16f,26.86f,90f,1.17f);
                    RoomItem("PolyWoodChest",10.65f,24.2f,180f,1.23f);
                    break;
                case 6:
                    RoomItem("TevyTallLockers",-30.67f,36.75f,180f,1.08f);
                    break;
                case 8:
                    RoomItem("TevyWoodDresser",18.7f,38.25f,180f,1.05f);
                    RoomItem("TevyKitchenUnit",-15.85f,5.73f,90f,1.02f);
                    RoomItem("PolyWoodChest",-12.08f,11.5f,0f,1.15f);
                    break;
                case 9:
                    RoomItem("PolyWoodChest",-3.95f,18.45f,88f,1.2f);
                    break;
                case 10:
                    RoomItem("PolyWoodChest",-25.4f,21.8f,-12f,1.07f);
                    break;
                case 11:
                    RoomItem("TevyHotelBed",12.03f,22.75f,90f,1.13f);
                    RoomItem("TevyWoodDresser",14.35f,24.42f,90f,1.03f);
                    RoomItem("TevyIceMachine",9.22f,29.65f,180f,1.04f);
                    break;
                case 12:
                    RoomItem("TevyBreakRoom",-9.37f,25.88f,-90f,1.04f);
                    break;
                case 14:
                    RoomItem("TevyBreakRoom",-14.46f,29.22f,180f,1.06f);
                    break;
                case 15:
                    RoomItem("TevyTallLockers",18.2f,27.15f,-90f,1.11f);
                    RoomItem("TevyTallLockers",18.2f,28.4f,-90f,1.11f);
                    break;
                case 16:
                    RoomItem("TevyWoodDresser",9.3f,27.2f,90f,1.1f);
                    RoomItem("TevyKitchenUnit",8.52f,25.48f,90f,1.1f);
                    RoomItem("PolyWoodChest",10.42f,29.8f,0f,1.24f);
                    break;
                case 17:
                    RoomItem("TevyTallLockers",-46.34f,45.25f,180f,1f);
                    RoomItem("PolyWoodChest",21.4f,15.65f,0f,1.02f);
                    break;
                case 18:
                    RoomItem("TevyTallLockers",34.4f,47.6f,180f,1.13f);
                    RoomItem("TevyTallLockers",33.03f,47.6f,180f,1.13f);
                    break;
                case 20:
                    RoomItem("TevyBreakRoom",-26.6f,35.1f,0f,1.07f);
                    RoomItem("TevyTallLockers",-14.16f,35.9f,-90f,1.04f);
                    break;
            }
        }
        void PlaceApprovedCoachSeats()
        {
            // The approved passenger coach's own pairs. No seats in doorways or the center aisle.
            for(int car=0;car<3;car++)
            {
                float center=-15+car*15;
                foreach(float offset in new[]{-5.4f,-3.85f,3.85f,5.4f})
                    foreach(float x in new[]{6.24f,9.76f})
                        if(art.Licensed.PlaceScenery("Rail","TevyCoachSeats",Root,new Vector3(x,.171f,center+offset),Quaternion.Euler(0,offset<0?180:0,0),Vector3.one*.91f,true))LicensedPlayableSeatCount++;
            }
        }
        public int LicensedDeskLabCount {get;private set;}
        void PlaceApprovedDeskLabArt()
        {
            void Detail(string id,float x,float z,float yaw,float size,float lift,bool solid)
            {
                if(EnvironmentModel("Detail",id,x,z,yaw,size,solid,lift))LicensedDeskLabCount++;
            }
            // Lamp stands are small pieces of level architecture where a table was not already present.
            if(spec.number==9||spec.number==10||spec.number==13||spec.number==18)
            {
                var x=spec.number==9?-4.56f:spec.number==10?-23.35f:spec.number==13?-14f:-9.11f;
                var z=spec.number==9?24.42f:spec.number==10?15.04f:spec.number==13?24.29f:29.01f;
                var top=spec.number==18?.86f:.79f;
                var ground=LandscapeHeight(x,z);
                art.Box("Lamp station side table",Root,new Vector3(x,ground+top-.045f,z),new Vector3(.97f,.09f,.91f),steel,true);
                for(int j=-1;j<=1;j+=2)art.Box("Lamp table support",Root,new Vector3(x+j*.37f,ground+(top-.09f)*.5f,z),new Vector3(.07f,top-.09f,.8f),steel,true);
            }
            switch(spec.number)
            {
                case 1:
                    Detail("PolyOfficeNotepads",3.67f,35.12f,190f,0.6f,1.03f,false);
                    break;
                case 3:
                    Detail("PolyOfficeNotepads",10.69f,15.5f,5f,0.64f,1.03f,false);
                    break;
                case 4:
                    Detail("TevySteelWallShelf",-20.65f,25.25f,90f,1.25f,1.52f,false);
                    break;
                case 5:
                    Detail("PolyReferenceBooks",-10.65f,25.65f,90f,0.86f,1.88f,false);
                    break;
                case 6:
                    Detail("TevySteelWallShelf",-33.18f,34.25f,90f,1.1f,1.52f,false);
                    break;
                case 7:
                    Detail("PolyOfficeNotepads",-29.51f,36.21f,90f,0.67f,1.03f,false);
                    break;
                case 8:
                    Detail("PolyReferenceBooks",-15.91f,7.4f,90f,0.89f,1.78f,false);
                    break;
                case 9:
                    Detail("TevySteelWallShelf",-6.76f,26.89f,90f,1.08f,1.46f,false);
                    Detail("PolyDeskLamp",-4.56f,24.42f,0f,0.69f,0.79f,false);
                    break;
                case 10:
                    Detail("PolyDeskLamp",-23.35f,15.04f,180f,0.64f,0.79f,false);
                    break;
                case 11:
                    Detail("PolyOfficeNotepads",-10.48f,23.63f,18f,0.62f,1.04f,false);
                    Detail("PolyReferenceBooks",-14.58f,26f,90f,0.91f,1.9f,false);
                    break;
                case 12:
                    Detail("PolyOfficeNotepads",10.71f,22.03f,0f,0.64f,1.04f,false);
                    Detail("PolyDeskLamp",13.02f,21.81f,15f,0.75f,0.99f,false);
                    break;
                case 13:
                    Detail("TevyServerRoom",-20.3f,18.53f,90f,0.79f,0.068f,true);
                    Detail("PolyDeskLamp",-14.0f,24.29f,0f,0.69f,0.79f,false);
                    break;
                case 14:
                    Detail("PolyOfficeNotepads",-2.8f,19.7f,90f,0.68f,0.85f,false);
                    Detail("PolyReferenceBooks",-16.59f,20.98f,90f,0.86f,1.95f,false);
                    Detail("PolyDeskLamp",-2.7f,24.0f,-18f,0.68f,0.84f,false);
                    break;
                case 15:
                    Detail("TevySteelWallShelf",19.61f,28.2f,-90f,1.2f,1.51f,false);
                    break;
                case 16:
                    Detail("TevySteelWallShelf",28.96f,23.35f,-90f,1.15f,1.52f,false);
                    Detail("PolyReferenceBooks",10.69f,28.68f,90f,0.9f,1.9f,false);
                    break;
                case 17:
                    Detail("PolyOfficeNotepads",22.91f,11.2f,180f,0.67f,1.03f,false);
                    break;
                case 18:
                    Detail("TevyServerRoom",-17.25f,20.2f,90f,0.96f,0.068f,true);
                    Detail("PolyDeskLamp",-9.11f,29.01f,-90f,0.77f,0.86f,false);
                    break;
                case 19:
                    Detail("TevySteelWallShelf",-6.76f,26.9f,90f,1.12f,1.48f,false);
                    Detail("TevyLabSink",-5.62f,31.27f,90f,1.07f,0.068f,true);
                    Detail("TevyLabExtractor",-5.75f,34.98f,90f,1.08f,0.068f,true);
                    break;
                case 20:
                    Detail("PolyOfficeNotepads",-19.42f,31.69f,12f,0.68f,1.14f,false);
                    break;
            }
        }
        public int LicensedExtraDressingCount {get;private set;}
        // Extra cover and yard dressing from models already in the project.
        // Placements stay clear of objective anchors, collect/destroy side
        // points, spawn, the APC bay and the south gate lane.
        void PlaceExtraDressing()
        {
            bool Extra(string folder,string id,float x,float z,float yaw,float scale,float lift=.068f)
            {
                if(IsNearObjective(x,z,4.6f))return false;
                if(coast&&z<-40)return false;
                if(Mathf.Abs(x)<7.5f&&z<-Extent+15)return false;
                Vector3 at=new Vector3(x,0,z);
                if((at-spec.spawn.At()).sqrMagnitude<25f)return false;
                Vector3 bay=new Vector3(22,0,spec.layout=="prison"?-29:-40);
                if((at-bay).sqrMagnitude<42.25f)return false;
                foreach(var side in new[]{new Vector3(-29,0,12),new Vector3(29,0,20),new Vector3(-30,0,36),new Vector3(29,0,39),new Vector3(-20,0,-31),new Vector3(21,0,-32)})
                    if((at-side).sqrMagnitude<16f)return false;
                if(!EnvironmentModel(folder,id,x,z,yaw,scale,true,lift))return false;
                LicensedExtraDressingCount++;return true;
            }
            switch(spec.number)
            {
                case 1:
                    Extra("Prison","PolyYardConcreteBarrier",-13,-24,88,1.14f,0);
                    Extra("Prison","PolyYardConcreteBarrier",13,-24,88,1.14f,0);
                    Extra("Detail","PolyUtilityCabinet",24,34,180,1.1f);break;
                case 2:
                    Extra("Detail","PolyCardboardBox",22,16,-18,1.25f);
                    Extra("Detail","PolyUtilityCabinet",-22,-6,90,1.15f);
                    Extra("Crate","PolyHavenCrate",18,-18,24,1.35f,.02f);break;
                case 3:
                    Extra("Crate","PolyHavenCrate",-18,-16,15,1.35f,.02f);
                    Extra("Detail","PolyUtilityCabinet",-20,24,180,1.15f);
                    Extra("Port","TevyForklift",-24,-28,-22,.95f,.015f);break;
                case 4:
                    Extra("Crate","PolyHavenCrate",-26,4,20,1.35f,.02f);
                    Extra("Detail","PolyRedToolChest",26,2,-90,1.1f);
                    Extra("Detail","PolyCardboardBox",-18,-18,12,1.25f);break;
                case 5:
                    Extra("Civic","PolyEstateChair",-20,8,35,.95f,0);
                    Extra("Crate","PolyHavenCrate",21,6,-14,1.35f,.02f);
                    Extra("Detail","PolyCardboardBox",-24,-14,18,1.25f);break;
                case 6:
                    Extra("Crate","PolyHavenCrate",-38,8,10,1.4f,.02f);
                    Extra("Detail","PolyRedToolChest",28,-28,90,1.1f);
                    Extra("Detail","PolyCardboardBox",-34,-30,-12,1.3f);break;
                case 7:
                    Extra("Crate","PolyHavenCrate",-20,-12,16,1.4f,.02f);
                    Extra("Detail","PolyCardboardBox",20,8,-20,1.3f);
                    Extra("Detail","PolyUtilityCabinet",-22,24,90,1.15f);break;
                case 8:
                    Extra("Crate","PolyHavenCrate",-26,-18,22,1.35f,.02f);
                    Extra("Detail","PolyCardboardBox",26,-16,-16,1.25f);
                    Extra("Detail","PolyUtilityCabinet",-28,28,90,1.15f);break;
                case 9:
                    Extra("Detail","PolyRedToolChest",-5.6f,-2,90,1.05f);
                    Extra("Detail","PolyUtilityCabinet",5.8f,34,-90,1.15f);
                    Extra("Crate","PolyHavenCrate",-5.7f,44,8,1.3f,.02f);break;
                case 10:
                    Extra("Crate","PolyHavenCrate",-18,-18,14,1.35f,.02f);
                    Extra("Detail","PolyCardboardBox",-24,2,-10,1.25f);
                    Extra("Detail","PolyUtilityCabinet",24,-24,180,1.15f);break;
                case 11:
                    Extra("Civic","HotelBellTrolley",-24,4,28,1.1f,0);
                    Extra("Crate","PolyHavenCrate",24,-8,-18,1.35f,.02f);
                    Extra("Detail","PolyCardboardBox",-26,-18,15,1.25f);break;
                case 12:
                    Extra("Detail","PolyUtilityCabinet",-24,6,90,1.15f);
                    Extra("Crate","PolyHavenCrate",24,4,12,1.35f,.02f);
                    Extra("Detail","PolyCardboardBox",-26,-16,-14,1.25f);break;
                case 13:
                    Extra("Detail","PolyUtilityCabinet",22,8,180,1.15f);
                    Extra("Crate","PolyHavenCrate",-28,-8,20,1.35f,.02f);
                    Extra("Detail","PolyCardboardBox",28,-20,-12,1.25f);break;
                case 14:
                    Extra("Detail","PolyCardboardBox",-24,2,16,1.25f);
                    Extra("Crate","PolyHavenCrate",24,-6,-15,1.35f,.02f);
                    Extra("Detail","PolyUtilityCabinet",-26,-20,90,1.15f);break;
                case 15:
                    Extra("Detail","PolyRedToolChest",-30,-6,90,1.1f);
                    Extra("Crate","PolyHavenCrate",28,0,-20,1.4f,.02f);
                    Extra("Detail","PolyCardboardBox",-26,-20,10,1.3f);break;
                case 16:
                    Extra("Crate","PolyHavenCrate",-20,8,18,1.35f,.02f);
                    Extra("Detail","PolyCardboardBox",-26,-14,-16,1.25f);
                    Extra("Detail","PolyUtilityCabinet",34,2,180,1.15f);break;
                case 17:
                    Extra("Crate","PolyHavenCrate",-18,26,14,1.4f,.02f);
                    Extra("Detail","PolyUtilityCabinet",38,24,180,1.15f);
                    Extra("Detail","PolyCardboardBox",-28,-30,-12,1.3f);break;
                case 18:
                    Extra("Prison","PolyYardConcreteBarrier",-16,-22,88,1.14f,0);
                    Extra("Prison","PolyYardConcreteBarrier",16,-22,88,1.14f,0);
                    Extra("Detail","PolyUtilityCabinet",-24,18,90,1.15f);break;
                case 19:
                    Extra("Detail","PolyUtilityCabinet",-5.7f,-4,90,1.15f);
                    Extra("Detail","PolyRedToolChest",5.8f,8,-90,1.05f);
                    Extra("Crate","PolyHavenCrate",-5.7f,48,10,1.3f,.02f);break;
                case 20:
                    Extra("Crate","PolyHavenCrate",-38,2,16,1.4f,.02f);
                    Extra("Detail","PolyUtilityCabinet",30,-24,180,1.15f);
                    Extra("Detail","PolyCardboardBox",-34,-28,-14,1.3f);break;
            }
        }
        void PlaceApprovedPrisonYard()
        {
            var searchAt=new Vector3(12.3f,LandscapeHeight(12.3f,-36.4f)-.015f,-36.4f);
            var search=art.Licensed.PlaceScenery("Prison","PolyYardSearchlight",Root,searchAt,Quaternion.Euler(0,41,0),Vector3.one*4.5f,true);
            if(search)
            {
                LicensedPrisonYardCount++;
                var spot=WorldArt.Group("Portable yard light spill",Root,searchAt+Vector3.up*.54f);
                spot.rotation=Quaternion.LookRotation(new Vector3(-.63f,-.14f,.76f));
                var lamp=spot.gameObject.AddComponent<Light>();lamp.type=LightType.Spot;
                lamp.range=18;lamp.spotAngle=48;lamp.intensity=1.65f;lamp.color=WorldArt.Hex(0xd9e6ce);
            }
            bool fence=false;
            for(int i=0;i<6;i++)fence|=EnvironmentModel("Prison","PolyYardFence",-15.4f-i*2.14f,-39.3f,0,1,true,-.105f);
            if(fence)LicensedPrisonYardCount++;
            bool concreteBarrier=false;
            foreach(float x in new[]{-7.7f,7.7f})concreteBarrier|=EnvironmentModel("Prison","PolyYardConcreteBarrier",x,-43.8f,88,1.14f);
            if(concreteBarrier)LicensedPrisonYardCount++;
            bool wall=false;
            foreach(float x in new[]{-7.2f,7.2f})
            {
                var fixture=art.Licensed.PlaceScenery("Prison","PolyYardWallLight",Root,new Vector3(x,3.6f,14.14f),Quaternion.identity,Vector3.one*1.38f);
                if(!fixture)continue;
                wall=true;var light=WorldArt.Group("Control block wall light",Root,new Vector3(x,3.93f,13.82f)).gameObject.AddComponent<Light>();
                light.type=LightType.Point;light.range=8.5f;light.intensity=.90f;light.color=WorldArt.Hex(0xf6dbb1);
            }
            if(wall)LicensedPrisonYardCount++;
            bool bank=false;
            for(int i=0;i<3;i++)bank|=EnvironmentModel("Prison","TevyYardEarthBarrier",-10.8f-i*1.08f,-46,10,1.06f,true,-.045f);
            if(bank)LicensedPrisonYardCount++;
        }
        void PlaceApprovedPrisonInterior()
        {
            if(EnvironmentModel("Prison","HerioCellBlock",-48,-11,180,.75f,true,-1.60f))
            {LicensedPrisonInteriorCount++;Landmarks.Add(("Old industrial wing",new Vector3(-48,0,-11)));}
            if(EnvironmentModel("Prison","VinishPrisonCell",-27.7f,-7.8f,180,.94f))LicensedPrisonInteriorCount++;
            if(EnvironmentModel("Prison","BrightPrisonWing",40,-7,0,1,true,.055f))
            {
                LicensedPrisonInteriorCount++;Landmarks.Add(("Canteen and mezzanine",new Vector3(40,0,-7)));
                const float x=40,z=-7;
                art.Box("Canteen floor",Root,new Vector3(x,.02f,z),new Vector3(20.3f,.11f,14.4f),concrete,true);
                art.Box("Canteen ceiling",Root,new Vector3(x,7.02f,z),new Vector3(20.5f,.21f,14.7f),steel,true);
                foreach(int side in new[]{-1,1})
                {
                    art.Box("Wing side wall",Root,new Vector3(x+10.16f*side,3.50f,z),new Vector3(.28f,7.0f,14.5f),concrete,true);
                    var lamp=WorldArt.Group("Wing overhead light",Root,new Vector3(x+side*5,6.04f,z)).gameObject.AddComponent<Light>();
                    lamp.type=LightType.Point;lamp.intensity=1.65f;lamp.range=15;lamp.color=WorldArt.Hex(0xd7eef5);
                }
                art.Box("Rear wing wall",Root,new Vector3(x,3.5f,z-7.18f),new Vector3(20.4f,7,.30f),concrete,true);
                art.Box("Wing front left",Root,new Vector3(x-5.27f,3.5f,z+7.18f),new Vector3(9.9f,7,.30f),concrete,true);
                art.Box("Wing front right",Root,new Vector3(x+7.35f,3.5f,z+7.18f),new Vector3(5.7f,7,.30f),concrete,true);
                art.Box("Wing door header",Root,new Vector3(x+2.07f,5.45f,z+7.18f),new Vector3(4.8f,3.1f,.32f),steel,true);
            }
            if(EnvironmentModel("Prison","TevyShowerBay",45,4,180,1))
            {
                LicensedPrisonInteriorCount++;
                EnvironmentModel("Prison","TevyShowerBay",46.23f,4,180,1);
                EnvironmentModel("Prison","TevyShowerBay",47.46f,4,180,1);
            }
            if(EnvironmentModel("Prison","VinishVisitingBooth",42,6,-90,1))LicensedPrisonInteriorCount++;
            if(EnvironmentModel("Prison","VinishGuardDesk",3.8f,35,180,1))LicensedPrisonInteriorCount++;
            if(EnvironmentModel("Prison","SolitaryCellDoor",35.7f,.15f,0,1))LicensedPrisonInteriorCount++;
        }
    }
}
