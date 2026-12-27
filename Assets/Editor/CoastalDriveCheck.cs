using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SpeedEmpire.Coastal.Editor
{
    [InitializeOnLoad]
    public static class CoastalDriveCheck
    {
        const string Job="SpeedEmpire.DriveCheck.";
        static int run,phase,waitUntilFrame;static float highest;static bool lineSeen;
        static double deadline;static string directory;
        static CoastalRaceGame game;
        static CoastalDriveCheck(){EditorApplication.update+=Update;EditorApplication.playModeStateChanged+=Changed;}
        [MenuItem("Speed Empire/Drive both harbor lines and capture")]
        public static void Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            EditorSceneManager.OpenScene("Assets/Scenes/SpeedEmpire.unity");
            SessionState.SetBool(Job+"ending",false);SessionState.SetBool(Job+"active",true);SessionState.SetBool(Job+"hadProfile",PlayerPrefs.HasKey("PlayerDataJSON"));
            SessionState.SetString(Job+"profile",PlayerPrefs.GetString("PlayerDataJSON",""));
            SessionState.SetBool(Job+"hadBackup",PlayerPrefs.HasKey("PlayerDataCorruptJSON"));
            SessionState.SetString(Job+"backup",PlayerPrefs.GetString("PlayerDataCorruptJSON",""));
            SessionState.SetInt(Job+"status",1);EditorApplication.EnterPlaymode();
        }
        static void Changed(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(Job+"active",false))return;
            if(state==PlayModeStateChange.EnteredPlayMode)
            {
                run=phase=waitUntilFrame=0;game=null;directory=Path.GetFullPath(Path.Combine("CoastalCaptures",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff")));Directory.CreateDirectory(directory);
                deadline=EditorApplication.timeSinceStartup+420;
            }
            if(state!=PlayModeStateChange.EnteredEditMode)return;
            Restore("PlayerDataJSON","hadProfile","profile");Restore("PlayerDataCorruptJSON","hadBackup","backup");PlayerPrefs.Save();
            SessionState.SetBool(Job+"active",false);if(Application.isBatchMode)EditorApplication.Exit(SessionState.GetInt(Job+"status",1));
        }
        static void Restore(string key,string had,string value)
        {if(SessionState.GetBool(Job+had,false))PlayerPrefs.SetString(key,SessionState.GetString(Job+value,""));else PlayerPrefs.DeleteKey(key);}
        static void Shot(string label)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(directory,label+".png"));
            waitUntilFrame=Time.frameCount+3;
        }
        static void End(bool pass,string message)
        {
            if(pass)
            {
                foreach(string name in new[]{"01-menu","0-grid","0-split","0-ramp","0-landing","0-finish","1-grid","1-split","1-ramp","1-landing","1-finish","free-drive","parked-quay"})
                {
                    var image=new FileInfo(Path.Combine(directory,name+".png"));
                    if(!image.Exists || image.Length<128){pass=false;message="Missing rendered frame "+name;break;}
                }
            }
            SessionState.SetBool(Job+"ending",true);
            File.AppendAllText(Path.Combine(directory,"drive.log"),message+Environment.NewLine);
            if(pass)Debug.Log(message);else Debug.LogError(message);
            SessionState.SetInt(Job+"status",pass?0:1);EditorApplication.ExitPlaymode();
        }
        static void Update()
        {
            if(!EditorApplication.isPlaying || !SessionState.GetBool(Job+"active",false) || string.IsNullOrEmpty(directory) || SessionState.GetBool(Job+"ending",false))return;
            try
            {
                if(EditorApplication.timeSinceStartup>deadline){End(false,"Timed out during run "+run+" phase "+phase);return;}
                if(Time.frameCount<waitUntilFrame)return;
                if(game==null)game=UnityEngine.Object.FindObjectOfType<CoastalRaceGame>();
                if(game==null || game.Stage==null || game.Stage.Course==null)return;
                if(phase==0 && run==0)
                {
                    Shot("01-menu");File.WriteAllText(Path.Combine(directory,"drive.log"),Application.unityVersion+Environment.NewLine);phase=-1;return;
                }
                if(phase<=0)
                {
                    game.Begin(false);game.VerificationDriver=new CoastalOpponent(2){PreferredFreight=run==1,TakeRamp=run==1};
                    highest=0;lineSeen=false;phase=1;return;
                }
                if(phase==1 && game.Mode==CoastalRaceGame.ScreenMode.Grid){Shot(run+"-grid");phase=2;return;}
                if(game.Mode==CoastalRaceGame.ScreenMode.Driving && phase>=1 && phase<6)
                {
                    var car=game.Player;var data=game.Stage.Course.Data;highest=Mathf.Max(highest,car.Air);
                    if(car.Road.t>.19f && car.Road.t<.29f && car.Road.freight==(run==1))lineSeen=true;
                    if(phase<=2 && car.Road.t>.18f && car.Road.t<.32f){Shot(run+"-split");phase=3;}
                    if(phase==3 && car.Road.t>data.launch[0].t+.008f && car.Road.t<data.landing[0].t){Shot(run+"-ramp");phase=4;}
                    if(phase==4 && car.Road.t>data.landing[0].t+.008f && car.Road.t<data.landing[data.landing.Length-1].t){Shot(run+"-landing");phase=5;}
                    if(game.Elapsed>235){End(false,"Did not finish in 235 simulated seconds on line "+run);return;}
                }
                if(game.Mode==CoastalRaceGame.ScreenMode.Result && phase<6)
                {
                    Shot(run+"-finish");string line="drive="+run+" elapsed="+game.Elapsed+" place="+game.Place+" lineObserved="+lineSeen+" longestAir="+highest;
                    File.AppendAllText(Path.Combine(directory,"drive.log"),line+Environment.NewLine);
                    if(!lineSeen){End(false,"Expected road was never observed");return;}
                    phase=9;return;
                }
                if(phase==9)
                {
                    if(run++==0){phase=0;return;}
                    game.Begin(true);game.VerificationDriver=null;phase=6;return;
                }
                if(phase==6 && game.Elapsed>.6f)
                {
                    float boost=game.Player.Boost;game.ResetPlayer();game.Pause();
                    if(game.Mode!=CoastalRaceGame.ScreenMode.Paused || Mathf.Abs(game.Player.Boost-boost)>.001f){End(false,"Recovery/pause failed");return;}
                    game.Resume();Shot("free-drive");phase=7;return;
                }

                if(phase==7 && game.Elapsed>1.1f){game.TogglePark();phase=8;return;}
                if(phase==8 && game.Player.Body.isKinematic)
                {Shot("parked-quay");game.VerificationDriver=null;phase=10;return;}
                if(phase==10)
                {
                    game.TogglePark();
                    if(game.Parked || game.Player.Body.isKinematic){End(false,"Parking brake did not release");return;}
                    phase=11;End(true,"Both lines, results, retry, Free Drive, recovery, pause and parking completed.");
                }
            }
            catch(Exception error){End(false,error.ToString());}
        }
    }
}
