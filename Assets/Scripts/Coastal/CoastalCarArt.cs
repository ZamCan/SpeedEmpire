using System.Collections.Generic;
using UnityEngine;

namespace SpeedEmpire.Coastal
{
    public sealed class CoastalCarArt : MonoBehaviour
    {
        static readonly Color[] Paint = {
            new Color32(181,76,53,255),new Color32(67,108,124,255),new Color32(216,197,157,255),
            new Color32(76,101,81,255),new Color32(154,156,165,255)
        };
        static readonly string[] Packages={null,"NightfallTouring","VortexAero","AfterburnTrack","PhantomTail"};
        readonly Transform[] knuckles=new Transform[4], wheels=new Transform[4];
        readonly List<Renderer> bodies=new List<Renderer>();
        readonly List<int> lampSlots=new List<int>();
        readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
        Transform chassis;
        float angle;
        bool brakes;
        static Transform Child(string name,Transform parent)
        {
            var node=new GameObject(name).transform;node.SetParent(parent,false);return node;
        }
        public static CoastalCarArt Create(Transform parent,int carId,int livery)
        {
            var a=Child("Touring coupe",parent).gameObject.AddComponent<CoastalCarArt>();
            a.chassis=Child("Sprung body",a.transform);
            var near=new List<Renderer>();var far=new List<Renderer>();
            for(int lod=0;lod<2;lod++)
            {
                var list=lod==0?near:far;
                var body=CoastalStage.Model(lod==0?"Coupe":"CoupeFar",a.chassis).GetComponent<Renderer>();
                list.Add(body);a.bodies.Add(body);int tail=-1;
                if(carId>0 && carId<Packages.Length)list.Add(CoastalStage.Model(Packages[carId],a.chassis).GetComponent<Renderer>());
                var materials=body.sharedMaterials;
                for(int j=0;j<materials.Length;j++)
                {
                    if(materials[j].name=="TailLens")tail=j;
                    if(materials[j].name!="CarPaint")continue;
                    a.block.Clear();a.block.SetColor("_Color",Paint[Mathf.Abs(carId+livery)%Paint.Length]);body.SetPropertyBlock(a.block,j);
                }
                a.lampSlots.Add(tail);
                for(int i=0;i<4;i++)
                {
                    bool right=i%2==1;
                    if(lod==0)
                    {
                        var pivot=a.knuckles[i]=Child("Steering pivot",a.transform);
                        pivot.localPosition=new Vector3(right? 0.975f:-.975f,.384f,i<2?1.486f:-1.31f);
                        a.wheels[i]=Child("Axle",pivot);
                    }
                    var wheel=CoastalStage.Model(lod==0?"Wheel":"WheelFar",a.wheels[i]);
                    if(!right)wheel.transform.localRotation=Quaternion.Euler(0,180,0);
                    list.Add(wheel.GetComponent<Renderer>());
                }
            }
            var group=a.gameObject.AddComponent<LODGroup>();
            group.SetLODs(new[]{new LOD(.073f,near.ToArray()),new LOD(.003f,far.ToArray())});group.RecalculateBounds();
            return a;
        }
        public void Animate(float speed,float steer,float roll,bool braking,float dt)
        {
            angle=(angle+speed*dt*149.2f)%360f;
            for(int i=0;i<4;i++)
            {
                wheels[i].localRotation=Quaternion.Euler(angle,0,0);
                if(i<2)knuckles[i].localRotation=Quaternion.Euler(0,steer*25,0);
            }
            chassis.localRotation=Quaternion.Slerp(chassis.localRotation,Quaternion.Euler(braking?1.25f:0,0,roll),1-Mathf.Exp(-8*dt));
            if(brakes==braking)return;
            brakes=braking;
            for(int i=0;i<bodies.Count;i++)if(lampSlots[i]>=0)
            {
                block.Clear();block.SetColor("_EmissionColor",new Color(1,.025f,.008f)*(braking?2.6f: 0.56f));bodies[i].SetPropertyBlock(block,lampSlots[i]);
            }
        }
    }
}
