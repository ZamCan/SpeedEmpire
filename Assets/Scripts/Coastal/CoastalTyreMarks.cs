using UnityEngine;
using UnityEngine.Rendering;

namespace SpeedEmpire.Coastal
{
    public sealed class CoastalTyreMarks : MonoBehaviour
    {
        readonly TrailRenderer[] rubber=new TrailRenderer[2],jets=new TrailRenderer[2];
        Material material;
        public void Initialize()
        {
            material=new Material(Resources.Load<Shader>("Coastal/TyreTrail"));
            for(int i=0;i<2;i++)
            {
                rubber[i]=Make("Tyre mark",.195f,2.8f,new Color(.073f,.071f,.069f,.53f),true);
                jets[i]=Make("Boost plume",.145f,.102f,new Color(.92f,.58f,.19f,.74f),false);
                jets[i].transform.localPosition=new Vector3(i==0?-.64f: 0.64f,.36f,-1.89f);
            }
        }
        TrailRenderer Make(string label,float width,float seconds,Color tint,bool flat)
        {
            var o=new GameObject(label);o.transform.SetParent(transform,false);
            var line=o.AddComponent<TrailRenderer>();line.sharedMaterial=material;line.time=seconds;
            line.startWidth=width;line.endWidth=flat?width*.94f:0;line.startColor=tint;
            line.endColor=new Color(tint.r,tint.g,tint.b,0);line.minVertexDistance=flat? 0.22f: 0.08f;
            line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;line.emitting=false;
            if(flat)line.alignment=LineAlignment.TransformZ;
            return line;
        }
        public void Contact(int side,RaycastHit hit,bool slide)
        {
            var line=rubber[side];line.transform.SetPositionAndRotation(hit.point+hit.normal*.027f,Quaternion.LookRotation(hit.normal,transform.forward));
            line.emitting=slide;
        }
        public void NoContact(int side)=>rubber[side].emitting=false;
        public void Boost(bool active){foreach(var trail in jets)trail.emitting=active;}
        public void ResetTraces()
        {
            foreach(var line in rubber){line.emitting=false;line.Clear();}
            foreach(var line in jets){line.emitting=false;line.Clear();}
        }
        void OnDestroy(){if(material!=null)Destroy(material);}
    }
}
