using System;

namespace MarkStone
{
    // Engine-neutral calculations. Physics casts and input collection stay with the controllers.
    internal static class MotionRules
    {
        public static float MoveTowards(float current,float target,float delta)
        {
            if(delta<=0)return current;
            float gap=target-current;
            return Math.Abs(gap)<=delta?target:current+Math.Sign(gap)*delta;
        }
        public static float VehicleSpeed(float current,float throttle,bool brake,float dt)
        {
            if(brake)return MoveTowards(current,0,22*dt);
            throttle=Math.Max(-1,Math.Min(1,throttle));
            return MoveTowards(current,throttle*(throttle>=0?13.8f:5.5f),dt*(throttle==0?3.3f:6.7f));
        }
        public static float VehicleYaw(float steering,float speed,float dt) => steering*Math.Max(-7,Math.Min(7,speed))*14*dt;
        public static bool VehicleHitsGate(float speed,float southHeading,float noseX,float noseZ,float gateGuideZ,bool open)
            => !open&&speed>4&&southHeading<-.65f&&Math.Abs(noseX)<2.12f&&noseZ<=gateGuideZ-1.35f;
        public static bool VehicleClearedGate(float x,float z,float worldExtent,bool open)
            => open&&Math.Abs(x)<4&&z < -worldExtent-4;
        public static float StanceHeight(bool prone,bool crouch) => prone?.75f:crouch?1.21f:1.82f;
        public static bool LowProfile(float capsuleHeight,bool crouchRequested) => crouchRequested||capsuleHeight<1.70f;
        public static bool Crawl(float capsuleHeight,bool proneRequested) => proneRequested||capsuleHeight<.99f;
        public static float FootSpeed(bool prone,bool crouch,bool sprint) => prone?1.22f:crouch?2.12f:sprint?6.5f:3.75f;
        public static bool CanSprint(float forward,bool crouch,bool shift,bool aim)
            => forward>.1f&&!crouch&&shift&&!aim;
    }
}
