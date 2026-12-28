using System;

namespace SpeedEmpire.Coastal
{
    [Serializable] public sealed class RoadPoint
    {
        public float x, y, z, rx, rz, bank, w, t;
    }
    [Serializable] public sealed class Placement
    {
        public string model, text;
        public float x, y, z, yaw, scale;
    }
    [Serializable] public sealed class CourseData
    {
        public string id, title, theme, ground;
        public int laps;
        public float length, halfWidth;
        public RoadPoint[] main, freight, launch, landing;
        public float[] gates;
        public Placement[] props, signs;
    }
    public struct RoadSample
    {
        public float x,y,z,rx,rz,bank,w,t,side,error;
        public bool freight;
        public float ForwardX => -rz;
        public float ForwardZ => rx;
    }
    public sealed class CoastalCourse
    {
        public readonly CourseData Data;
        public readonly float FreightLength;
        readonly float minX=float.MaxValue,maxX=float.MinValue,minZ=float.MaxValue,maxZ=float.MinValue;
        public CoastalCourse(CourseData data)
        {
            Data=data;
            if (data.main==null || data.main.Length<3 || data.length<=0 || data.gates==null || data.gates.Length==0)
                throw new ArgumentException("A course needs a measured loop and ordered timing gates.");
            if (HasFreight)
            {
                foreach(var point in data.freight)
                {
                    minX=Math.Min(minX,point.x);maxX=Math.Max(maxX,point.x);
                    minZ=Math.Min(minZ,point.z);maxZ=Math.Max(maxZ,point.z);
                }
                for (int i=1;i<data.freight.Length;i++)
                {
                    var a=data.freight[i-1];var b=data.freight[i];
                    FreightLength+=(float)Math.Sqrt((b.x-a.x)*(b.x-a.x)+(b.z-a.z)*(b.z-a.z)+(b.y-a.y)*(b.y-a.y));
                }
            }
        }
        public bool HasFreight => Data.freight!=null && Data.freight.Length>1;
        public float ForkStart => HasFreight?Data.freight[0].t:0;
        public float ForkEnd => HasFreight?Data.freight[Data.freight.Length-1].t:0;
        public static float Wrap(float value) => value-(float)Math.Floor(value);
        public static float Delta(float a,float b)
        {
            float d=b-a;
            if(d>.5f) d-=1; else if(d<-.5f) d+=1;
            return d;
        }
        public bool InFreight(float t) => HasFreight && t>=ForkStart && t<=ForkEnd;
        public RoadSample Sample(float progress,bool freight=false)
        {
            float t=Wrap(progress);
            var path=freight && InFreight(t)?Data.freight:Data.main;
            int lo=0,hi=path.Length-1;
            while(hi-lo>1){int mid=(lo+hi)/2;if(path[mid].t<=t)lo=mid;else hi=mid;}
            var a=path[lo];var b=path[hi];float span=b.t-a.t;
            return Blend(a,b,span>0?(t-a.t)/span:0,path==Data.freight);
        }
        static RoadSample Blend(RoadPoint a,RoadPoint b,float k,bool branch)
        {
            float rx=a.rx+(b.rx-a.rx)*k, rz=a.rz+(b.rz-a.rz)*k;
            float inv=(float)(1/Math.Sqrt(rx*rx+rz*rz));
            return new RoadSample{x=a.x+(b.x-a.x)*k,y=a.y+(b.y-a.y)*k,z=a.z+(b.z-a.z)*k,
                rx=rx*inv,rz=rz*inv,bank=a.bank+(b.bank-a.bank)*k,w=a.w+(b.w-a.w)*k,t=a.t+(b.t-a.t)*k,freight=branch};
        }
        public RoadSample Project(float x,float z,bool preferred,ref int mainHint,ref int branchHint)
        {
            RoadSample best=ProjectLane(Data.main,x,z,false,ref mainHint);
            if(HasFreight && x>=minX-best.error-1 && x<=maxX+best.error+1 && z>=minZ-best.error-1 && z<=maxZ+best.error+1)
            {
                var branch=ProjectLane(Data.freight,x,z,true,ref branchHint);
                // Retain the chosen line while both surfaces overlap at a junction.
                if(branch.error+(preferred?-.75f: 0.75f)<best.error) best=branch;
            }
            return best;
        }
        static RoadSample ProjectLane(RoadPoint[] path,float x,float z,bool branch,ref int hint)
        {
            int count=path.Length-1,found=0;float kBest=0,sq=float.MaxValue;
            void Try(int i)
            {
                var a=path[i];var b=path[i+1];float dx=b.x-a.x,dz=b.z-a.z;
                float k=Math.Max(0,Math.Min(1,((x-a.x)*dx+(z-a.z)*dz)/Math.Max(.001f,dx*dx+dz*dz)));
                float ox=x-a.x-k*dx,oz=z-a.z-k*dz,d=ox*ox+oz*oz;
                if(d<sq){sq=d;found=i;kBest=k;}
            }
            if(hint>=0 && hint<count)
                for(int j=hint-4;j<=hint+4;j++){int i=j;if(!branch)i=(i%count+count)%count;if(i>=0&&i<count)Try(i);}
            if(sq>225 || hint<0)for(int i=0;i<count;i++)Try(i);
            var result=Blend(path[found],path[found+1],kBest,branch);hint=found;
            result.side=(x-result.x)*result.rx+(z-result.z)*result.rz;result.error=(float)Math.Sqrt(sq);
            return result;
        }
    }

