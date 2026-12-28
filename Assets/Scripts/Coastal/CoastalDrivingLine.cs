using System;

namespace SpeedEmpire.Coastal
{
    public struct DriverTarget
    {
        public RoadSample Road;
        public float Bend,Turn,Limit;
    }
    public static class CoastalDrivingLine
    {
        // Road-space lookahead is shared by the live drivers and the planar handling regression.
        public static DriverTarget Aim(CoastalCourse course,RoadSample road,float x,float z,float headingX,float headingZ,float speed,float lane,bool freight,int driver)
        {
            float look=Math.Max(9,Math.Min(27,8+Math.Max(0,speed)*.49f));
            float ratio=course.InFreight(road.t) && freight?course.Data.length*(course.ForkEnd-course.ForkStart)/course.FreightLength:1;
            float t=road.t+look*ratio/course.Data.length;
            var target=course.Sample(t,freight);var next=course.Sample(t+17*ratio/course.Data.length,freight);
            lane=Math.Max(-target.w+1.8f,Math.Min(target.w-1.8f,lane));
            float dx=target.x+target.rx*lane-x,dz=target.z+target.rz*lane-z;
            float radians=(float)Math.Atan2(dx*headingZ-dz*headingX,dx*headingX+dz*headingZ);
            float dot=road.ForwardX*next.ForwardX+road.ForwardZ*next.ForwardZ;
            float bend=(float)(Math.Acos(Math.Max(-1,Math.Min(1,dot)))*180/Math.PI);
            return new DriverTarget{Road=target,Bend=bend,Turn=Math.Max(-1,Math.Min(1,radians*1.95f)),Limit=Math.Max(10,Math.Min(37,31+driver*1.5f-bend*.42f))};
        }
    }
}
