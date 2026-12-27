using UnityEngine;

namespace SpeedEmpire.Coastal
{
    // Four passengers walk short paths on the ticket apron, outside the racing corridor.
    public sealed class CoastalWalker
    {
        readonly Transform root,torso;
        readonly Transform[] legs=new Transform[2],arms=new Transform[2];
        readonly Vector3 origin,direction;
        readonly float phase;
        CoastalWalker(GameObject marker,int index)
        {
            root=marker.transform;origin=root.position;direction=root.forward;phase=index*1.71f;
            marker.GetComponent<Renderer>().enabled=false;
            torso=CoastalStage.Model("WalkerTorso",root).transform;
            for(int i=0;i<2;i++)
            {
                float sign=i==0?-1:1;
                legs[i]=CoastalStage.Model("WalkerLeg",root).transform;legs[i].localPosition=new Vector3(sign*.10f,.86f,0);
                arms[i]=CoastalStage.Model("WalkerArm",root).transform;arms[i].localPosition=new Vector3(sign*.21f,1.34f,0);
            }
        }
        public static CoastalWalker Attach(GameObject marker,int index)=>new CoastalWalker(marker,index);
        public void Move(float clock)
        {
            float t=clock*.72f+phase, travel=Mathf.Sin(t);
            root.position=origin+direction*(travel*1.42f);
            float yaw=Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg+90*(1-Mathf.Clamp(Mathf.Cos(t)*4,-1,1));
            root.rotation=Quaternion.Euler(0,yaw,0);
            float angle=Mathf.Sin((clock+phase)*6.3f)*22f*Mathf.Abs(Mathf.Cos(t));
            torso.localPosition=Vector3.up*(Mathf.Abs(angle)/22*.022f);
            for(int i=0;i<2;i++)
            {
                float swing=i==0?angle:-angle;legs[i].localRotation=Quaternion.Euler(swing,0,0);
                arms[i].localRotation=Quaternion.Euler(-swing*.90f,0,i==0?-7:7);
            }
        }
    }
}
