using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SpeedEmpire.Coastal
{
    [RequireComponent(typeof(CoastalStage))]
    public sealed class CoastalRaceGame : MonoBehaviour
    {
        public static readonly string[] Cars={"Thunder","Nightfall","Vortex","Afterburn","Phantom"};
        public PlayerManager Profile {get;private set;}
        public CoastalStage Stage {get;private set;}
        public enum ScreenMode { Home,Garage,Settings,Credits,Grid,Driving,Paused,Result }
        public ScreenMode Mode {get;private set;}
        public bool Practice {get;private set;}
        public bool Parked {get;private set;}
        float orbit,hudClock;
        Vector2 dragAt;bool dragging;
        public bool Auto {get;private set;}
        public bool Left {get;private set;}
        public bool Steady {get;private set;}
        public bool Low {get;private set;}
        public int EffectsPercent {get;private set;}
        public int MusicPercent {get;private set;}
        public string CourseSummary=>Mathf.RoundToInt(Stage.Course.Data.length)+" m    /    "+Stage.Course.Data.laps+" laps";
        public CoastalMotor Player=>field==null?null:field[0];
        public int Place {get;private set;}=1;
        public float Elapsed {get;private set;}
        public Camera RaceCamera {get;private set;}
#if UNITY_EDITOR
        public CoastalOpponent VerificationDriver {get;set;}
#endif
        InputHandler input;CoastalInterface ui;CoastalAudio sound;
        ScreenMode pausedFrom;CoastalCarArt display;
        CoastalMotor[] field;CoastalOpponent[] ai;
        Rigidbody[] traffic;float[] trafficT;
        Transform actors;int route,garageCar,tick,lastGate,lastLap;
        float gridTime,cueTime,splitAt,menuTime,lastProgressCheck,standstillClock;
        string cue="";Vector3 cameraVelocity;
        float[] rejected;
        void Awake()
        {
            Time.timeScale=1;Time.fixedDeltaTime=.02f;
            Screen.autorotateToPortrait=Screen.autorotateToPortraitUpsideDown=false;
            Screen.autorotateToLandscapeLeft=Screen.autorotateToLandscapeRight=true;
            Screen.orientation=ScreenOrientation.AutoRotation;
            Profile=gameObject.AddComponent<PlayerManager>();Profile.Initialize();
            gameObject.AddComponent<IdleSystem>().Initialize(Profile);
            Stage=GetComponent<CoastalStage>();
            Auto=Pref("Auto",false);Left=Pref("Left",false);Steady=Pref("Steady",true);Low=Pref("Low",Application.isMobilePlatform);
            EffectsPercent=PlayerPrefs.GetInt("Coastal.Effects",Profile.GetPlayerData().soundEnabled?75:0);
            MusicPercent=PlayerPrefs.GetInt("Coastal.Music",Profile.GetPlayerData().musicEnabled?25:0);
            input=gameObject.AddComponent<InputHandler>();
            var cameraNode=new GameObject("Driver camera");cameraNode.transform.SetParent(transform,false);cameraNode.tag="MainCamera";
            RaceCamera=cameraNode.AddComponent<Camera>();RaceCamera.nearClipPlane=.25f;RaceCamera.farClipPlane=960;RaceCamera.clearFlags=CameraClearFlags.Skybox;
            cameraNode.AddComponent<AudioListener>();sound=gameObject.AddComponent<CoastalAudio>();
            ui=gameObject.AddComponent<CoastalInterface>();ui.Initialize(this);Home();
        }
        static bool Pref(string key,bool fallback)=>PlayerPrefs.GetInt("Coastal."+key,fallback?1:0)!=0;
        void ApplySettings()
        {
            QualitySettings.vSyncCount=0;Application.targetFrameRate=Low?30:60;
            QualitySettings.shadowDistance=Low?42:108;QualitySettings.shadowCascades=Low?0:2;
            QualitySettings.shadows=Low?ShadowQuality.HardOnly:ShadowQuality.All;
            QualitySettings.lodBias=Low? 0.70f:1.15f;
            if(Stage.Sun!=null)Stage.Sun.shadows=Low?LightShadows.Hard:LightShadows.Soft;
            sound.SetLevels(EffectsPercent/100f,MusicPercent/100f*.52f);
        }
        void EnsureCourse()
        {
            if(Stage.Root!=null && Stage.Course!=null && Stage.Course.Data.id==CoastalStage.Keys[route] && !Stage.IsPreview)return;
            Stage.Build(CoastalStage.Keys[route]);ApplySettings();
        }
        void ClearActors()
        {
            if(actors!=null){actors.gameObject.SetActive(false);Destroy(actors.gameObject);}
            actors=new GameObject("Vehicles").transform;actors.SetParent(transform,false);
            field=null;ai=null;display=null;traffic=null;trafficT=null;HoldDriveButton.ResetAll();
        }
        public void Home()
        {
            AudioListener.pause=false;Time.timeScale=1;Mode=ScreenMode.Home;ClearActors();EnsureCourse();
            Stage.SetStartLights(-1);garageCar=Profile.GetPlayerData().selectedCar;ShowCar(garageCar);ui.Menu();
        }
        void ShowCar(int id)
        {
            if(display!=null){display.gameObject.SetActive(false);Destroy(display.gameObject);}
            display=CoastalCarArt.Create(actors,id,0);var s=Stage.Course.Sample(.039f);
            display.transform.SetPositionAndRotation(CoastalStage.Position(s,0,.035f),CoastalStage.Facing(s));
            menuTime=0;MenuCamera();
        }
        public void BrowseCourse(int direction){route=(route+direction+CoastalStage.Keys.Length)%CoastalStage.Keys.Length;Home();}
        public void OpenGarage(){Mode=ScreenMode.Garage;garageCar=Profile.GetPlayerData().selectedCar;ShowCar(garageCar);ui.Garage(garageCar,"");}
        public void BrowseCar(int step){garageCar=(garageCar+step+Cars.Length)%Cars.Length;ShowCar(garageCar);ui.Garage(garageCar,"");}
        public int Price(int car)=>5000+car*7500;
        public void PickCar(){bool ok=Profile.TrySelectOrPurchaseCar(garageCar,Price(garageCar));ui.Garage(garageCar,ok?"Ready to drive.":"More credits needed.");}
        public void TuneCar(){bool ok=Profile.TryUpgradeEngine(garageCar);ui.Garage(garageCar,ok?"Engine tuned.":"More credits needed.");}
        public void OpenSettings(){Mode=ScreenMode.Settings;ui.Settings();}
        public void OpenCredits(){Mode=ScreenMode.Credits;ui.Credits();}
        public void Toggle(int row)
        {
            switch(row)
            {
                case 0:Auto=!Auto;PlayerPrefs.SetInt("Coastal.Auto",Auto?1:0);break;
                case 1:Left=!Left;PlayerPrefs.SetInt("Coastal.Left",Left?1:0);break;
                case 2:Steady=!Steady;PlayerPrefs.SetInt("Coastal.Steady",Steady?1:0);break;
                case 3:Low=!Low;PlayerPrefs.SetInt("Coastal.Low",Low?1:0);break;
                case 4:EffectsPercent=(EffectsPercent+25)%125;PlayerPrefs.SetInt("Coastal.Effects",EffectsPercent);break;
                case 5:MusicPercent=(MusicPercent+25)%125;PlayerPrefs.SetInt("Coastal.Music",MusicPercent);break;
            }
            PlayerPrefs.Save();ApplySettings();ui.Settings();
        }
        public void Begin(bool practice)
        {
            AudioListener.pause=false;Time.timeScale=1;Practice=practice;Parked=dragging=false;orbit=hudClock=0;ClearActors();EnsureCourse();
            field=new CoastalMotor[practice?1:4];ai=new CoastalOpponent[field.Length];rejected=new float[field.Length];var course=Stage.Course;
            int id=Profile.GetPlayerData().selectedCar;
            for(int i=0;i<field.Length;i++)
            {
                var car=field[i]=CoastalMotor.Create(actors,i==0?id:i,i==0?Profile.EngineLevel(id):0,i);
                float t=practice? 0.018f:1-(14f-i/2*7f)/course.Data.length;
                car.Place(course,t,practice?0:(i%2==0?-2.1f:2.1f),false);car.Progress.Start(t);
                if(i>0)ai[i]=new CoastalOpponent(i);
            }
            if(course.Data.theme=="valley")CreateTraffic();
            input.SetAutoThrottle(practice || Auto);
            Elapsed=splitAt=gridTime=cueTime=standstillClock=0;lastGate=lastLap=tick=0;lastProgressCheck=Player.Progress.Distance;
            gridTime=practice?0:3;Stage.SetStartLights(practice?-1:3);Place=practice?1:3;cue="";Mode=practice?ScreenMode.Driving:ScreenMode.Grid;
            Physics.SyncTransforms();if(practice)ReleaseGrid();
            ui.Driving(practice);ChaseCamera(1,true);UpdateHud();
        }
        void CreateTraffic()
        {
            traffic=new Rigidbody[2];trafficT=new[]{.37f,.68f};
            for(int i=0;i<traffic.Length;i++)
            {
                var t=new GameObject("Oncoming local traffic");t.transform.SetParent(actors,false);
                var b=traffic[i]=t.AddComponent<Rigidbody>();b.isKinematic=true;b.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;b.interpolation=RigidbodyInterpolation.Interpolate;
                var col=t.AddComponent<BoxCollider>();col.center=new Vector3(0,.60f,0);col.size=new Vector3(1.93f,.72f,4);
                CoastalCarArt.Create(t.transform,2+i,0);
                var s=Stage.Course.Sample(trafficT[i]);b.position=CoastalStage.Position(s,3.3f,.04f);b.rotation=CoastalStage.Facing(s)*Quaternion.Euler(0,180,0);
            }
        }
        void MoveTraffic(float dt)
        {
            if(traffic==null)return;
            for(int i=0;i<traffic.Length;i++)
            {
                trafficT[i]=CoastalCourse.Wrap(trafficT[i]-(9+i*2)*dt/Stage.Course.Data.length);
                var s=Stage.Course.Sample(trafficT[i]);traffic[i].MovePosition(CoastalStage.Position(s,3.3f,.045f));
                traffic[i].MoveRotation(CoastalStage.Facing(s)*Quaternion.Euler(0,180,0));
            }
        }
        void ReleaseGrid(){foreach(var car in field)car.SetStationary(false);Mode=ScreenMode.Driving;}
        public void Retry()=>Begin(Practice);
        public void Pause()
        {
            if(Mode!=ScreenMode.Grid && Mode!=ScreenMode.Driving)return;
            pausedFrom=Mode;Mode=ScreenMode.Paused;Time.timeScale=0;AudioListener.pause=true;ui.Paused();
        }
        public void Resume()
        {
            if(Mode!=ScreenMode.Paused)return;AudioListener.pause=false;Time.timeScale=1;Mode=pausedFrom;
            input.SetAutoThrottle(Practice || Auto);ui.Driving(Practice);UpdateHud();
        }
        void OnApplicationPause(bool suspended){if(suspended)Pause();}
        void OnApplicationFocus(bool focus){if(!focus)Pause();}
        void OnDestroy(){Time.timeScale=1;AudioListener.pause=false;HoldDriveButton.ResetAll();}
        public void ResetPlayer()
        {
            if(Mode!=ScreenMode.Driving || Player==null)return;
            if(Parked){TogglePark();}
            Player.Recover(Stage.Course);Physics.SyncTransforms();ChaseCamera(1,true);Cue("Back on course");
        }
        public void TogglePark()
        {
            if(!Practice || Mode!=ScreenMode.Driving)return;
            Parked=!Parked;dragging=false;orbit=0;
            if(!Parked){Player.SetStationary(false);ChaseCamera(1,true);}
            ui.Driving(true);UpdateHud();
        }
        void Cue(string words){cue=words;cueTime=2.35f;}
        void FixedUpdate()
        {
            if(Mode!=ScreenMode.Driving)return;
            float dt=Time.fixedDeltaTime;tick++;Elapsed+=dt;MoveTraffic(dt);
            var course=Stage.Course;
            foreach(var car in field)car.Locate(course);
            foreach(var car in field)
            {
                if(car.NeedsRecovery(dt,car.Index>0,Practice,Stage.InBasin(car.Body.position)))
                {if(car.Index==0)ResetPlayer();else car.Recover(course);continue;}
                var road=car.Road;
                bool valid=road.error<=road.w+1.1f && car.Body.position.y>=road.y-1.1f;
                if(Practice)
                {
                    car.Progress.RememberCruiseRoad(road,valid && car.Grounded);
                    if(Parked && car.Grounded && Mathf.Abs(car.Speed)<1.15f && !car.Body.isKinematic)
                        car.SetStationary(true);
                    if(!car.Body.isKinematic)car.Drive(Parked?-1:input.GetAcceleration(),Parked?0:input.GetSteering(),!Parked && input.GetNitroInput(),dt);
                    continue;
                }
                bool accepted=car.Progress.Step(course,road,valid,car.Grounded,Mathf.Max(2.0f,car.Body.velocity.magnitude*dt*1.8f),tick,Practice?0:course.Data.laps);
                // After a prolonged off-course cut, put the car back on its last earned sector.
                int slot=car.Index;
                rejected[slot]=accepted || !valid || car.Progress.Finished?0:rejected[slot]+dt;
                if(rejected[slot]>.85f)
                {rejected[slot]=0;if(slot==0)ResetPlayer();else car.Recover(course);continue;}
#if UNITY_EDITOR
                if(car.Index==0 && VerificationDriver!=null){VerificationDriver.Step(course,field,car,dt);continue;}
#endif
                if(car.Index==0)car.Drive(input.GetAcceleration(),input.GetSteering(),input.GetNitroInput(),dt);
                else ai[car.Index].Step(course,field,car,dt);
            }
            Place=1;for(int i=1;i<field.Length;i++)if(RunProgress.Ahead(field[i].Progress,Player.Progress))Place++;
            if(Player.Progress.Finished)
            {
                Mode=ScreenMode.Result;int reward=Profile.RecordRaceFinish(325+(field.Length-Place)*225,Place==1);
                foreach(var car in field)car.SetStationary(true);
                ui.Result(Place,field.Length,Elapsed,reward);return;
            }
            if(!Practice && (Player.Progress.Gate!=lastGate || Player.Progress.Lap!=lastLap))
            {
                Cue("Split  "+FormatTime(Elapsed-splitAt));splitAt=Elapsed;lastGate=Player.Progress.Gate;lastLap=Player.Progress.Lap;
            }
            if(Mathf.Abs(Player.Progress.Distance-lastProgressCheck)>.003f){lastProgressCheck=Player.Progress.Distance;standstillClock=0;}
            else standstillClock+=dt;
        }
        void Update()
        {
            if(Input.GetKeyDown(KeyCode.Escape))
            {if(Mode==ScreenMode.Paused)Resume();else if(Mode==ScreenMode.Credits)OpenSettings();else if(Mode==ScreenMode.Garage || Mode==ScreenMode.Settings || Mode==ScreenMode.Result)Home();else Pause();}
            if(Input.GetKeyDown(KeyCode.R))ResetPlayer();
            if(Input.GetKeyDown(KeyCode.P))TogglePark();
            float dt=Time.deltaTime;
            if(Mode==ScreenMode.Grid)
            {
                gridTime-=dt;Stage.SetStartLights(Mathf.Max(0,Mathf.CeilToInt(gridTime)));
                if(gridTime<=0){ReleaseGrid();Cue("Go");}
            }
            if(Mode==ScreenMode.Home || Mode==ScreenMode.Garage || Mode==ScreenMode.Settings)menuTime+=dt;
            if(Mode==ScreenMode.Driving || Mode==ScreenMode.Grid){cueTime=Mathf.Max(0,cueTime-dt);hudClock-=dt;if(hudClock<=0){UpdateHud();hudClock=.085f;}}
            if(Mode==ScreenMode.Driving && Elapsed>1.2f)Stage.SetStartLights(-1);
            if(Mode!=ScreenMode.Paused)Stage.AnimateHarbor(dt,Player==null?0:Player.Road.t);
            sound.Tick(Player,Mode==ScreenMode.Driving,Time.unscaledDeltaTime);
        }
        void UpdateHud()
        {
            var p=Player;if(p==null)return;
            var c=Stage.Course;string note=cueTime>0?cue:"";
            if(Parked)note=p.Body.isKinematic?"Parked   •   Drag to look around":"Parking";
            if(note=="" && !Application.isMobilePlatform && !Practice && Elapsed<6 && Mathf.Abs(p.Speed)<4)note="W accelerates   •   A / D steer";
            if(note=="" && p.Drifting)note="Drifting";
            if(note=="" && p.Air>.19f)note="Airborne";
            if(note=="" && c.HasFreight)
            {
                if(p.Road.t>c.ForkStart-.060f && p.Road.t<c.ForkStart+.012f)note="Freight left    /    Sea wall right";
                else if(c.Data.launch.Length>0 && p.Road.t>c.Data.launch[0].t-.052f && p.Road.t<c.Data.launch[0].t+.003f)note="Service ramp    ›";
            }
            if(note=="" && standstillClock>7 && p.Road.error>p.Road.w)note="Recover to return to the road";
            ui.Telemetry(Practice,Place,field.Length,Mathf.Min(p.Progress.Lap+1,c.Data.laps),c.Data.laps,Elapsed,Mathf.Abs(p.Speed),p.Boost,note,Mode==ScreenMode.Grid?Mathf.CeilToInt(gridTime).ToString():"");
        }
        public static string FormatTime(float value)
        {
            int ms=Mathf.FloorToInt(value*100);return (ms/6000)+":"+((ms/100)%60).ToString("00")+"."+ (ms%100).ToString("00");
        }
        void LateUpdate()
        {
            if(Mode==ScreenMode.Home || Mode==ScreenMode.Garage || Mode==ScreenMode.Settings)MenuCamera();
            else if(Mode==ScreenMode.Driving && Parked && Player.Body.isKinematic)ParkCamera();
            else if(Mode==ScreenMode.Driving || Mode==ScreenMode.Grid)ChaseCamera(Time.deltaTime,false);
        }
        void ParkCamera()
        {
            bool held;Vector2 pointer;
            if(Input.touchCount>0)
            {
                var t=Input.GetTouch(0);held=t.phase!=TouchPhase.Ended && t.phase!=TouchPhase.Canceled
                    && (EventSystem.current==null || !EventSystem.current.IsPointerOverGameObject(t.fingerId));pointer=t.position;
            }
            else
            {
                held=Input.GetMouseButton(0) && (EventSystem.current==null || !EventSystem.current.IsPointerOverGameObject());
                pointer=Input.mousePosition;
            }
            if(held && dragging)orbit+=(pointer.x-dragAt.x)*220f/Mathf.Max(1,Screen.width);
            dragging=held;dragAt=pointer;
            orbit+=((Input.GetKey(KeyCode.E)?1:0)-(Input.GetKey(KeyCode.Q)?1:0))*65f*Time.deltaTime;
            var focus=Player.transform.position+Vector3.up*.75f;
            var arm=Quaternion.Euler(0,orbit,0)*Player.transform.TransformDirection(new Vector3(0,1.62f,-6.3f));
            if(Physics.SphereCast(focus,.2f,arm.normalized,out var hit,arm.magnitude,(1<<CoastalStage.Obstacle)|CoastalStage.GroundMask,QueryTriggerInteraction.Ignore))
                arm=arm.normalized*Mathf.Max(1,hit.distance-.10f);
            var camera=RaceCamera.transform;camera.position=Vector3.Lerp(camera.position,focus+arm,1-Mathf.Exp(-9*Time.deltaTime));
            camera.rotation=Quaternion.LookRotation(focus-camera.position,Vector3.up);RaceCamera.fieldOfView=50;
        }
        void MenuCamera()
        {
            if(display==null)return;
            var t=display.transform;float phase=Steady?0: 0.13f*Mathf.Sin(menuTime*.19f);
            Vector3 eye=t.TransformPoint(new Vector3(5.3f+phase,1.85f,5.55f));
            var subject=t.position+Vector3.up*.75f;
            var rot=Quaternion.LookRotation(subject-eye,Vector3.up);
            // Offset the subject to the open side of the menu on wide and 4:3 screens.
            RaceCamera.fieldOfView=41;var aim=subject-rot*Vector3.right*(1.6f*RaceCamera.aspect/1.77f);
            RaceCamera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye,Vector3.up));
        }
        void ChaseCamera(float dt,bool snap)
        {
            var p=Player;if(p==null)return;
            Vector3 f=Vector3.ProjectOnPlane(p.transform.forward,Vector3.up).normalized;
            if(f.sqrMagnitude<.1f)f=CoastalStage.Facing(p.Road)*Vector3.forward;
            float velocity=Mathf.Clamp01(Mathf.Abs(p.Speed)/45);
            var at=p.transform.position;
            Vector3 target=at+Vector3.up*1.08f+f*(Steady || Practice?4.3f:4.3f+velocity*1.8f);
            Vector3 eye=at-f*(6.65f+velocity*.75f)+Vector3.up*(2.75f+velocity*.15f);
            Vector3 anchor=at+Vector3.up*.95f,back=eye-anchor;
            if(Physics.SphereCast(anchor,.23f,back.normalized,out var hit,back.magnitude,(1<<CoastalStage.Obstacle)|CoastalStage.GroundMask,QueryTriggerInteraction.Ignore))
                eye=anchor+back.normalized*Mathf.Max(1,hit.distance-.10f);
            var camera=RaceCamera.transform;
            if(snap){cameraVelocity=Vector3.zero;camera.position=eye;}
            else camera.position=Vector3.SmoothDamp(camera.position,eye,ref cameraVelocity,.085f,240,dt);
            var rot=Quaternion.LookRotation(target-camera.position,Vector3.up);
            camera.rotation=snap?rot:Quaternion.Slerp(camera.rotation,rot,1-Mathf.Exp(-13*dt));
            float fov=Steady || Practice?53:53+velocity*6+(p.Boosting?2.5f:0);
            RaceCamera.fieldOfView=snap?fov:Mathf.Lerp(RaceCamera.fieldOfView,fov,1-Mathf.Exp(-4*dt));
        }
    }
}
