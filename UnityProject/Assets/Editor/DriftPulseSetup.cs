using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace DriftPulse {
public static class DriftPulseSetup {
    [MenuItem("Drift Pulse/Mobil sahneyi oluştur")]
    public static void Create() {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camera = new GameObject("Camera").AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.05f,.08f,.11f);
        new GameObject("Drift Pulse Host").AddComponent<DriftPulseHost>();
        System.IO.Directory.CreateDirectory("Assets/Scenes");
        var path = "Assets/Scenes/DriftPulse.unity";
        EditorSceneManager.SaveScene(scene,path);
        EditorBuildSettings.scenes = new[]{new EditorBuildSettingsScene(path,true)};
        PlayerSettings.productName = "Drift Pulse";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"com.driftpulse.game");
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS,"com.driftpulse.game");
        AssetDatabase.SaveAssets();
        Debug.Log("Drift Pulse mobile scene prepared. SDKs and test IDs must be configured before building.");
    }
}
}
