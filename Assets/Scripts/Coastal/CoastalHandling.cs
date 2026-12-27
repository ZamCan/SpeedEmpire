using System;

namespace SpeedEmpire.Coastal
{
    public static class CoastalHandling
    {
        public static float TopSpeed(int car,int level)=>41+car*1.4f+level*2;
        public static float Thrust(int car,int level)=>8.5f+car*.28f+level*.78f;
        public static float YawRate(float steer,float speed,float top,bool drift)
        {
            float speedMix=Math.Max(0,Math.Min(1,(speed-7)/(top-7)));
            return steer*(1.42f+(.68f-1.42f)*speedMix)*Math.Min(1,Math.Abs(speed)/4)*(drift?1.48f:1);
        }
        public static float Acceleration(float speed,float throttle,float grip,bool sliding,bool boost,float top,float thrust)
        {
            float power=throttle<-.15f?(speed>1?(sliding?-4.7f:-16f):speed>-.1f?0:2f):thrust*Math.Max(0,Math.Min(throttle,1))*grip;
            if(boost)power+=8.3f;
            float cap=top*(boost?1.24f:1f)*(.62f+.38f*grip);
            return power-speed*Math.Abs(speed)*(thrust+(boost?8.3f:0))/(cap*cap)-speed*.014f;
        }
    }
}
