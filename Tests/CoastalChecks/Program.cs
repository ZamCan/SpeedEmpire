using System;
using System.IO;
using System.Text.Json;
using SpeedEmpire.Coastal;

static class Program
{
    static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
    static RunProgress Run(CoastalCourse c,bool freight,int startTick)
    {
        var run=new RunProgress();run.Start(.018f);int tick=startTick;
        for(float t=.018f;t<c.Data.laps+.025f;t+=.0017f)
        {
            var road=c.Sample(t,freight);
            Check(run.Step(c,road,true,true,4.5f,++tick,c.Data.laps),"Continuous route rejected");
            if(run.Finished)break;
        }
        Check(run.Finished && run.Lap==c.Data.laps,"Incomplete route "+c.Data.title);return run;
    }
    static float SectorTime(int level)
    {
        float x=0,v=0,t=0;const float dt=.02f;
        while(x<250 && t<90)
        {
            v+=CoastalHandling.Acceleration(v,1,1,false,false,CoastalHandling.TopSpeed(0,level),CoastalHandling.Thrust(0,level))*dt;
            x+=v*dt;t+=dt;
        }
        return t;
    }
    static void Main()
    {
        float stock=SectorTime(0),tuned=SectorTime(1);
        Check(tuned<stock-.25f,"Upgrade must improve a 250 m level sector");
        Console.WriteLine($"250 m longitudinal handling fixture: stock {stock:F2}s, first upgrade {tuned:F2}s.");
        int count=0;
        foreach(string file in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory,"Courses"),"*.json"))
        {
            var c=new CoastalCourse(JsonSerializer.Deserialize<CourseData>(File.ReadAllText(file),new JsonSerializerOptions{IncludeFields=true}));
            if(c.HasFreight)
            {
                var wall=PlanarDrive.Run(c,false);var cut=PlanarDrive.Run(c,true);
                Console.WriteLine($"Planar two-lap road fixture: sea wall {wall:F1}s, freight {cut:F1}s.");
            }
            var first=Run(c,false,1);var second=Run(c,c.HasFreight,3);var tie=Run(c,false,1);
            Check(RunProgress.Ahead(first,second)&&!RunProgress.Ahead(first,tie),"Finish order / shared tick");
            var run=new RunProgress();run.Start(.018f);
            Check(!run.Step(c,c.Sample(.57f),true,true,5,1,2),"Teleport accepted");
            Check(!run.Step(c,c.Sample(.019f),false,true,5,2,2),"Shoulder earned progress");
            for(float t=.018f;t<.97f;t+=.0021f)
            {
                var s=c.Sample(t,c.HasFreight);
                Check(run.Step(c,s,true,true,5,3,2),"Valid timing sector refused");
                int gate=run.Gate;float distance=run.Distance;run.Recover();
                Check(run.Gate==gate && run.Distance==distance && !run.Finished,"Recovery changed score");
            }
            var grid=new RunProgress();grid.Start(.985f);
            for(float pos=.985f;pos<1.04f;pos+=.001f)grid.Step(c,c.Sample(pos),true,true,5,0,2);
            Check(grid.Lap==0 && grid.Gate==0 && grid.Distance>.025f,"First crossing from the actual grid must begin lap one.");
            var practice=new RunProgress();practice.Start(.018f);var scenic=c.Sample(.55f);
            practice.RememberCruiseRoad(scenic,true);practice.Recover();
            Check(Math.Abs(practice.SafeT-.55f)<.0001f && practice.Gate==0 && practice.Lap==0 && !practice.Finished,"Cruise recovery must follow the explored road without race credit.");
            var back=new RunProgress();back.Start(.009f);
            for(float t=.009f;t>-.12f;t-=.001f)back.Step(c,c.Sample(t),true,true,3,3,2);
            Check(back.Lap==0&&back.Gate==0&&!back.Finished,"Reverse finish counted");
            if(c.HasFreight)
            {
                Check(c.FreightLength<c.Data.length*(c.ForkEnd-c.ForkStart),"Freight route must save distance");
                foreach(bool branch in new[]{false,true})
                {
                    int main=-1,alt=-1;var s=c.Sample((c.ForkStart+c.ForkEnd)*.5f,branch);
                    var p=c.Project(s.x,s.z,branch,ref main,ref alt);
                    Check(p.freight==branch && p.error<.02f,"Fork projected to wrong lane");
                }
            }
            count++;
        }
        Check(count==4,"Expected all four courses");Console.WriteLine("Passed route sampling, both racing lines, ordered sectors, recovery, reverse crossings, skipping and finish order for four courses.");
    }
}