    // Progress is earned through connected road travel. Both routes use the same sector coordinates.
    public sealed class RunProgress
    {
        public int Lap {get;private set;}
        public int Gate {get;private set;}
        public int FinishTick {get;private set;}=-1;
        public float Distance {get;private set;}
        public float SafeT {get;private set;}
        public bool SafeFreight {get;private set;}
        public bool Finished => FinishTick>=0;
        float previous;bool beforeStart;
        public void Start(float gridT)
        {
            previous=gridT;beforeStart=gridT>.90f;Distance=beforeStart?gridT-1:gridT;Lap=Gate=0;FinishTick=-1;SafeT=gridT;SafeFreight=false;
        }
        public bool Step(CoastalCourse course,RoadSample road,bool onRoad,bool grounded,float maxTravel,int tick,int laps)
        {
            if(Finished || !onRoad)return false;
            float delta=CoastalCourse.Delta(previous,road.t);
            float factor=road.freight && course.FreightLength>0?Math.Max(1,course.Data.length*(course.ForkEnd-course.ForkStart)/course.FreightLength):1;
            if(Math.Abs(delta)*course.Data.length>maxTravel*factor+1.2f)return false;
            float old=previous;previous=road.t;
            if(delta>0)
            {
                var gates=course.Data.gates;
                if(Gate<gates.Length && old<gates[Gate] && road.t>=gates[Gate])Gate++;
                if(old>.82f && road.t<.18f)beforeStart=false;
                if(old>.82f && road.t<.18f && Gate==gates.Length)
                {
                    Gate=0;Lap++;
                    if(laps>0 && Lap>=laps) FinishTick=tick;
                }
            }
            // Cap standings at the active validated sector even when the car backs across the line.
            float low=Gate==0?0:course.Data.gates[Gate-1], high=Gate<course.Data.gates.Length?course.Data.gates[Gate]:1;
            float fraction=road.t;
            if(Gate==0 && road.t>.9f)fraction=0;
            if(Gate==course.Data.gates.Length && road.t<.1f)fraction=1;
            Distance=Finished?Lap:Lap+Math.Max(low,Math.Min(high,fraction));
            if(beforeStart && Gate==0 && road.t>.90f)
            {
                Distance=road.t-1;
                if(grounded && delta>=0 && Math.Abs(road.side)<road.w-.75f){SafeT=road.t;SafeFreight=false;}
            }
            if(grounded && Math.Abs(road.side)<road.w-.75f && delta>=0 && road.t>=low && road.t<=high)
            {SafeT=road.t;SafeFreight=road.freight;}
            return true;
        }
        public void RememberCruiseRoad(RoadSample road,bool grounded)
        {
            if(!grounded || road.error>road.w-.75f)return;
            previous=SafeT=road.t;SafeFreight=road.freight;
        }
        public void Recover() {previous=SafeT;}
        public static bool Ahead(RunProgress a,RunProgress b)
        {
            if(a.Finished && b.Finished)return a.FinishTick<b.FinishTick;
            if(a.Finished!=b.Finished)return a.Finished;
            return a.Distance>b.Distance+.0001f;
        }
    }
}
