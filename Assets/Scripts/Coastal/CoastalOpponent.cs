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
            float speed=Mathf.Max(0,car.Speed),look=Mathf.Clamp(8+speed*.49f,9,27);
            float ratio=course.InFreight(road.t) && shortLine?course.Data.length*(course.ForkEnd-course.ForkStart)/course.FreightLength:1;
            float t=road.t+look*ratio/course.Data.length;
            var target=course.Sample(t,shortLine);var next=course.Sample(t+17*ratio/course.Data.length,shortLine);
            float home=id%2==0?-2.25f:2.25f;
            if(TakeRamp && road.t>.674f && road.t<.82f)home=course.Data.halfWidth*.53f;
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
            lane=Mathf.MoveTowards(lane,Mathf.Clamp(wish,-target.w+1.8f,target.w-1.8f),2.7f*dt);
            var aim=car.transform.InverseTransformPoint(CoastalStage.Position(target,lane));
            float turn=Mathf.Clamp(Mathf.Atan2(aim.x,aim.z)*1.95f,-1,1);
            float bend=Vector2.Angle(new Vector2(road.ForwardX,road.ForwardZ),new Vector2(next.ForwardX,next.ForwardZ));
            float limit=Mathf.Clamp(31+id*1.5f-bend*.42f,10,37);
            if(boxed)limit=Mathf.Min(limit,Mathf.Max(7,speed-4));
            float throttle=speed>limit+1?-1:speed<limit?1:.2f;
            car.Drive(throttle,turn,bend<8 && !boxed && speed>21 && car.Boost>.70f,dt);
        }
    }
}
