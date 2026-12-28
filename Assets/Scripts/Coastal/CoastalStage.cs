using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SpeedEmpire.Coastal
{
    [ExecuteAlways]
    public sealed class CoastalStage : MonoBehaviour
    {
        public const int Pavement=8, Terrain=9, Obstacle=10;
        public const int GroundMask=(1<<Pavement)|(1<<Terrain);
        public static readonly string[] Keys={"HarborShift","NeonLoop","SunsetRidge","PineValley"};
        [SerializeField] string previewCourse="HarborShift";
        public CoastalCourse Course {get;private set;}
        public Transform Root {get;private set;}
        public bool IsPreview {get;private set;}
        public Light Sun {get;private set;}
        public Transform Ferry {get;private set;}
        public Transform Spreader {get;private set;}
        Material sky,water;
        readonly Renderer[] signals=new Renderer[3];
        readonly MaterialPropertyBlock signalColor=new MaterialPropertyBlock();
        int lastSignal=-99;
        float harborClock;
        readonly List<CoastalWalker> walkers=new List<CoastalWalker>();
        static readonly Color Sunlight=new Color(1f,.85f,.69f);

        void OnEnable()
        {
#if UNITY_EDITOR
            if(!Application.isPlaying)EditorApplication.delayCall+=Preview;
#endif
        }
#if UNITY_EDITOR
        void Preview()
        {
            if(this==null || !isActiveAndEnabled || EditorApplication.isPlayingOrWillChangePlaymode || !gameObject.scene.IsValid())return;
            if(Root==null)Build(previewCourse,true);
        }
#endif
        void OnDisable()
        {
#if UNITY_EDITOR
            EditorApplication.delayCall-=Preview;
#endif
            Clear();
        }
        static void Release(UnityEngine.Object asset)
        {
            if(asset==null)return;
            if(Application.isPlaying)Destroy(asset);else DestroyImmediate(asset);
        }
        void Clear()
        {
            for(int i=transform.childCount-1;i>=0;i--)
            {
                var child=transform.GetChild(i);
                if(child==Root || child.name.EndsWith(" • world",StringComparison.Ordinal))
                {child.gameObject.SetActive(false);child.name="Retired stage";Release(child.gameObject);}
            }
            if(RenderSettings.skybox==sky)RenderSettings.skybox=null;
            Release(sky);Release(water);walkers.Clear();Root=null;Ferry=null;Spreader=null;
        }
        public void Build(string key,bool editorPreview=false)
        {
            Clear();IsPreview=editorPreview;
            var source=Resources.Load<TextAsset>("Coastal/Courses/"+key);
            if(source==null)throw new InvalidOperationException("Missing course "+key);
            Course=new CoastalCourse(JsonUtility.FromJson<CourseData>(source.text));
            Root=new GameObject(Course.Data.title+" • world").transform;
            Root.SetParent(transform,false);
            if(editorPreview) Root.gameObject.hideFlags=HideFlags.DontSaveInEditor|HideFlags.DontSaveInBuild;
            CreateLight();
            bool port=Course.Data.theme=="port" || Course.Data.theme=="city";
            if(port)Box("Quayside land",new Vector3(-271,-.68f,0),new Vector3(858,.8f,1400),Course.Data.ground,true,Terrain);
            else Box("Terrain",new Vector3(0,-.68f,0),new Vector3(1400,.8f,1400),Course.Data.ground,true,Terrain);
            if(!port)
            {
                var landscape=Model(key+"Landscape",Root);landscape.layer=Terrain;
                landscape.AddComponent<MeshCollider>().sharedMesh=landscape.GetComponent<MeshFilter>().sharedMesh;
            }
            CreateSurface(key+"Road",true);CreateSurface(key+"RoadPaint",false);
            if(Course.HasFreight)
            {
                CreateSurface(key+"Freight",true);CreateSurface(key+"FreightPaint",false);
                CreateSurface(key+"Launch",true);CreateSurface(key+"Landing",true);
            }
            if(port)
            {
                CreateSurface(key+"Aprons",false);CreateSurface(key+"ApronPaint",false);
                var basin=Box("Ferry water",new Vector3(391,-.20f,0),new Vector3(466,.15f,1100),"Water",false);
                var shader=Resources.Load<Shader>("Coastal/Water");
                if(shader!=null){water=new Material(shader);basin.GetComponent<Renderer>().sharedMaterial=water;}
                Box("Quay coping",new Vector3(157,-.03f,15),new Vector3(2,.9f,485),"Concrete",true);
                Ferry=Model("PassengerFerry",Root).transform;
            }
            foreach(var p in Course.Data.props)
            {
                var prop=Model(p.model,Root);
                prop.transform.SetPositionAndRotation(new Vector3(p.x,p.y,p.z),Quaternion.Euler(0,p.yaw,0));
                prop.transform.localScale=Vector3.one*p.scale;
                AddPropColliders(prop,p.model);
                if(p.model=="Passenger" && walkers.Count<4 && !editorPreview)
                    walkers.Add(CoastalWalker.Attach(prop,walkers.Count));
                if(p.model=="Spreader")Spreader=prop.transform;
            }
            foreach(var sign in Course.Data.signs)CreateSign(sign);
            PaintFinish();
            harborClock=0;AnimateHarbor(0,0);
            if(editorPreview)
            {
                var car=CoastalCarArt.Create(Root,0,0);
                var grid=Course.Sample(.037f);
                car.transform.SetPositionAndRotation(Position(grid,0,.035f),Facing(grid));
                var previewCamera=new GameObject("Harbor preview camera");previewCamera.transform.SetParent(Root,false);
                var camera=previewCamera.AddComponent<Camera>();camera.fieldOfView=44;camera.farClipPlane=960;
                var eye=car.transform.TransformPoint(new Vector3(4.8f,1.84f,5.7f));
                previewCamera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(car.transform.position+Vector3.up*.69f-eye));
                foreach(var item in Root.GetComponentsInChildren<Transform>(true))item.gameObject.hideFlags=HideFlags.DontSaveInEditor|HideFlags.DontSaveInBuild;
            }
        }
        void CreateLight()
        {
            var go=new GameObject("Morning sun");go.transform.SetParent(Root,false);
            Sun=go.AddComponent<Light>();Sun.type=LightType.Directional;Sun.color=Sunlight;Sun.intensity=1.33f;
            Sun.shadows=LightShadows.Soft;Sun.shadowStrength=.68f;Sun.shadowBias=.08f;
            go.transform.rotation=Quaternion.Euler(27f,-48f,0);
            RenderSettings.sun=Sun;RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.64f,.75f,.83f);RenderSettings.ambientEquatorColor=new Color(.61f,.63f,.60f);
            RenderSettings.ambientGroundColor=new Color(.34f,.30f,.25f);
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogColor=new Color(.73f,.77f,.75f);RenderSettings.fogDensity=.00155f;
            var shader=Resources.Load<Shader>("Coastal/MorningSky");
            if(shader!=null)
            {
                sky=new Material(shader);RenderSettings.skybox=sky;
                if(Course.Data.theme=="city")
                {
                    Sun.transform.rotation=Quaternion.Euler(13,-87,0);Sun.color=new Color(1,.67f,.48f);Sun.intensity=.82f;
                    RenderSettings.ambientSkyColor=new Color(.42f,.52f,.70f);RenderSettings.fogColor=new Color(.55f,.56f,.64f);
                    sky.SetColor("_Horizon",new Color(.72f,.59f,.62f));sky.SetColor("_Zenith",new Color(.17f,.28f,.52f));
                }
                else if(Course.Data.theme=="ridge")
                {
                    Sun.transform.rotation=Quaternion.Euler(19,92,0);Sun.color=new Color(1,.74f,.48f);
                    RenderSettings.fogColor=new Color(.82f,.66f,.51f);
                    sky.SetColor("_Horizon",new Color(.91f,.72f,.56f));sky.SetColor("_Zenith",new Color(.29f,.48f,.68f));
                }
                else if(Course.Data.theme=="valley")
                {
                    Sun.transform.rotation=Quaternion.Euler(38,32,0);Sun.color=new Color(.98f,.96f,.84f);
                    RenderSettings.fogColor=new Color(.66f,.76f,.74f);RenderSettings.fogDensity=.0028f;
                    sky.SetColor("_Horizon",new Color(.75f,.83f,.80f));sky.SetColor("_Zenith",new Color(.35f,.56f,.70f));
                }
                sky.SetVector("_SunDir",-Sun.transform.forward);
            }
        }
        void CreateSurface(string name,bool collide)
        {
            var o=Model(name,Root);
            if(collide){o.layer=Pavement;o.AddComponent<MeshCollider>().sharedMesh=o.GetComponent<MeshFilter>().sharedMesh;}
            o.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        }
        public static Material Palette(string key)=>Resources.Load<Material>("Coastal/Materials/"+key);
        public static GameObject Model(string key,Transform parent)
        {
            var asset=Resources.Load<GameObject>("Coastal/Models/"+key);
            if(asset==null)throw new InvalidOperationException("Missing model "+key);
            var copy=Instantiate(asset,parent,false);copy.name=key;return copy;
        }
        GameObject Box(string label,Vector3 pos,Vector3 size,string mat,bool solid,int layer=Obstacle)
        {
            var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=label;o.transform.SetParent(Root,false);
            o.transform.position=pos;o.transform.localScale=size;o.layer=layer;o.GetComponent<Renderer>().sharedMaterial=Palette(mat);
            if(!solid){var c=o.GetComponent<Collider>();c.enabled=false;Release(c);}
            return o;
        }
        static void Bound(GameObject o,Vector3 center,Vector3 size)
        {
            var c=o.AddComponent<BoxCollider>();c.center=center;c.size=size;o.layer=Obstacle;
        }
        static void AddPropColliders(GameObject o,string key)
        {
            if(key.StartsWith("Container",StringComparison.Ordinal))Bound(o,new Vector3(0,1.29f,0),new Vector3(2.43f,2.58f,6.08f));
            else if(key=="TransitShed")Bound(o,new Vector3(0,4,0),new Vector3(26,8,14));
            else if(key=="TicketHall")Bound(o,new Vector3(0,1.9f,.64f),new Vector3(12.4f,3.7f,3.46f));
            else if(key=="PortOffice")Bound(o,new Vector3(0,6,0),new Vector3(13,12,9));
            else if(key=="GantryCrane")
            {
                for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
                    Bound(o,new Vector3(x*7.7f,4,z*6.8f),new Vector3(1.5f,8,2.3f));
            }
            else if(key=="Pine"||key=="CoconutPalm"||key=="QuayLamp")Bound(o,new Vector3(0,2,0),new Vector3(.44f,4,.44f));
        }
        void CreateSign(Placement p)
        {
            var rot=Quaternion.Euler(0,p.yaw,0);var center=new Vector3(p.x,p.y,p.z);
            foreach(int side in new[]{-1,1})Box("Sign post",center+rot*new Vector3(side*2.65f,1.7f,0),new Vector3(.14f,3.4f,.15f),"Galvanized",false).transform.rotation=rot;
            var panel=Box(p.text,center+Vector3.up*3.7f,new Vector3(6.2f,1.15f,.14f),"Marine",false);panel.transform.rotation=rot;
            var o=new GameObject("Route lettering");o.transform.SetParent(Root,false);o.transform.SetPositionAndRotation(center+rot*new Vector3(0,3.7f,-.14f),rot);
            var label=o.AddComponent<TextMesh>();label.text=p.text;label.fontSize=64;label.characterSize=.072f;label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;label.color=Color.white;
            var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.font=font;o.GetComponent<MeshRenderer>().sharedMaterial=font.material;
        }
        void PaintFinish()
        {
            var s=Course.Sample(0);var rot=Facing(s);float col=2*s.w/12;
            var arch=Model("TimingGantry",Root);arch.transform.SetPositionAndRotation(Position(s),rot);
            arch.transform.localScale=new Vector3(s.w/7.5f,1,1);
            foreach(float side in new[]{-1f,1f})Bound(arch,new Vector3(side*8.65f,2.8f,0),new Vector3(.42f,5.6f,.85f));
            for(int i=0;i<signals.Length;i++)
            {
                var lamp=Model("StartLamp",arch.transform);lamp.transform.localPosition=new Vector3((i-1)*.84f,5.31f,-.43f);
                signals[i]=lamp.GetComponent<Renderer>();
            }
            lastSignal=-99;SetStartLights(-1);
            for(int i=0;i<12;i++)for(int row=0;row<2;row++)
            {
                float lateral=-s.w+(i+.5f)*col;
                var p=Position(s,lateral,.045f)+rot*Vector3.forward*((row-.5f)*.7f);
                Box("Timing stripe",p,new Vector3(col,.025f,.7f),(i+row)%2==0?"Bone":"Ink",false).transform.rotation=rot;
            }
        }
        public void SetStartLights(int count)
        {
            if(lastSignal==count)return;lastSignal=count;
            for(int i=0;i<signals.Length;i++)
            {
                if(signals[i]==null)continue;
                Color c=count==0?new Color(.22f,.92f,.51f):count>0 && i<=3-count?new Color(1f,.46f,.13f):new Color(.13f,.15f,.15f);
                signalColor.SetColor("_Color",c);signalColor.SetColor("_EmissionColor",count==0 || (count>0 && i<=3-count)?c*1.7f:Color.black);
                signals[i].SetPropertyBlock(signalColor);
            }
        }
        public void AnimateHarbor(float dt,float playerT)
        {
            harborClock+=dt;
            foreach(var person in walkers)person.Move(harborClock);
            if(Ferry!=null){float ang=.45f+harborClock*.046f;Ferry.SetPositionAndRotation(new Vector3(185+13*Mathf.Cos(ang),-.28f,49+57*Mathf.Sin(ang)),Quaternion.LookRotation(new Vector3(-13*Mathf.Sin(ang),0,57*Mathf.Cos(ang))));}
            if(Spreader!=null)
            {
                float approaching=1-Mathf.Clamp01(Mathf.Abs(playerT-(Course.ForkStart+.048f))/.115f);
                var p=Spreader.position;p.y=Mathf.MoveTowards(p.y,6.3f+7.8f*Mathf.SmoothStep(0,1,approaching),dt*3.7f);Spreader.position=p;
            }
        }
        public bool InBasin(Vector3 p)=>(Course.Data.theme=="port" || Course.Data.theme=="city")
            && p.x>159.25f && p.y<.65f && Mathf.Abs(p.z)<550;
        public static Vector3 Position(RoadSample s,float lane=0,float lift=0)=>new Vector3(s.x+s.rx*lane,s.y+s.bank*lane+lift,s.z+s.rz*lane);
        public static Quaternion Facing(RoadSample s)=>Quaternion.LookRotation(new Vector3(s.ForwardX,0,s.ForwardZ));
    }
}
