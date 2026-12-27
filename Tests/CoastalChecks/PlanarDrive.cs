using System;
using SpeedEmpire.Coastal;

// Deterministic horizontal-motion fixture. The actual suspension, jumps and collisions run in Unity.
internal static class PlanarDrive
{
    public static float Run(CoastalCourse course,bool freight)
    {
        const float dt=.02f;var road=course.Sample(.018f);var progress=new RunProgress();progress.Start(road.t);
        float x=road.x,z=road.z,vx=0,vz=0,heading=(float)Math.Atan2(road.ForwardX,road.ForwardZ);
        float yaw=0,steer=0;int mh=-1,bh=-1;bool sawFork=false;
        float top=CoastalHandling.TopSpeed(0,0),thrust=CoastalHandling.Thrust(0,0);
        for(int tick=0;tick<10000;tick++)
        {
            road=course.Project(x,z,road.freight,ref mh,ref bh);
            float hx=(float)Math.Sin(heading),hz=(float)Math.Cos(heading),speed=vx*hx+vz*hz,side=vx*hz-vz*hx;
            var guide=CoastalDrivingLine.Aim(course,road,x,z,hx,hz,speed,-1.7f,freight,2);
            if(road.t>.21f && road.t<.29f && road.freight==freight)sawFork=true;
            if(road.error>road.w+1.1f)throw new Exception($"Driver left the road on line {freight} at {road.t:F3}, offset {road.side:F2}");
            progress.Step(course,road,true,true,Math.Max(2,speed*dt*1.8f),tick,course.Data.laps);
            if(progress.Finished && sawFork)return tick*dt;
            steer+=Math.Clamp(guide.Turn-steer,-3.5f*dt,3.5f*dt);
            float pedal=speed>guide.Limit+1?-1:speed<guide.Limit?1:.2f;
            float power=CoastalHandling.Acceleration(speed,pedal,1,false,false,top,thrust);
            float lateral=Math.Clamp(side*6.8f,-22,22);
            vx+=(hx*power-hz*lateral)*dt;vz+=(hz*power+hx*lateral)*dt;
            yaw+=((CoastalHandling.YawRate(steer,speed,top,false)-yaw)*11.5f-1.9f*yaw)*dt;
            heading+=yaw*dt;x+=vx*dt;z+=vz*dt;
        }
        throw new Exception("Driver did not finish both laps on selected line "+freight);
    }
}
