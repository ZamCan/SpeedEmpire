using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SpeedEmpire.Coastal.Editor
{
    public static class CoastalAndroidBuild
    {
        [MenuItem("Speed Empire/Build Android APK")]
        public static void LocalApk()
        {
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android))
            {
                EditorUtility.DisplayDialog("Android Build Support","Install Android Build Support with the SDK, NDK and OpenJDK for this editor in Unity Hub.","OK");
                return;
            }
            var destination=EditorUtility.SaveFilePanel("Save local Android build","","SpeedEmpire.apk","apk");
            if(string.IsNullOrEmpty(destination))return;
            var platform=NamedBuildTarget.Android;
            var backend=PlayerSettings.GetScriptingBackend(platform);
            var cpus=PlayerSettings.Android.targetArchitectures;bool bundle=EditorUserBuildSettings.buildAppBundle;
            try
            {
                EditorUserBuildSettings.buildAppBundle=false;PlayerSettings.SetScriptingBackend(platform,ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
                var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/SpeedEmpire.unity"},locationPathName=destination,target=BuildTarget.Android,options=BuildOptions.None});
                if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("Android build "+report.summary.result+"; see the Unity Console.");
                Debug.Log("SpeedEmpire Android APK: "+Path.GetFullPath(destination)+" ("+report.summary.totalSize+" bytes)");
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle=bundle;
                PlayerSettings.SetScriptingBackend(platform,backend);PlayerSettings.Android.targetArchitectures=cpus;
            }
        }
    }
}
