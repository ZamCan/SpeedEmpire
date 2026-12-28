using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpeedEmpire.Coastal.Editor
{
    [InitializeOnLoad]
    public static class HarborView
    {
        static HarborView()
        {
            if(!Application.isBatchMode)EditorApplication.delayCall+=OpenFirstScene;
            EditorSceneManager.sceneOpened+=(scene,mode)=>
            {
                if(scene.path=="Assets/Scenes/SpeedEmpire.unity" && !EditorApplication.isPlayingOrWillChangePlaymode)
                    EditorApplication.delayCall+=FrameCar;
            };
        }
        static void OpenFirstScene()
        {
            if(SessionState.GetBool("SpeedEmpire.FirstScene",false) || EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(EditorApplication.isCompiling || EditorApplication.isUpdating){EditorApplication.delayCall+=OpenFirstScene;return;}
            SessionState.SetBool("SpeedEmpire.FirstScene",true);var scene=SceneManager.GetActiveScene();
            if(scene.IsValid() && string.IsNullOrEmpty(scene.path) && !scene.isDirty && scene.rootCount<=2)
                EditorSceneManager.OpenScene("Assets/Scenes/SpeedEmpire.unity");
        }
        [MenuItem("Speed Empire/Open harbor in Scene view")]
        public static void Open()
        {
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            EditorSceneManager.OpenScene("Assets/Scenes/SpeedEmpire.unity");
            EditorApplication.delayCall+=FrameCar;
        }
        [MenuItem("Speed Empire/Frame harbor grid")]
        public static void FrameCar()
        {
            var stage=Object.FindObjectOfType<CoastalStage>();
            if(stage==null || stage.Course==null)return;
            var s=stage.Course.Sample(.039f);var position=CoastalStage.Position(s,0,.8f);
            var rotation=Quaternion.LookRotation((CoastalStage.Facing(s)*new Vector3(-.56f,-.16f,-.82f)).normalized,Vector3.up);
            var view=SceneView.lastActiveSceneView;
            if(view!=null){view.orthographic=false;view.LookAt(position,rotation,6.4f);view.Repaint();}
        }
    }
}
