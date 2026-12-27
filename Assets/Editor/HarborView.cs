using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SpeedEmpire.Coastal.Editor
{
    public static class HarborView
    {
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
