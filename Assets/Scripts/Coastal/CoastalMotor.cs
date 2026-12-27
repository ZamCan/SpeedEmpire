using UnityEngine;

namespace SpeedEmpire.Coastal
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class CoastalMotor : MonoBehaviour
    {
        public Rigidbody Body {get;private set;}
        public readonly RunProgress Progress=new RunProgress();
        public RoadSample Road {get;private set;}
        public float Speed => Vector3.Dot(Body.velocity,transform.forward);
        public float Boost {get;private set;}=.56f;
        public float Steer {get;private set;}
        public float Air {get;private set;}
        public float LastLanding {get;private set;}
        public float LastHit {get;private set;}
        public bool Grounded {get;private set;}
        public bool Drifting {get;private set;}
        public bool Boosting {get;private set;}
        public bool Braking {get;private set;}
        public int Index;
        CoastalCarArt art;
        CoastalTyreMarks marks;
        int mainHint=-1,branchHint=-1;
        float top,thrust,slideTime,offRoad,stall,hitClock,boostLock;
        bool previousBrake;
        static readonly Vector3[] Springs={new Vector3(-.82f,.6f,1.40f),new Vector3(.82f,.6f,1.40f),new Vector3(-.82f,.6f,-1.28f),new Vector3(.82f,.6f,-1.28f)};
        public static CoastalMotor Create(Transform parent,int car,int level,int index)
        {
            var node=new GameObject(index==0?"Player":"Rival "+index);node.transform.SetParent(parent,false);
            var m=node.AddComponent<CoastalMotor>();m.Index=index;m.Body=node.GetComponent<Rigidbody>();
            m.Body.mass=1200;m.Body.centerOfMass=new Vector3(0,.22f,.04f);
            m.Body.interpolation=RigidbodyInterpolation.Interpolate;m.Body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            m.Body.angularDrag=1.9f;m.Body.maxAngularVelocity=4;m.Body.isKinematic=true;
            var c=node.AddComponent<BoxCollider>();c.center=new Vector3(0,.61f,.07f);c.size=new Vector3(1.94f,.60f,4.13f);
            m.art=CoastalCarArt.Create(node.transform,car,0);
            if(index==0){m.marks=node.AddComponent<CoastalTyreMarks>();m.marks.Initialize();}
            m.top=CoastalHandling.TopSpeed(car,level);m.thrust=CoastalHandling.Thrust(car,level);
            return m;
        }
        public void SetStationary(bool stationary)
        {
            if(stationary)
            {
                if(!Body.isKinematic){Body.velocity=Vector3.zero;Body.angularVelocity=Vector3.zero;}
                Body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;Body.isKinematic=true;
            }
            else
            {
                Body.isKinematic=false;Body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            }
        }
        public void Place(CoastalCourse course,float t,float lane,bool branch)
        {
            var s=course.Sample(t,branch);
            if(!Body.isKinematic){Body.velocity=Vector3.zero;Body.angularVelocity=Vector3.zero;}
            var p=CoastalStage.Position(s,lane,.055f);var rot=CoastalStage.Facing(s);
            Body.position=p;Body.rotation=rot;transform.SetPositionAndRotation(p,rot);
            mainHint=branchHint=-1;Road=s;Steer=offRoad=stall=slideTime=Air=0;previousBrake=Drifting=Boosting=Braking=false;
            Grounded=true;marks?.ResetTraces();
        }
        public void Locate(CoastalCourse course)
        {
            var p=Body.position;Road=course.Project(p.x,p.z,Road.freight,ref mainHint,ref branchHint);
        }
        public void Drive(float throttle,float turn,bool boost,float dt)
        {
            Vector3 up=transform.up,normal=Vector3.zero;int contacts=0;
            for(int wheel=0;wheel<Springs.Length;wheel++)
            {
                Vector3 anchor=transform.TransformPoint(Springs[wheel]);
                if(!Physics.Raycast(anchor,-up,out var hit,.78f,CoastalStage.GroundMask,QueryTriggerInteraction.Ignore))
                {if(wheel>=2)marks?.NoContact(wheel-2);continue;}
                if(wheel>=2)marks?.Contact(wheel-2,hit,Drifting && Mathf.Abs(Speed)>8);
                contacts++;normal+=hit.normal;
                float velocity=Vector3.Dot(Body.GetPointVelocity(anchor),hit.normal);
                float lift=Mathf.Clamp(9.81f+91f*(.60f-hit.distance)-10.5f*velocity,0,62);
                Body.AddForceAtPosition(hit.normal*(lift*Body.mass*.25f),anchor);
            }
            Grounded=contacts>=2;
            if(Grounded && Air>.13f){LastLanding=Time.time;}
            Air=Grounded?0:Air+dt;
            normal=contacts>0?normal.normalized:Vector3.up;
            var forward=Vector3.ProjectOnPlane(transform.forward,normal).normalized;
            var side=Vector3.Cross(normal,forward);float speed=Vector3.Dot(Body.velocity,forward),lat=Vector3.Dot(Body.velocity,side);
            Steer=Mathf.MoveTowards(Steer,Mathf.Clamp(turn,-1,1),dt*(Mathf.Abs(turn)<.05f?4.8f:3.5f));
            bool brake=throttle<-.15f;
            if(Grounded && brake && !previousBrake && speed>11 && Mathf.Abs(turn)>.27f){Drifting=true;slideTime=0;}
            if(Drifting)
            {
                slideTime+=dt;
                if(speed<7 || !Grounded || (slideTime>.22f && Mathf.Abs(turn)<.19f))
                {
                    if(Grounded && speed>=7 && slideTime>.36f)Boost=Mathf.Min(1,Boost+Mathf.Min(.30f,slideTime*.10f));
                    Drifting=false;
                }
            }
            previousBrake=brake;Braking=brake;
            if(Boost<.01f)boostLock=.4f;
            boostLock=Mathf.Max(0,boostLock-dt);
            Boosting=boost && !brake && Boost>.005f && boostLock<=0 && speed>3;
            Boost=Mathf.Clamp01(Boost+(Boosting?-.235f:(Grounded && !boost? 0.033f:0))*dt);
            if(Grounded)
            {
                float terrain=Road.error>Road.w+1? 0.52f:1f;
                float power=CoastalHandling.Acceleration(speed,throttle,terrain,Drifting,Boosting,top,thrust);
                Body.AddForce(forward*power-side*Mathf.Clamp(lat*(Drifting?2.05f:6.8f),-22,22),ForceMode.Acceleration);
                float yaw=CoastalHandling.YawRate(Steer,speed,top,Drifting);
                Body.AddTorque(normal*((yaw-Vector3.Dot(Body.angularVelocity,normal))*11.5f),ForceMode.Acceleration);
                Body.AddTorque(Vector3.Cross(up,normal)*17f,ForceMode.Acceleration);
            }
            marks?.Boost(Boosting);
            art.Animate(speed,Steer,Steer*Mathf.Min(3.8f,Mathf.Abs(speed)*.15f),brake,dt);
        }
        public bool NeedsRecovery(float dt,bool rival,bool cruise,bool basin)
        {
            offRoad=(!cruise && Road.error>Road.w+8) || Vector3.Dot(transform.up,Vector3.up)<.28f?offRoad+dt:0;
            stall=rival && Mathf.Abs(Speed)<1.5f?stall+dt:0;
            return basin || offRoad>2.2f || stall>3.8f || Body.position.y< -2f;
        }
        public void Recover(CoastalCourse course)
        {
            float lane=Index==0?0:(Index%2==0?-1.9f:1.9f);
            Place(course,Progress.SafeT,lane,Progress.SafeFreight);Progress.Recover();
            Body.velocity=transform.forward*(Index==0?4:7);
        }
        void OnCollisionEnter(Collision collision)
        {
            if(collision.relativeVelocity.sqrMagnitude>15 && Time.time-hitClock>.20f)
            {LastHit=hitClock=Time.time;}
        }
    }
}
