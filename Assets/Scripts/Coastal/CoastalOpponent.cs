using UnityEngine;

namespace SpeedEmpire.Coastal
{
    // Drivers aim at physical points and share the same tyres, springs and timing gates as the player.
    public sealed class CoastalOpponent
    {
        readonly int id;
        float lane,decision;
        public bool? PreferredFreight;
        public bool TakeRamp;
        public CoastalOpponent(int index){id=index;lane=index%2==0?-2.25f:2.25f;}
        public void Step(CoastalCourse course,CoastalMotor[] field,CoastalMotor car,float dt)
        {
            var road=car.Road;
            bool shortLine=course.HasFreight && (PreferredFreight ?? ((id+car.Progress.Lap)%3!=0));
            float speed=Mathf.Max(0,car.Speed);
            float home=id%2==0?-2.25f:2.25f;
            var launch=course.Data.launch;var landing=course.Data.landing;
            if(TakeRamp && launch!=null && launch.Length>1 && road.t>launch[0].t-.055f && road.t<landing[landing.Length-1].t)
            {
                float arrival=road.t+Mathf.Clamp(8+speed*.49f,9,27)/course.Data.length;
                float along=Mathf.InverseLerp(launch[0].t,launch[launch.Length-1].t,arrival);
                var ramp=launch[Mathf.RoundToInt(along*(launch.Length-1))];var centre=course.Sample(ramp.t);
                home=(ramp.x-centre.x)*centre.rx+(ramp.z-centre.z)*centre.rz;
            }
            float wish=home;bool boxed=false;
            decision-=dt;
            if(decision>0)wish=lane;
            for(int i=0;i<field.Length;i++)
            {
                var other=field[i];if(other==null || other==car)continue;
                var local=car.transform.InverseTransformPoint(other.Body.position);
                if(local.z<1 || local.z>8+speed*.37f || Mathf.Abs(local.x)>2.2f)continue;
                float passing=other.Road.side>=0?-2.7f:2.7f;
                bool occupied=false;
                foreach(var neighbor in field)
                {
                    if(neighbor==null || neighbor==car || neighbor==other)continue;
                    var p=car.transform.InverseTransformPoint(neighbor.Body.position);
                    if(p.z>-5 && p.z<11 && Mathf.Abs(neighbor.Road.side-passing)<2.0f)occupied=true;
                }
                if(occupied)boxed=true;else{wish=passing;decision=1.1f;}break;
            }
            lane=Mathf.MoveTowards(lane,wish,2.7f*dt);
            var pos=car.Body.position;var forward=car.transform.forward;
            var guide=CoastalDrivingLine.Aim(course,road,pos.x,pos.z,forward.x,forward.z,speed,lane,shortLine,id);
            float turn=guide.Turn,limit=guide.Limit,bend=guide.Bend;
            if(boxed)limit=Mathf.Min(limit,Mathf.Max(7,speed-4));
            float throttle=speed>limit+1?-1:speed<limit?1: 0.2f;
            car.Drive(throttle,turn,bend<8 && !boxed && speed>21 && car.Boost>.70f,dt);
        }
    }
}
